using System.Collections.Generic;
using NUnit.Framework;
using Showdown.Core;

namespace Showdown.Tests
{
    public class RngTests
    {
        [Test]
        public void NeighbouringSeedsDoNotShareAStream()
        {
            var seen = new HashSet<double>();
            for (int seed = 0; seed < 200; seed++)
            {
                var rng = new Rng(seed);
                for (int i = 0; i < 50; i++) Assert.That(seen.Add(rng.NextDouble()), "Tohumlar aynı diziyi paylaşıyor.");
            }
        }

        [Test]
        public void DiceAreFairAcrossSeeds()
        {
            var counts = new int[7];
            for (int seed = 0; seed < 2000; seed++)
            {
                var rng = new Rng(seed);
                for (int i = 0; i < 60; i++) counts[rng.RollDie()]++;
            }
            for (int face = 1; face <= 6; face++) Assert.That(counts[face], Is.EqualTo(20000).Within(600));
        }
    }
}
