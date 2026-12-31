using System.Collections.Generic;
using NUnit.Framework;
using Showdown.Core;

namespace Showdown.Tests
{
    public class HandEvaluatorTests
    {
        /// <summary>"AH KD 10S" biçimindeki metni karta çevirir.</summary>
        internal static List<Card> Cards(string text)
        {
            var result = new List<Card>();
            foreach (string part in text.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                string rankName = part.Substring(0, part.Length - 1);
                int rank = 0;
                while (Card.NameOfRank(rank) != rankName) rank++;
                Suit suit = part[part.Length - 1] == 'H' ? Suit.Heart
                    : part[part.Length - 1] == 'C' ? Suit.Club
                    : part[part.Length - 1] == 'S' ? Suit.Spade : Suit.Diamond;
                result.Add(new Card(rank, suit));
            }
            return result;
        }

        [TestCase("10H JH QH KH AH", HandCategory.RoyalFlush)]
        [TestCase("5S 6S 7S 8S 9S", HandCategory.StraightFlush)]
        [TestCase("9S 9H 9D 9C", HandCategory.FourOfAKind)]
        [TestCase("9S 9H 9D 4C 4D", HandCategory.FullHouse)]
        [TestCase("2H 5H 9H JH KH", HandCategory.Flush)]
        [TestCase("5S 6D 7S 8S 9S", HandCategory.Straight)]
        [TestCase("AS 2D 3S 4S 5S", HandCategory.HighCard)]
        [TestCase("5S 5D 5H", HandCategory.ThreeOfAKind)]
        [TestCase("5S 5D 8H 8C", HandCategory.TwoPair)]
        [TestCase("5S 5D", HandCategory.OnePair)]
        [TestCase("5S", HandCategory.HighCard)]
        [TestCase("2C 5H 9H JH KH 3D AH", HandCategory.Flush)]
        public void FindsCategory(string cards, HandCategory expected)
            => Assert.That(HandEvaluator.Evaluate(Cards(cards)).Category, Is.EqualTo(expected));

        [Test]
        public void EmptyHandLosesToAnything()
        {
            Assert.That(HandEvaluator.Evaluate(new List<Card>()).IsEmpty);
            Assert.That(HandEvaluator.Evaluate(Cards("3H")).Score, Is.GreaterThan(0));
        }

        [Test]
        public void KickerBreaksPairTie()
            => Assert.That(HandEvaluator.Evaluate(Cards("5S 5D AH")).Score,
                Is.GreaterThan(HandEvaluator.Evaluate(Cards("5H 5C KH")).Score));
    }
}
