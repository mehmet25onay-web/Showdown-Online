using System;

namespace Showdown.Core
{
    public enum Suit { Heart, Club, Spade, Diamond }

    /// <summary>Oyun kartı. Rank 0 = "2", 12 = "A".</summary>
    public readonly struct Card : IEquatable<Card>
    {
        public const int RankCount = 13;
        static readonly string[] RankNames = { "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K", "A" };

        public readonly int Rank;
        public readonly Suit Suit;

        public Card(int rank, Suit suit)
        {
            if (rank < 0 || rank >= RankCount) throw new ArgumentOutOfRangeException(nameof(rank));
            Rank = rank;
            Suit = suit;
        }

        public string RankName => RankNames[Rank];
        public bool IsRed => Suit == Suit.Heart || Suit == Suit.Diamond;

        public static string NameOfRank(int rank) => RankNames[rank];

        public static char SymbolOf(Suit suit)
        {
            switch (suit)
            {
                case Suit.Heart: return '♥';
                case Suit.Club: return '♣';
                case Suit.Spade: return '♠';
                default: return '♦';
            }
        }

        public bool Equals(Card other) => Rank == other.Rank && Suit == other.Suit;
        public override bool Equals(object obj) => obj is Card other && Equals(other);
        public override int GetHashCode() => (int)Suit * RankCount + Rank;
        public override string ToString() => RankName + SymbolOf(Suit);
    }
}
