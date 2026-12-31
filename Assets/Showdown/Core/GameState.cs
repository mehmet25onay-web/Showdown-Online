using System;
using System.Collections.Generic;

namespace Showdown.Core
{
    public sealed class PlayerSetup
    {
        public string Name;
        public bool IsBot;
        /// <summary>Görünüm katmanının kullandığı karakter anahtarı; kuralları etkilemez.</summary>
        public string Character;

        public PlayerSetup(string name, bool isBot, string character = null)
        {
            Name = name; IsBot = isBot; Character = character;
        }
    }

    public sealed class GameConfig
    {
        public const int MinPlayers = 2, MaxPlayers = 6;

        public List<PlayerSetup> Players = new List<PlayerSetup>();
        public int Seed = 1;
        /// <summary>Herkesin birer kez oynadığı tur sayısı dolunca en zengin kazanır. 0 = sınırsız.</summary>
        public int RoundLimit;
    }

    public sealed class PlayerState
    {
        public readonly int Index;
        public readonly string Name;
        public readonly bool IsBot;
        public readonly string Character;

        public int Money { get; internal set; }
        public int Position { get; internal set; }
        public int Laps { get; internal set; }
        public bool InJail { get; internal set; }
        public int JailTurns { get; internal set; }
        public bool Eliminated { get; internal set; }

        internal readonly List<Card> HandCards = new List<Card>();
        internal readonly List<int> PropertyIds = new List<int>();
        public IReadOnlyList<Card> Hand => HandCards;
        public IReadOnlyList<int> Properties => PropertyIds;

        internal PlayerState(int index, PlayerSetup setup)
        {
            Index = index;
            Name = setup.Name;
            IsBot = setup.IsBot;
            Character = setup.Character;
            Money = GameEngine.StartingMoney;
        }

        public int HandLimit
        {
            get
            {
                int limit = GameEngine.BaseHandLimit;
                foreach (int id in PropertyIds) limit += Board.HandBonus(Board.Cells[id].Suit);
                return limit;
            }
        }

        /// <summary>Altın + arsaların alış fiyatı.</summary>
        public int Wealth
        {
            get
            {
                int total = Money;
                foreach (int id in PropertyIds) total += Board.Cells[id].Price;
                return total;
            }
        }
    }

    public sealed class GameState
    {
        public const int NoOwner = -1;

        internal readonly PlayerState[] PlayerArray;
        internal readonly List<Card> DeckCards = new List<Card>(52);
        internal readonly List<Card> DiscardCards = new List<Card>(52);
        internal readonly int[] Owners = new int[Board.Size];
        internal readonly int[] Levels = new int[Board.Size];

        public IReadOnlyList<PlayerState> Players => PlayerArray;
        public IReadOnlyList<Card> Discard => DiscardCards;
        public int DeckCount => DeckCards.Count;
        public int CurrentPlayer { get; internal set; }
        /// <summary>1'den başlar; herkes birer kez oynayınca artar.</summary>
        public int Round { get; internal set; } = 1;
        public int Pot { get; internal set; }
        public bool ShowdownActive { get; internal set; }

        internal GameState(GameConfig config)
        {
            int n = config.Players.Count;
            if (n < GameConfig.MinPlayers || n > GameConfig.MaxPlayers)
                throw new ArgumentException($"Oyuncu sayısı {GameConfig.MinPlayers}-{GameConfig.MaxPlayers} olmalı: {n}");
            PlayerArray = new PlayerState[n];
            for (int i = 0; i < n; i++) PlayerArray[i] = new PlayerState(i, config.Players[i]);
            for (int i = 0; i < Board.Size; i++) { Owners[i] = NoOwner; Levels[i] = 1; }
        }

        public int OwnerOf(int cellId) => Owners[cellId];
        public int LevelOf(int cellId) => Levels[cellId];

        public int AliveCount
        {
            get
            {
                int n = 0;
                foreach (PlayerState p in PlayerArray) if (!p.Eliminated) n++;
                return n;
            }
        }

        public bool HasFullSet(int player, Suit suit)
        {
            foreach (int id in Board.PropertiesOf(suit)) if (Owners[id] != player) return false;
            return true;
        }

        /// <summary>Arsanın şu anki kirası: taban (set tamamsa set kirası) x seviye.</summary>
        public int RentOf(int cellId)
        {
            Cell cell = Board.Cells[cellId];
            int owner = Owners[cellId];
            bool full = owner != NoOwner && HasFullSet(owner, cell.Suit);
            return (full ? cell.FullSetRent : cell.Rent) * Levels[cellId];
        }

        /// <summary>Oyuncular varlığa göre büyükten küçüğe; eşitlikte sıra korunur.</summary>
        public List<int> RankByWealth()
        {
            var order = new List<int>();
            foreach (PlayerState p in PlayerArray)
            {
                int at = order.Count;
                while (at > 0 && PlayerArray[order[at - 1]].Wealth < p.Wealth) at--;
                order.Insert(at, p.Index);
            }
            return order;
        }
    }
}
