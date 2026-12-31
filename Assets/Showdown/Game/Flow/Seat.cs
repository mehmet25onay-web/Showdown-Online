using System.Collections.Generic;
using Showdown.Core;
using UnityEngine;

namespace Showdown.Game
{
    /// <summary>
    /// Bir oyuncunun ekranda görünen durumu. Motor animasyonlardan önde gittiği için arayüz
    /// GameState'e değil, olaylar oynatıldıkça güncellenen bu kopyaya bakar.
    /// </summary>
    public sealed class Seat
    {
        public static readonly Color[] Colors =
        {
            new Color(0.90f, 0.28f, 0.30f), new Color(0.24f, 0.55f, 1.00f), new Color(0.23f, 0.68f, 0.38f),
            new Color(0.98f, 0.72f, 0.20f), new Color(0.68f, 0.42f, 1.00f), new Color(0.18f, 0.77f, 0.72f)
        };

        public readonly int Index;
        public readonly string Name, Character;
        public readonly bool IsBot;
        public readonly Color Color;
        public readonly List<Card> Hand = new List<Card>();
        public readonly List<int> Properties = new List<int>();

        public int Money, Laps, Cell;
        public bool InJail, Out;
        public PawnView Pawn;

        public Seat(PlayerState player)
        {
            Index = player.Index;
            Name = player.Name;
            Character = player.Character;
            IsBot = player.IsBot;
            Color = Colors[player.Index % Colors.Length];
            Money = player.Money;
            Hand.AddRange(player.Hand);
        }

        public int HandLimit
        {
            get
            {
                int limit = GameEngine.BaseHandLimit;
                foreach (int id in Properties) limit += Board.HandBonus(Board.Cells[id].Suit);
                return limit;
            }
        }

        public int CountOf(Suit suit)
        {
            int n = 0;
            foreach (int id in Properties) if (Board.Cells[id].Suit == suit) n++;
            return n;
        }

        /// <summary>Görünen durum motorla aynı mı? Test ve hata ayıklama için.</summary>
        public string DifferenceFrom(PlayerState p)
        {
            if (Money != p.Money) return $"{Name}: para {Money} / {p.Money}";
            if (Hand.Count != p.Hand.Count) return $"{Name}: kart {Hand.Count} / {p.Hand.Count}";
            for (int i = 0; i < Hand.Count; i++) if (!Hand[i].Equals(p.Hand[i])) return $"{Name}: {i}. kart farklı";
            if (Properties.Count != p.Properties.Count) return $"{Name}: arsa {Properties.Count} / {p.Properties.Count}";
            if (Cell != p.Position) return $"{Name}: kare {Cell} / {p.Position}";
            if (InJail != p.InJail || Out != p.Eliminated || Laps != p.Laps) return $"{Name}: durum farklı";
            return null;
        }
    }
}
