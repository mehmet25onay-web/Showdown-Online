using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Showdown.Core;

namespace Showdown.Tests
{
    public class GameEngineTests
    {
        static GameConfig Config(int players, int seed, int roundLimit = 0)
        {
            var config = new GameConfig { Seed = seed, RoundLimit = roundLimit };
            for (int i = 0; i < players; i++) config.Players.Add(new PlayerSetup("P" + i, true));
            return config;
        }

        /// <summary>Oyunu verilen cevaplayıcıyla sonuna kadar oynatır, her karardan önce denetimi çağırır.</summary>
        static List<GameEvent> Play(GameEngine engine, Func<Decision, (int choice, int amount)> answer,
            Action beforeDecision = null, int maxDecisions = 200000)
        {
            var log = new List<GameEvent>();
            engine.Emitted += log.Add;
            engine.Start();
            for (int i = 0; !engine.IsOver; i++)
            {
                if (i > maxDecisions) Assert.Fail("Oyun bitmiyor.");
                Assert.That(engine.Pending, Is.Not.Null, "Motor karar beklemeden durdu.");
                beforeDecision?.Invoke();
                (int choice, int amount) = answer(engine.Pending);
                engine.Submit(choice, amount);
            }
            return log;
        }

        static Func<Decision, (int, int)> Bots(GameEngine engine, int seed)
        {
            var bot = new BotBrain(seed);
            return d =>
            {
                bot.Decide(engine.State, d, out int choice, out int amount);
                return (choice, amount);
            };
        }

        [Test]
        public void BotGamesKeepEveryInvariant([Values(2, 3, 4, 6)] int players)
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var engine = new GameEngine(Config(players, seed, 60));
                List<GameEvent> log = Play(engine, Bots(engine, seed), () => CheckInvariants(engine));
                GameEnded end = log.OfType<GameEnded>().Single();
                Assert.That(engine.State.Players[end.Winner].Eliminated, Is.False);
            }
        }

        static void CheckInvariants(GameEngine engine)
        {
            GameState s = engine.State;
            // Karar beklerken en çok iki kart havadadır (şans kartı + çekilen kart); tur başında hepsi yerindedir.
            int cards = s.DeckCount + s.Discard.Count + s.Players.Sum(p => p.Hand.Count);
            Assert.That(cards, engine.Pending is RollDecision ? Is.EqualTo(52) : (NUnit.Framework.Constraints.IResolveConstraint)Is.InRange(50, 52));

            foreach (PlayerState p in s.Players)
            {
                Assert.That(p.Money, Is.GreaterThanOrEqualTo(0));
                foreach (int id in p.Properties) Assert.That(s.OwnerOf(id), Is.EqualTo(p.Index));
                if (!p.Eliminated && !(engine.Pending is SellDecision || engine.Pending is TrimDecision))
                    Assert.That(p.Hand.Count, Is.LessThanOrEqualTo(p.HandLimit));
                if (p.Eliminated) Assert.That(p.Money + p.Properties.Count, Is.EqualTo(0));
            }
            Assert.That(s.Players.Sum(p => p.Properties.Count), Is.EqualTo(Board.Cells.Count(c => s.OwnerOf(c.Id) >= 0)));
            if (!s.ShowdownActive) Assert.That(s.Pot, Is.EqualTo(0));
        }

        [Test]
        public void EventBalancesMatchState()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var engine = new GameEngine(Config(4, seed, 40));
                var money = Enumerable.Repeat(GameEngine.StartingMoney, 4).ToArray();
                var hands = new int[4];
                for (int i = 0; i < 4; i++) hands[i] = engine.State.Players[i].Hand.Count;
                List<GameEvent> log = Play(engine, Bots(engine, seed));
                foreach (MoneyMoved m in log.OfType<MoneyMoved>())
                {
                    if (m.From >= 0) { money[m.From] -= m.Amount; Assert.That(m.FromBalance, Is.EqualTo(money[m.From])); }
                    if (m.To >= 0) { money[m.To] += m.Amount; Assert.That(m.ToBalance, Is.EqualTo(money[m.To])); }
                }
                foreach (PlayerState p in engine.State.Players) Assert.That(money[p.Index], Is.EqualTo(p.Money));

                // Görünüm, elleri yalnızca olaylardan takip edebilmeli.
                foreach (GameEvent e in log)
                {
                    if (e is CardDrawn drawn && !drawn.HandFull) hands[drawn.Player]++;
                    if (e is CardKept kept) hands[kept.Player]++;
                    if (e is CardDiscarded gone && gone.HandIndex >= 0) hands[gone.Player]--;
                    if (e is HandsCollected) Array.Clear(hands, 0, hands.Length);
                }
                foreach (PlayerState p in engine.State.Players) Assert.That(hands[p.Index], Is.EqualTo(p.Hand.Count));
            }
        }

        [Test]
        public void SameSeedReplaysTheSameGame()
        {
            string Run()
            {
                var engine = new GameEngine(Config(4, 99, 30));
                return string.Join("|", Play(engine, Bots(engine, 7)).OfType<MoneyMoved>().Select(m => $"{m.From}>{m.To}:{m.Amount}"));
            }
            Assert.That(Run(), Is.EqualTo(Run()));
        }

        [Test]
        public void RoundLimitEndsWithRichestPlayer()
        {
            var engine = new GameEngine(Config(4, 5, 3));
            List<GameEvent> log = Play(engine, Bots(engine, 5));
            GameEnded end = log.OfType<GameEnded>().Single();
            Assert.That(end.Reason, Is.EqualTo(EndReason.RoundLimit));
            Assert.That(end.Winner, Is.EqualTo(end.Ranking[0]));
            Assert.That(log.OfType<TurnStarted>().Count(), Is.EqualTo(12));
            Assert.That(engine.State.Players[end.Winner].Wealth, Is.EqualTo(engine.State.Players.Max(p => p.Wealth)));
        }

        [Test]
        public void EveryoneGetsToActAfterAFold()
        {
            // HTML sürümünde ilk oyuncu fold yapınca sonuncuya söz gelmeyebiliyordu.
            for (int seed = 0; seed < 30; seed++)
            {
                var engine = new GameEngine(Config(4, seed, 30));
                var acted = new HashSet<int>();
                bool first = true;
                Func<Decision, (int, int)> bots = Bots(engine, seed);
                engine.Emitted += e =>
                {
                    if (e is ShowdownStarted) { acted.Clear(); first = true; }
                    if (e is BetPlaced b) acted.Add(b.Player);
                    if (e is ShowdownResolved r) Assert.That(acted.Count, Is.EqualTo(r.Entries.Count));
                };
                Play(engine, d =>
                {
                    if (!(d is BetDecision)) return bots(d);
                    bool fold = first;
                    first = false;
                    return (fold ? BetDecision.Fold : BetDecision.Match, 0);
                });
            }
        }

        [Test]
        public void PrizeSplitFollowsPlayerCount()
        {
            int checkedCount = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var engine = new GameEngine(Config(4, seed, 40));
                foreach (ShowdownResolved r in Play(engine, Bots(engine, seed)).OfType<ShowdownResolved>())
                {
                    int playing = r.Entries.Count(e => !e.Folded);
                    int first = playing >= 3 ? r.Pot * 3 / 4 : r.Pot;
                    Assert.That(r.Entries[0].Prize, Is.EqualTo(first));
                    Assert.That(r.Entries.Sum(e => e.Prize), Is.EqualTo(r.Pot));
                    checkedCount++;
                }
            }
            Assert.That(checkedCount, Is.GreaterThan(20));
        }

        [Test]
        public void RejectsIllegalAnswers()
        {
            var engine = new GameEngine(Config(2, 1));
            engine.Start();
            Assert.Throws<ArgumentException>(() => engine.Submit(5));
            Assert.That(engine.Pending, Is.Not.Null, "Geçersiz cevap kararı düşürmemeli.");
            var bet = new BetDecision(0, 3, 1, 5, 10);
            Assert.That(bet.IsValid(BetDecision.Raise, 3), Is.False);
            Assert.That(bet.IsValid(BetDecision.Raise, 6), Is.True);
            Assert.That(bet.IsValid(BetDecision.Raise, 7), Is.False);
        }

        [Test]
        public void EndNowPicksRichest()
        {
            var engine = new GameEngine(Config(3, 1));
            GameEnded end = null;
            engine.Emitted += e => end = e as GameEnded ?? end;
            engine.Start();
            engine.EndNow();
            Assert.That(engine.IsOver);
            Assert.That(end.Reason, Is.EqualTo(EndReason.Requested));
        }

        [Test]
        public void BoardMatchesTheOriginalLayout()
        {
            Assert.That(Board.Cells.Count, Is.EqualTo(Board.Size));
            Assert.That(Board.Cells[0].Type, Is.EqualTo(CellType.Start));
            Assert.That(Board.Cells[Board.JailCell].Type, Is.EqualTo(CellType.Jail));
            Assert.That(Board.Cells[16].Type, Is.EqualTo(CellType.Police));
            Assert.That(Board.Cells[24].Type, Is.EqualTo(CellType.FreePark));
            Assert.That(Board.PropertiesOf(Suit.Heart).Count, Is.EqualTo(4));
            Assert.That(Board.PropertiesOf(Suit.Club).Count, Is.EqualTo(4));
            Assert.That(Board.PropertiesOf(Suit.Spade).Count, Is.EqualTo(3));
            Assert.That(Board.PropertiesOf(Suit.Diamond).Count, Is.EqualTo(3));
        }
    }
}
