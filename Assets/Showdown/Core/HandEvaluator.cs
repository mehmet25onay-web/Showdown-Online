using System.Collections.Generic;

namespace Showdown.Core
{
    public enum HandCategory
    {
        HighCard, OnePair, TwoPair, ThreeOfAKind, Straight, Flush,
        FullHouse, FourOfAKind, StraightFlush, RoyalFlush
    }

    public readonly struct HandValue
    {
        public readonly HandCategory Category;
        /// <summary>Karşılaştırma puanı; boş el 0.</summary>
        public readonly int Score;
        /// <summary>Eldeki en yüksek kartın sırası, boş elde -1.</summary>
        public readonly int TopRank;

        public HandValue(HandCategory category, int score, int topRank)
        {
            Category = category;
            Score = score;
            TopRank = topRank;
        }

        public static readonly HandValue Empty = new HandValue(HandCategory.HighCard, 0, -1);
        public bool IsEmpty => TopRank < 0;
    }

    /// <summary>
    /// En iyi 5 kartlık poker elini bulur. Puanlama HTML sürümüyle birebir aynıdır:
    /// kategori * 1.000.000 + ana * 10.000 + ikincil * 100 + kicker.
    /// Orijinalde olduğu gibi A-2-3-4-5 kent sayılmaz.
    /// </summary>
    public static class HandEvaluator
    {
        public static HandValue Evaluate(IReadOnlyList<Card> cards)
        {
            if (cards == null || cards.Count == 0) return HandValue.Empty;
            int n = cards.Count;
            var pick = new Card[n <= 5 ? n : 5];
            if (n <= 5)
            {
                for (int i = 0; i < n; i++) pick[i] = cards[i];
                return EvaluateUpToFive(pick);
            }

            HandValue best = HandValue.Empty;
            bool any = false;
            for (int a = 0; a < n - 4; a++)
            for (int b = a + 1; b < n - 3; b++)
            for (int c = b + 1; c < n - 2; c++)
            for (int d = c + 1; d < n - 1; d++)
            for (int e = d + 1; e < n; e++)
            {
                pick[0] = cards[a]; pick[1] = cards[b]; pick[2] = cards[c]; pick[3] = cards[d]; pick[4] = cards[e];
                HandValue v = EvaluateUpToFive(pick);
                if (!any || v.Score > best.Score) { best = v; any = true; }
            }
            return best;
        }

        static HandValue EvaluateUpToFive(Card[] cards)
        {
            int n = cards.Length;
            var counts = new int[Card.RankCount];
            bool sameSuit = true;
            for (int i = 0; i < n; i++)
            {
                counts[cards[i].Rank]++;
                if (cards[i].Suit != cards[0].Suit) sameSuit = false;
            }

            // Kartların sıraları büyükten küçüğe.
            var ranks = new int[n];
            int k = 0;
            for (int r = Card.RankCount - 1; r >= 0; r--)
                for (int c = 0; c < counts[r]; c++) ranks[k++] = r;

            // Gruplar: önce adet, sonra sıra (ikisi de büyükten küçüğe).
            var groupRank = new int[n];
            var groupCount = new int[n];
            int groups = 0;
            for (int want = 4; want >= 1; want--)
                for (int r = Card.RankCount - 1; r >= 0; r--)
                    if (counts[r] == want) { groupRank[groups] = r; groupCount[groups] = want; groups++; }

            int top = ranks[0];
            int g0 = groupRank[0];
            int g1 = groups > 1 ? groupRank[1] : 0;
            int g2 = groups > 2 ? groupRank[2] : 0;
            int c0 = groupCount[0];
            int c1 = groups > 1 ? groupCount[1] : 0;
            int r1 = n > 1 ? ranks[1] : 0;
            int r2 = n > 2 ? ranks[2] : 0;

            bool flush = n == 5 && sameSuit;
            bool straight = n == 5 && groups == 5 && ranks[0] - ranks[4] == 4;

            if (flush && straight && top == 12) return Make(HandCategory.RoyalFlush, top, 0, 0, top);
            if (flush && straight) return Make(HandCategory.StraightFlush, top, 0, 0, top);
            if (c0 == 4) return Make(HandCategory.FourOfAKind, g0, g1, 0, top);
            if (c0 == 3 && c1 == 2) return Make(HandCategory.FullHouse, g0, g1, 0, top);
            if (flush) return Make(HandCategory.Flush, top, r1, r2, top);
            if (straight) return Make(HandCategory.Straight, top, 0, 0, top);
            if (c0 == 3) return Make(HandCategory.ThreeOfAKind, g0, g1, g2, top);
            if (c0 == 2 && c1 == 2) return Make(HandCategory.TwoPair, g0, g1, g2, top);
            if (c0 == 2) return Make(HandCategory.OnePair, g0, g1, g2, top);
            return Make(HandCategory.HighCard, top, r1, r2, top);
        }

        static HandValue Make(HandCategory category, int primary, int secondary, int kicker, int topRank)
            => new HandValue(category, (int)category * 1000000 + primary * 10000 + secondary * 100 + kicker, topRank);
    }
}
