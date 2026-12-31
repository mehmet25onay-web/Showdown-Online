using System;
using System.Collections.Generic;

namespace Showdown.Core
{
    /// <summary>
    /// Showdown kurallarının tamamı. Unity'den bağımsızdır.
    /// Kullanım: Start() çağrılır, motor <see cref="Pending"/> dolana kadar ilerler ve olayları
    /// <see cref="Emitted"/> ile yayınlar; cevap <see cref="Submit"/> ile verilir ve akış devam eder.
    /// </summary>
    public sealed class GameEngine
    {
        public const int StartingMoney = 12;
        public const int StartingCards = 2;
        public const int BaseHandLimit = 3;
        public const int StartSalary = 5;
        public const int JailFee = 5;
        public const int Ante = 1;
        public const double LuckyCardChance = 0.20;

        public GameState State { get; }
        public Decision Pending { get; private set; }
        public bool IsOver { get; private set; }
        public int RoundLimit { get; }

        public event Action<GameEvent> Emitted;

        readonly Rng _rng;
        IEnumerator<Decision> _flow;
        Card? _pendingLucky;
        int _showdownTrigger = -1;

        public GameEngine(GameConfig config)
        {
            State = new GameState(config);
            RoundLimit = config.RoundLimit;
            _rng = new Rng(config.Seed);

            for (int s = 0; s < 4; s++)
                for (int r = 0; r < Card.RankCount; r++) State.DeckCards.Add(new Card(r, (Suit)s));
            _rng.Shuffle(State.DeckCards);
            foreach (PlayerState p in State.PlayerArray)
                for (int i = 0; i < StartingCards; i++) p.HandCards.Add(PopDeck());
        }

        public void Start()
        {
            if (_flow != null) throw new InvalidOperationException("Oyun zaten başladı.");
            _flow = GameFlow().GetEnumerator();
            Advance();
        }

        /// <summary>Bekleyen kararı cevaplar ve bir sonraki karara kadar ilerler.</summary>
        public void Submit(int choice, int amount = 0)
        {
            if (Pending == null) throw new InvalidOperationException("Bekleyen karar yok.");
            Pending.SetAnswer(choice, amount);
            Pending = null;
            Advance();
        }

        /// <summary>"Oyunu bitir": en varlıklı oyuncu kazanır.</summary>
        public void EndNow()
        {
            if (IsOver) return;
            Pending = null;
            Finish(RichestAlive(), EndReason.Requested);
        }

        void Advance()
        {
            if (!IsOver && _flow.MoveNext()) Pending = _flow.Current;
        }

        void Emit(GameEvent e) => Emitted?.Invoke(e);

        // ---------------------------------------------------------------- Tur akışı

        IEnumerable<Decision> GameFlow()
        {
            while (true)
            {
                PlayerState p = State.PlayerArray[State.CurrentPlayer];
                Emit(new TurnStarted(p.Index, State.Round));

                foreach (Decision d in TakeTurn(p)) yield return d;
                if (IsOver) yield break;

                if (_showdownTrigger >= 0)
                {
                    foreach (Decision d in RunShowdown()) yield return d;
                    if (IsOver) yield break;
                }
                if (!PassTurn()) yield break;
            }
        }

        /// <summary>Sırayı bir sonraki canlı oyuncuya verir; tur sınırı dolduysa oyunu bitirir.</summary>
        bool PassTurn()
        {
            int next = State.CurrentPlayer;
            do { next = (next + 1) % State.PlayerArray.Length; } while (State.PlayerArray[next].Eliminated);

            if (next <= State.CurrentPlayer)
            {
                if (RoundLimit > 0 && State.Round >= RoundLimit)
                {
                    Finish(RichestAlive(), EndReason.RoundLimit);
                    return false;
                }
                State.Round++;
            }
            State.CurrentPlayer = next;
            return true;
        }

        IEnumerable<Decision> TakeTurn(PlayerState p)
        {
            var roll = new RollDecision(p.Index);
            if (p.InJail)
            {
                foreach (Decision d in JailTurn(p)) yield return d;
                if (p.InJail || p.Eliminated) yield break;
            }
            yield return roll;
            foreach (Decision d in RollAndMove(p)) yield return d;
        }

        /// <summary>1. tur beklenir, 2. turda ödenir ya da 6 aranır, 3. turda serbest kalınır.</summary>
        IEnumerable<Decision> JailTurn(PlayerState p)
        {
            if (p.JailTurns == 0)
            {
                p.JailTurns = 1;
                Emit(new JailWaited(p.Index, 0));
                yield break;
            }
            if (p.JailTurns >= 2)
            {
                Release(p, JailExit.Served);
                yield break;
            }

            var choice = new JailDecision(p.Index, p.Money >= JailFee);
            yield return choice;
            if (choice.Choice == JailDecision.Pay)
            {
                foreach (Decision d in PayOrSell(p, JailFee, MoneyMoved.Bank, MoneyReason.JailFee)) yield return d;
                if (!p.Eliminated) Release(p, JailExit.Paid);
                yield break;
            }

            int value = _rng.RollDie();
            Emit(new DiceRolled(p.Index, value, true));
            if (value == 6)
            {
                Release(p, JailExit.RolledSix);
            }
            else
            {
                p.JailTurns = 2;
                Emit(new JailWaited(p.Index, value));
            }
        }

        void Release(PlayerState p, JailExit how)
        {
            p.InJail = false;
            p.JailTurns = 0;
            Emit(new JailReleased(p.Index, how));
        }

        IEnumerable<Decision> RollAndMove(PlayerState p)
        {
            int value = _rng.RollDie();
            bool lucky = _rng.NextDouble() < LuckyCardChance;
            Emit(new DiceRolled(p.Index, value, false));

            _pendingLucky = null;
            if (lucky && State.DeckCards.Count > 0)
            {
                Card card = PopDeck();
                bool full = p.HandCards.Count >= p.HandLimit;
                Emit(new CardDrawn(p.Index, card, DrawReason.Lucky, full, State.DeckCount));
                if (full) _pendingLucky = card;
                else p.HandCards.Add(card);
            }

            int from = p.Position;
            p.Position = (from + value) % Board.Size;
            Emit(new PawnMoved(p.Index, from, value));
            if (from + value >= Board.Size)
            {
                p.Laps++;
                MoveMoney(MoneyMoved.Bank, p.Index, StartSalary, MoneyReason.Salary);
                if (LeadsLaps(p)) _showdownTrigger = p.Index;
            }

            Cell cell = Board.Cells[p.Position];
            Emit(new CellLanded(p.Index, cell.Id));
            foreach (Decision d in ResolveCell(p, cell)) yield return d;
        }

        bool LeadsLaps(PlayerState p)
        {
            foreach (PlayerState q in State.PlayerArray)
                if (q != p && !q.Eliminated && q.Laps >= p.Laps) return false;
            return true;
        }

        // ---------------------------------------------------------------- Kareler

        IEnumerable<Decision> ResolveCell(PlayerState p, Cell cell)
        {
            switch (cell.Type)
            {
                case CellType.Property:
                    foreach (Decision d in ResolveProperty(p, cell)) yield return d;
                    break;

                case CellType.Suit:
                    if (HasSuit(p, cell.Suit)) MoveMoney(MoneyMoved.Bank, p.Index, 1, MoneyReason.SuitBonus);
                    else foreach (Decision d in PayOrSell(p, 1, MoneyMoved.Bank, MoneyReason.SuitPenalty)) yield return d;
                    break;

                case CellType.Draw:
                    foreach (Decision d in DrawFromCell(p, cell.DrawCount)) yield return d;
                    break;

                case CellType.Police:
                    p.InJail = true;
                    p.JailTurns = 0;
                    p.Position = Board.JailCell;
                    Emit(new PlayerJailed(p.Index));
                    DropPendingLucky(p); // Tutuklanan oyuncu şans kartını alamaz.
                    break;

                case CellType.Spy:
                    foreach (Decision d in Spy(p)) yield return d;
                    break;

                case CellType.Swap:
                    foreach (Decision d in Swap(p)) yield return d;
                    break;
            }

            if (p.Eliminated) DropPendingLucky(p);
            else foreach (Decision d in ResolvePendingLucky(p)) yield return d;
        }

        void DropPendingLucky(PlayerState p)
        {
            if (!_pendingLucky.HasValue) return;
            Discard(p, -1, _pendingLucky.Value);
            _pendingLucky = null;
        }

        IEnumerable<Decision> ResolveProperty(PlayerState p, Cell cell)
        {
            int owner = State.Owners[cell.Id];
            if (owner == GameState.NoOwner)
            {
                foreach (Decision d in ResolvePendingLucky(p)) yield return d;
                if (p.Money < cell.Price) yield break;
                var buy = new BuyDecision(p.Index, cell.Id);
                yield return buy;
                if (buy.Choice != Decision.Yes) yield break;

                MoveMoney(p.Index, MoneyMoved.Bank, cell.Price, MoneyReason.Purchase);
                p.PropertyIds.Add(cell.Id);
                State.Owners[cell.Id] = p.Index;
                Emit(new PropertyBought(p.Index, cell.Id, State.HasFullSet(p.Index, cell.Suit)));
            }
            else if (owner == p.Index)
            {
                foreach (Decision d in ResolvePendingLucky(p)) yield return d;
                int level = State.Levels[cell.Id];
                if (level >= Board.MaxLevel || p.Money < cell.UpgradeCost) yield break;
                int rent = State.RentOf(cell.Id);
                var upgrade = new UpgradeDecision(p.Index, cell.Id, cell.UpgradeCost, rent, rent / level * (level + 1));
                yield return upgrade;
                if (upgrade.Choice != Decision.Yes) yield break;

                MoveMoney(p.Index, MoneyMoved.Bank, cell.UpgradeCost, MoneyReason.Upgrade);
                State.Levels[cell.Id] = level + 1;
                Emit(new PropertyUpgraded(p.Index, cell.Id, level + 1));
            }
            else
            {
                foreach (Decision d in PayOrSell(p, State.RentOf(cell.Id), owner, MoneyReason.Rent)) yield return d;
            }
        }

        static bool HasSuit(PlayerState p, Suit suit)
        {
            foreach (Card c in p.HandCards) if (c.Suit == suit) return true;
            return false;
        }

        IEnumerable<Decision> DrawFromCell(PlayerState p, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!EnsureDeck()) yield break;
                Card card = PopDeck();
                bool full = p.HandCards.Count >= p.HandLimit;
                Emit(new CardDrawn(p.Index, card, DrawReason.Cell, full, State.DeckCount));
                if (full)
                {
                    // El doluysa tek kart için seçim yapılır, kalan çekiş hakkı yanar.
                    foreach (Decision d in KeepOrDiscard(p, card)) yield return d;
                    yield break;
                }
                p.HandCards.Add(card);
            }
        }

        IEnumerable<Decision> ResolvePendingLucky(PlayerState p)
        {
            if (!_pendingLucky.HasValue) yield break;
            Card card = _pendingLucky.Value;
            _pendingLucky = null;
            if (p.HandCards.Count < p.HandLimit)
            {
                p.HandCards.Add(card);
                Emit(new CardKept(p.Index, card));
                yield break;
            }
            foreach (Decision d in KeepOrDiscard(p, card)) yield return d;
        }

        IEnumerable<Decision> KeepOrDiscard(PlayerState p, Card newCard)
        {
            var choice = new DiscardDecision(p.Index, newCard, p.HandCards.Count);
            yield return choice;
            if (choice.Choice == DiscardDecision.DiscardNewCard)
            {
                Discard(p, -1, newCard);
                yield break;
            }
            DiscardFromHand(p, choice.Choice);
            p.HandCards.Add(newCard);
            Emit(new CardKept(p.Index, newCard));
        }

        IEnumerable<Decision> Spy(PlayerState p)
        {
            var targets = new List<int>();
            foreach (PlayerState q in State.PlayerArray) if (q != p && !q.Eliminated) targets.Add(q.Index);
            if (targets.Count == 0) yield break;
            var pick = new SpyTargetDecision(p.Index, targets);
            yield return pick;
            Emit(new SpyUsed(p.Index, pick.Choice));
            yield return new SpyRevealDecision(p.Index, pick.Choice, State.PlayerArray[pick.Choice].HandCards.ToArray());
        }

        IEnumerable<Decision> Swap(PlayerState p)
        {
            if (p.HandCards.Count == 0) yield break;
            var pick = new SwapDecision(p.Index, p.HandCards.Count);
            yield return pick;
            if (pick.Choice == SwapDecision.Skip) yield break;
            DiscardFromHand(p, pick.Choice);
            if (!EnsureDeck()) yield break;
            Card card = PopDeck();
            Emit(new CardDrawn(p.Index, card, DrawReason.Swap, false, State.DeckCount));
            p.HandCards.Add(card);
        }

        // ---------------------------------------------------------------- Para ve arsa

        /// <summary>Ödeme yapar; para yetmezse arsa sattırır, o da yetmezse oyuncu iflas eder.</summary>
        IEnumerable<Decision> PayOrSell(PlayerState p, int amount, int creditor, MoneyReason reason)
        {
            bool sold = false;
            while (p.Money < amount && p.PropertyIds.Count > 0)
            {
                var sell = new SellDecision(p.Index, amount, p.Money, p.PropertyIds.ToArray());
                yield return sell;
                SellProperty(p, sell.Choice);
                sold = true;
            }

            MoveMoney(p.Index, creditor, Math.Min(amount, p.Money), reason);
            if (p.Money <= 0 && p.PropertyIds.Count == 0)
            {
                p.Eliminated = true;
                Emit(new PlayerEliminated(p.Index));
                if (State.AliveCount == 1) Finish(RichestAlive(), EndReason.LastStanding);
                yield break;
            }

            while (sold && p.HandCards.Count > p.HandLimit)
            {
                var trim = new TrimDecision(p.Index, p.HandCards.Count - p.HandLimit, p.HandCards.Count);
                yield return trim;
                DiscardFromHand(p, trim.Choice);
            }
        }

        void SellProperty(PlayerState p, int cellId)
        {
            p.PropertyIds.Remove(cellId);
            State.Owners[cellId] = GameState.NoOwner;
            State.Levels[cellId] = 1;
            Emit(new PropertySold(p.Index, cellId));
            MoveMoney(MoneyMoved.Bank, p.Index, Board.Cells[cellId].Price, MoneyReason.PropertySale);
        }

        void MoveMoney(int from, int to, int amount, MoneyReason reason)
        {
            if (amount <= 0) return;
            int fromBalance = ChangeBalance(from, -amount);
            int toBalance = ChangeBalance(to, amount);
            Emit(new MoneyMoved(from, to, amount, reason, fromBalance, toBalance));
        }

        int ChangeBalance(int account, int delta)
        {
            if (account == MoneyMoved.Bank) return 0;
            if (account == MoneyMoved.PotAccount) return State.Pot += delta;
            return State.PlayerArray[account].Money += delta;
        }

        // ---------------------------------------------------------------- Kartlar

        Card PopDeck()
        {
            int last = State.DeckCards.Count - 1;
            Card c = State.DeckCards[last];
            State.DeckCards.RemoveAt(last);
            return c;
        }

        bool EnsureDeck()
        {
            if (State.DeckCards.Count > 0) return true;
            if (State.DiscardCards.Count == 0) return false;
            State.DeckCards.AddRange(State.DiscardCards);
            State.DiscardCards.Clear();
            _rng.Shuffle(State.DeckCards);
            Emit(new DeckReshuffled(State.DeckCount));
            return true;
        }

        void DiscardFromHand(PlayerState p, int index)
        {
            Card c = p.HandCards[index];
            p.HandCards.RemoveAt(index);
            Discard(p, index, c);
        }

        void Discard(PlayerState p, int handIndex, Card card)
        {
            State.DiscardCards.Add(card);
            Emit(new CardDiscarded(p.Index, handIndex, card));
        }

        // ---------------------------------------------------------------- Showdown

        IEnumerable<Decision> RunShowdown()
        {
            int trigger = _showdownTrigger;
            _showdownTrigger = -1;
            State.ShowdownActive = true;
            Emit(new ShowdownStarted(trigger));

            foreach (PlayerState p in State.PlayerArray)
            {
                if (p.Eliminated) continue;
                foreach (Decision d in PayOrSell(p, Ante, MoneyMoved.PotAccount, MoneyReason.Ante)) yield return d;
                if (IsOver) yield break;
            }

            int n = State.PlayerArray.Length;
            var bets = new int[n];
            var folded = new bool[n];
            foreach (Decision d in BettingRound(bets, folded)) yield return d;
            ResolveShowdown(folded);
            State.ShowdownActive = false;
        }

        /// <summary>
        /// Herkes en az bir kez konuşur; bahis artırılınca diğerleri yeniden konuşur.
        /// </summary>
        IEnumerable<Decision> BettingRound(int[] bets, bool[] folded)
        {
            int n = State.PlayerArray.Length;
            var mustAct = new bool[n];
            int active = 0, currentBet = Ante;
            for (int i = 0; i < n; i++)
            {
                if (State.PlayerArray[i].Eliminated) continue;
                bets[i] = Ante;
                mustAct[i] = true;
                active++;
            }

            for (int i = 0; active > 1 && Array.IndexOf(mustAct, true) >= 0; i = (i + 1) % n)
            {
                if (!mustAct[i]) continue;
                mustAct[i] = false;
                PlayerState p = State.PlayerArray[i];
                if (p.Money == 0)
                {
                    // Parası biten oyuncu all-in sayılır ve elinde kalır.
                    Emit(new BetPlaced(i, BetAction.Stand, 0, currentBet, State.Pot));
                    continue;
                }

                var bet = new BetDecision(i, currentBet, bets[i], p.Money, State.Pot);
                yield return bet;
                if (bet.Choice == BetDecision.Fold)
                {
                    folded[i] = true;
                    active--;
                    Emit(new BetPlaced(i, BetAction.Fold, 0, currentBet, State.Pot));
                    continue;
                }

                bool raise = bet.Choice == BetDecision.Raise;
                int pay = raise ? bet.Amount - bets[i] : Math.Min(bet.ToCall, p.Money);
                MoveMoney(i, MoneyMoved.PotAccount, pay, MoneyReason.Bet);
                bets[i] += pay;
                if (raise)
                {
                    currentBet = bets[i];
                    for (int j = 0; j < n; j++)
                        if (j != i && !folded[j] && !State.PlayerArray[j].Eliminated) mustAct[j] = true;
                }
                BetAction action = raise ? BetAction.Raise : pay > 0 ? BetAction.Call : BetAction.Stand;
                Emit(new BetPlaced(i, action, pay, currentBet, State.Pot));
            }
        }

        /// <summary>2 kişide kazanan hepsini, 3+ kişide birinci potun %75'ini, ikinci kalanını alır.</summary>
        void ResolveShowdown(bool[] folded)
        {
            var order = new List<int>();
            var values = new HandValue[State.PlayerArray.Length];
            foreach (PlayerState p in State.PlayerArray)
            {
                if (p.Eliminated || folded[p.Index]) continue;
                values[p.Index] = HandEvaluator.Evaluate(p.HandCards);
                int at = order.Count;
                while (at > 0 && values[order[at - 1]].Score < values[p.Index].Score) at--;
                order.Insert(at, p.Index);
            }

            int pot = State.Pot;
            int first = order.Count >= 3 ? pot * 3 / 4 : pot;
            var entries = new List<ShowdownEntry>();
            for (int i = 0; i < order.Count; i++)
            {
                int prize = i == 0 ? first : i == 1 ? pot - first : 0;
                entries.Add(new ShowdownEntry(order[i], prize, false, values[order[i]], State.PlayerArray[order[i]].HandCards.ToArray()));
            }
            foreach (PlayerState p in State.PlayerArray)
                if (!p.Eliminated && folded[p.Index])
                    entries.Add(new ShowdownEntry(p.Index, 0, true, HandValue.Empty, Array.Empty<Card>()));

            Emit(new ShowdownResolved(entries, pot));
            foreach (ShowdownEntry e in entries) MoveMoney(MoneyMoved.PotAccount, e.Player, e.Prize, MoneyReason.Prize);

            foreach (PlayerState p in State.PlayerArray)
            {
                State.DiscardCards.AddRange(p.HandCards);
                p.HandCards.Clear();
            }
            Emit(new HandsCollected());
            foreach (PlayerState p in State.PlayerArray)
            {
                if (p.Eliminated || !EnsureDeck()) continue;
                Card card = PopDeck();
                p.HandCards.Add(card);
                Emit(new CardDrawn(p.Index, card, DrawReason.NewHand, false, State.DeckCount));
            }
        }

        // ---------------------------------------------------------------- Bitiş

        int RichestAlive()
        {
            foreach (int i in State.RankByWealth()) if (!State.PlayerArray[i].Eliminated) return i;
            throw new InvalidOperationException("Canlı oyuncu kalmadı.");
        }

        void Finish(int winner, EndReason reason)
        {
            IsOver = true;
            Emit(new GameEnded(winner, reason, State.RankByWealth()));
        }
    }
}
