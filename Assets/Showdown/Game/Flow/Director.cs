using System;
using System.Collections;
using System.Collections.Generic;
using Showdown.Core;
using UnityEngine;

namespace Showdown.Game
{
    /// <summary>
    /// Kural motorunun olaylarını sırayla sahnede oynatır, sonra bekleyen kararı insana ya da bota sorar.
    /// Online modda motorun yerini ağdan gelen olaylar alabilir; oynatma kısmı aynı kalır.
    /// </summary>
    public sealed class Director : MonoBehaviour
    {
        const float WalkSpeed = 6.4f;

        public TableView Table;
        public CameraRig Rig;
        public Effects Fx;
        public AudioHub Audio;
        public Hud Hud;
        public Prompt Prompt;
        public Screens Screens;

        public GameEngine Engine { get; private set; }
        public IReadOnlyList<Seat> Seats => _seats;
        public bool BotActing { get; private set; }
        /// <summary>Oyun bitince dolar.</summary>
        public GameEnded Result { get; private set; }

        readonly Queue<GameEvent> _queue = new Queue<GameEvent>();
        readonly List<Seat> _seats = new List<Seat>();
        BotBrain _bots;
        DiceView _dice;
        GameConfig _config;
        readonly List<GameObject> _tableCards = new List<GameObject>();
        readonly int[] _levels = new int[Board.Size];
        int _turn = -1, _privateFor = -1, _humans;
        bool _endRequested, _showdown;

        // Ekranda görünen arsa durumu (motor önde gittiği için GameState'ten okunmaz).
        public int OwnerOf(int cell) => _seats.FindIndex(s => s.Properties.Contains(cell));
        public int LevelOf(int cell) => _levels[cell];
        public int RentOf(int cell)
        {
            Cell c = Board.Cells[cell];
            int owner = OwnerOf(cell);
            bool full = owner >= 0 && _seats[owner].CountOf(c.Suit) == Board.PropertiesOf(c.Suit).Count;
            return (full ? c.FullSetRent : c.Rent) * Mathf.Max(1, _levels[cell]);
        }

        /// <summary>Duraklatma menüsünden "oyunu şimdi bitir".</summary>
        public void RequestEnd()
        {
            _endRequested = true;
            Prompt.Abort = true;
        }

        public IEnumerator Run(GameConfig config)
        {
            _config = config;
            Engine = new GameEngine(config);
            Engine.Emitted += _queue.Enqueue;
            _bots = new BotBrain(config.Seed ^ 0x5bd1e995);
            _dice = DiceView.Create(Table.transform);

            for (int i = 0; i < Engine.State.Players.Count; i++)
            {
                var seat = new Seat(Engine.State.Players[i]);
                seat.Pawn = PawnView.Create(seat.Character, seat.Color, Table.transform);
                seat.Pawn.Place(BoardLayout.PawnSpot(0, i, Engine.State.Players.Count), BoardLayout.LeavingYaw(0));
                _seats.Add(seat);
                if (!seat.IsBot) _humans++;
            }
            Hud.Begin(_seats);
            Hud.SetRound(1, config.RoundLimit);
            SetDeck(Engine.State.DeckCount);
            Hud.SetViewer(_humans == 1 ? _seats.Find(s => !s.IsBot) : null);

            Audio.Play("gameStart");
            Rig.Orbit(new Vector3(-9, 1, -11), 11, 24, 60, 14);
            Rig.Snap();
            Hud.Banner("Oyun başlıyor", config.RoundLimit > 0 ? $"{config.RoundLimit} tur sonunda en zengin kazanır" : "Son kalan kazanır", 2.2f);
            yield return new WaitForSeconds(2.2f);

            Engine.Start();
            while (true)
            {
                while (_queue.Count > 0) yield return Play(_queue.Dequeue());
                if (Engine.IsOver) yield break;
                if (_endRequested)
                {
                    Engine.EndNow();
                    continue;
                }

                Decision decision = Engine.Pending;
                int choice = 0, amount = 0;
                bool answered = false;
                Seat seat = _seats[decision.Player];
                if (seat.IsBot)
                {
                    _bots.Decide(Engine.State, decision, out choice, out amount);
                    yield return new WaitForSeconds(ThinkTime(decision));
                    answered = true;
                }
                else
                {
                    yield return HandOver(seat);
                    FocusFor(decision, seat);
                    yield return Prompt.Ask(decision, seat, _seats, (c, a) => { choice = c; amount = a; answered = true; });
                }
                if (answered && !_endRequested) Engine.Submit(choice, amount);
            }
        }

        static float ThinkTime(Decision decision)
        {
            if (decision is RollDecision) return 0.45f;
            if (decision is SpyRevealDecision) return 0.9f;
            return decision is BetDecision ? 1.0f : 0.65f;
        }

        /// <summary>Birden çok insan varsa ekranı bir sonrakine devreder; tek insanda hiçbir şey sormaz.</summary>
        IEnumerator HandOver(Seat seat)
        {
            if (_humans < 2 || _privateFor == seat.Index) yield break;
            Hud.SetViewer(null);
            Audio.Play("devicePass");
            yield return Screens.PassDevice(seat);
            _privateFor = seat.Index;
            Hud.SetViewer(seat);
        }

        void FocusFor(Decision decision, Seat seat)
        {
            if (decision is BetDecision) LookOverShoulder(seat);
        }

        // ---------------------------------------------------------------- Olaylar

        IEnumerator Play(GameEvent e)
        {
            switch (e)
            {
                case TurnStarted x: return OnTurn(x);
                case DiceRolled x: return OnDice(x);
                case PawnMoved x: return OnMove(x);
                case CellLanded x: return OnLanded(x);
                case MoneyMoved x: return OnMoney(x);
                case CardDrawn x: return OnCardDrawn(x);
                case CardDiscarded x: return OnCardDiscarded(x);
                case CardKept x: return OnCardKept(x);
                case DeckReshuffled x: return OnReshuffle(x);
                case PropertyBought x: return OnBought(x);
                case PropertyUpgraded x: return OnUpgraded(x);
                case PropertySold x: return OnSold(x);
                case PlayerJailed x: return OnJailed(x);
                case JailWaited x: return OnJailWaited(x);
                case JailReleased x: return OnReleased(x);
                case SpyUsed x: return OnSpy(x);
                case PlayerEliminated x: return OnEliminated(x);
                case ShowdownStarted x: return OnShowdown(x);
                case BetPlaced x: return OnBet(x);
                case ShowdownResolved x: return OnResolved(x);
                case HandsCollected _: return OnCollected();
                case GameEnded x: return OnEnded(x);
                default: throw new InvalidOperationException("Bilinmeyen olay: " + e.GetType().Name);
            }
        }

        IEnumerator OnTurn(TurnStarted e)
        {
            Seat seat = _seats[e.Player];
            if (_turn >= 0) _seats[_turn].Pawn.SetActiveTurn(false);
            _turn = e.Player;
            BotActing = seat.IsBot;
            yield return _dice.Vanish();
            Table.Highlight(-1, Color.white);

            seat.Pawn.SetActiveTurn(true);
            if (!seat.InJail)
            {
                Arrange(seat.Cell, null);
                seat.Pawn.Face(BoardLayout.LeavingYaw(seat.Cell));
            }
            Rig.Follow(seat.Pawn, seat.InJail);
            Hud.SetTurn(e.Player);
            Hud.SetRound(e.Round, _config.RoundLimit);
            Hud.Banner(seat.IsBot ? $"Sıra {seat.Name} oyuncusunda" : _humans == 1 ? "Sıra sende" : $"Sıra {seat.Name} oyuncusunda", "", 1.3f);
            Audio.Play("passStart", 0.5f);
            yield return new WaitForSeconds(seat.IsBot ? 0.7f : 0.55f);
        }

        IEnumerator OnDice(DiceRolled e)
        {
            Seat seat = _seats[e.Player];
            yield return _dice.Vanish();
            Vector3 from = seat.Pawn.transform.position + Vector3.up * 1.6f;
            int side = BoardLayout.SideOf(seat.Cell);
            Vector3 center = BoardLayout.Center(seat.Cell);
            // Zar tahtanın iç tarafına, piyonun biraz önüne düşer; kareleri kapatmaz.
            Vector3 landing = seat.InJail
                ? new Vector3(9f, 0, -8.6f)
                : center + BoardLayout.TravelOf(side) * 3.2f - BoardLayout.OutwardOf(side) * 3.6f;
            landing.x = Mathf.Clamp(landing.x, -8.8f, 8.8f);
            landing.z = Mathf.Clamp(landing.z, -8.8f, 8.8f);

            Audio.Play("diceRattle");
            yield return _dice.Throw(from, landing, e.Value, () => Audio.Play("diceLand", 0.7f));
            Hud.Float(landing + Vector3.up * 1.4f, e.Value.ToString(), "dice-number");
            if (e.ForJail) Log(seat, e.Value == 6 ? "hapisten çıkmak için 6 attı" : $"hapiste {e.Value} attı");
            yield return new WaitForSeconds(0.45f);
        }

        IEnumerator OnMove(PawnMoved e)
        {
            Seat seat = _seats[e.Player];
            var path = new List<Vector3>();
            for (int i = 1; i < e.Steps; i++) path.Add(BoardLayout.Center((e.From + i) % Board.Size));
            List<Seat> there = Standing(e.To);
            path.Add(BoardLayout.PawnSpot(e.To, there.Count, there.Count + 1));

            seat.Cell = e.To;
            if (e.From + e.Steps >= Board.Size) seat.Laps++;
            Arrange(e.From, null);
            if (there.Count > 0) Arrange(e.To, seat);
            yield return seat.Pawn.Walk(path, WalkSpeed, i => Audio.Play("pawnStep", 0.8f));
            seat.Pawn.Face(BoardLayout.ArrivingYaw(e.To));
            Hud.Refresh(seat);
        }

        IEnumerator OnLanded(CellLanded e)
        {
            Seat seat = _seats[e.Player];
            Cell cell = Board.Cells[e.CellId];
            Table.Highlight(e.CellId, seat.Color);
            Hud.Banner(cell.Name, cell.Type == CellType.Property ? "" : Texts.Describe(cell), cell.Type == CellType.Property ? 1.1f : 2.4f);
            Log(seat, $"{cell.Name} karesine geldi");
            if (cell.Type == CellType.FreePark) Audio.Play("freePark");
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator OnMoney(MoneyMoved e)
        {
            Vector3 from = Account(e.From), to = Account(e.To);
            switch (e.Reason)
            {
                case MoneyReason.Salary: Audio.Play("salary"); break;
                case MoneyReason.Rent: Audio.Play("payRent"); break;
                case MoneyReason.SuitBonus: Audio.Play("suitBonus"); break;
                case MoneyReason.SuitPenalty: Audio.Play("suitPenalty"); break;
                case MoneyReason.Prize: Audio.Play("winRound"); break;
                case MoneyReason.Purchase: case MoneyReason.Upgrade: break;
                default: Audio.Play("payRent", 0.5f); break;
            }
            if (e.From >= 0)
            {
                Balance(e.From, e.FromBalance);
                Hud.Float(_seats[e.From].Pawn.HeadPoint, $"-{e.Amount} {Texts.Money(e.Reason)}", "minus");
            }
            if (e.From == MoneyMoved.PotAccount) SetPot(e.FromBalance);

            yield return Fx.FlyCoins(from, to, e.Amount, () =>
            {
                if (e.To >= 0)
                {
                    Balance(e.To, e.ToBalance);
                    Hud.Float(_seats[e.To].Pawn.HeadPoint, $"+{e.Amount} {Texts.Money(e.Reason)}", "plus");
                }
                if (e.To == MoneyMoved.PotAccount) SetPot(e.ToBalance);
            });

            if (e.Reason == MoneyReason.Rent) Log(_seats[e.From], $"{_seats[e.To].Name} oyuncusuna {e.Amount} kira ödedi");
            else if (e.To >= 0) Log(_seats[e.To], $"+{e.Amount} altın ({Texts.Money(e.Reason)})");
            else if (e.Reason != MoneyReason.Ante && e.Reason != MoneyReason.Bet) Log(_seats[e.From], $"-{e.Amount} altın ({Texts.Money(e.Reason)})");
        }

        IEnumerator OnCardDrawn(CardDrawn e)
        {
            Seat seat = _seats[e.Player];
            bool mine = Hud.Viewer == seat;
            Vector3 from = Table.Deck.Top;
            SetDeck(e.DeckLeft);
            Audio.Play(e.Reason == DrawReason.Lucky ? "luckyCard" : e.Reason == DrawReason.Swap ? "swapCard" : "drawCard");
            if (e.Reason == DrawReason.Lucky)
            {
                Hud.Float(seat.Pawn.HeadPoint, "Şans kartı!", "plus");
                Fx.Sparks(seat.Pawn.HeadPoint, new Color(1f, 0.8f, 0.3f));
            }
            yield return Fx.FlyCard(Art.CardBack, from, seat.Pawn.transform.position + Vector3.up * 1.4f, false, false, e.Reason == DrawReason.NewHand ? 0.32f : 0.5f, 0.35f);
            if (mine)
            {
                string title = e.Reason == DrawReason.Lucky ? "ŞANS KARTI" : e.Reason == DrawReason.NewHand ? "YENİ ELİN" : e.HandFull ? "ELİN DOLU" : "KART ÇEKTİN";
                Hud.RevealCard(title, e.Card, 1.1f);
                yield return new WaitForSeconds(1.0f);
            }
            if (!e.HandFull) seat.Hand.Add(e.Card);
            Hud.Refresh(seat);
            if (e.Reason != DrawReason.NewHand) Log(seat, e.Reason == DrawReason.Lucky ? "şans kartı buldu" : "kart çekti");
        }

        IEnumerator OnCardDiscarded(CardDiscarded e)
        {
            Seat seat = _seats[e.Player];
            if (e.HandIndex >= 0) seat.Hand.RemoveAt(e.HandIndex);
            Hud.Refresh(seat);
            Audio.Play("discardCard");
            Texture2D face = Art.CardFace(e.Card);
            yield return Fx.FlyCard(face, seat.Pawn.transform.position + Vector3.up * 1.4f, Table.Discard.Top, true, true, 0.45f);
            Table.Discard.Set(Table.Discard.Count + 1, face);
            Log(seat, $"{Texts.SuitName(e.Card.Suit)} {e.Card.RankName} attı");
        }

        IEnumerator OnCardKept(CardKept e)
        {
            Seat seat = _seats[e.Player];
            seat.Hand.Add(e.Card);
            Hud.Refresh(seat);
            yield break;
        }

        IEnumerator OnReshuffle(DeckReshuffled e)
        {
            Audio.Play("reshuffle");
            Hud.Banner("Deste karıştırıldı", "", 1.2f);
            Table.Discard.Set(0);
            SetDeck(e.DeckCount);
            yield return new WaitForSeconds(0.7f);
        }

        IEnumerator OnBought(PropertyBought e)
        {
            Seat seat = _seats[e.Player];
            Cell cell = Board.Cells[e.CellId];
            seat.Properties.Add(e.CellId);
            _levels[e.CellId] = 1;
            Hud.Refresh(seat);
            Audio.Play("buyProp");
            yield return Table.Construct(e.CellId, 1, seat.Color, seat.Character);
            Fx.Confetti(Table.BuildingTop(e.CellId), e.CompletesSet ? 70 : 26, 5);
            Log(seat, $"{cell.Name} arsasını aldı");
            if (e.CompletesSet)
            {
                Hud.Banner($"{Texts.SuitName(cell.Suit)} seti tamam!", $"{seat.Name} artık bu renkte yüksek kira alır", 2.2f);
                Audio.Play("winRound");
                Cheer(seat, true);
                yield return new WaitForSeconds(1.4f);
                Cheer(seat, false);
            }
            yield return new WaitForSeconds(0.35f);
        }

        IEnumerator OnUpgraded(PropertyUpgraded e)
        {
            Seat seat = _seats[e.Player];
            _levels[e.CellId] = e.Level;
            Audio.Play("buyProp");
            yield return Table.Construct(e.CellId, e.Level, seat.Color, seat.Character);
            Fx.Confetti(Table.BuildingTop(e.CellId), 30, 5);
            Log(seat, $"{Board.Cells[e.CellId].Name} arsasını {e.Level}. seviyeye çıkardı");
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator OnSold(PropertySold e)
        {
            Seat seat = _seats[e.Player];
            seat.Properties.Remove(e.CellId);
            _levels[e.CellId] = 0;
            Hud.Refresh(seat);
            Log(seat, $"{Board.Cells[e.CellId].Name} arsasını sattı");
            yield return Table.Demolish(e.CellId);
        }

        IEnumerator OnJailed(PlayerJailed e)
        {
            Seat seat = _seats[e.Player];
            Audio.Play("police");
            Hud.Banner("Tutuklandın!", $"{seat.Name} hapse gidiyor", 1.8f);
            Rig.Shake(1f);
            seat.Pawn.Body.Sad = true;
            yield return new WaitForSeconds(0.8f);

            int from = seat.Cell;
            seat.Cell = Board.JailCell;
            seat.InJail = true;
            Arrange(from, null);
            Rig.Follow(seat.Pawn, true, 7.5f);
            int inmates = _seats.FindAll(s => s.InJail && !s.Out).Count;
            yield return seat.Pawn.Jump(BoardLayout.JailSpot(inmates - 1, inmates), 0, 7f, 1.5f);
            ArrangeJail();
            Audio.Play("jailClank");
            Rig.Shake(0.7f);
            Hud.Refresh(seat);
            Log(seat, "hapse girdi");
            yield return new WaitForSeconds(0.7f);
        }

        IEnumerator OnJailWaited(JailWaited e)
        {
            Seat seat = _seats[e.Player];
            Hud.Banner(e.Roll > 0 ? "6 gelmedi" : "Hapiste bekliyor", $"{seat.Name} bu turu hapiste geçiriyor", 1.5f);
            Log(seat, "turu hapiste geçirdi");
            yield return new WaitForSeconds(1.2f);
        }

        IEnumerator OnReleased(JailReleased e)
        {
            Seat seat = _seats[e.Player];
            Audio.Play("jailClank");
            string how = e.How == JailExit.Paid ? "Kefaleti ödedi" : e.How == JailExit.RolledSix ? "6 attı" : "Cezası bitti";
            Hud.Banner("Serbest!", $"{seat.Name}: {how}", 1.5f);
            Log(seat, "hapisten çıktı");
            seat.Pawn.Body.Sad = false;
            List<Seat> there = Standing(Board.JailCell);
            seat.InJail = false;
            yield return seat.Pawn.Jump(BoardLayout.PawnSpot(Board.JailCell, there.Count, there.Count + 1), BoardLayout.LeavingYaw(Board.JailCell), 3.6f, 0.8f);
            Arrange(Board.JailCell, null);
            ArrangeJail();
            Rig.Follow(seat.Pawn);
            Hud.Refresh(seat);
            yield return _dice.Vanish();
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator OnSpy(SpyUsed e)
        {
            Seat spy = _seats[e.Player], target = _seats[e.Target];
            Audio.Play("spyReveal");
            Fx.Sparks(target.Pawn.HeadPoint, new Color(0.88f, 0.64f, 0.35f), 24);
            Hud.Float(target.Pawn.HeadPoint, "Casus!", "minus");
            Hud.Banner("Casus", $"{spy.Name}, {target.Name} oyuncusunun eline bakıyor", 1.7f);
            Log(spy, $"{target.Name} oyuncusunun eline baktı");
            yield return new WaitForSeconds(0.6f);
        }

        IEnumerator OnEliminated(PlayerEliminated e)
        {
            Seat seat = _seats[e.Player];
            Audio.Play("eliminated");
            Hud.Banner($"{seat.Name} elendi", "Altını ve arsası kalmadı", 2.4f);
            Log(seat, "elendi");
            if (!_showdown) Rig.Follow(seat.Pawn, true, 8);
            yield return seat.Pawn.Fall();
            seat.Out = true;
            Hud.Refresh(seat);
            if (!_showdown) Arrange(seat.Cell, null);
        }

        // ---------------------------------------------------------------- Showdown

        IEnumerator OnShowdown(ShowdownStarted e)
        {
            _showdown = true;
            Audio.Play("showdown");
            yield return _dice.Vanish();
            Table.Highlight(-1, Color.white);
            Table.SetLogoVisible(false);
            Hud.Banner("SHOWDOWN", $"{_seats[e.TriggeredBy].Name} tur sayısında öne geçti", 2.4f);
            Log(_seats[e.TriggeredBy], "Showdown başlattı");
            SetPot(0);
            Rig.Orbit(new Vector3(0, 1.2f, 0), 15.5f, 34, BoardLayout.LeavingYaw(BoardLayout.SideOf(_seats[e.TriggeredBy].Cell)), 9);

            List<Seat> alive = _seats.FindAll(s => !s.Out);
            for (int i = 0; i < alive.Count; i++)
            {
                float yaw = BoardLayout.YawOf(-BoardLayout.ShowdownDirection(i, alive.Count));
                StartCoroutine(alive[i].Pawn.Jump(BoardLayout.ShowdownSpot(i, alive.Count), yaw, 5f, 1.1f));
                yield return new WaitForSeconds(0.12f);
            }
            yield return new WaitForSeconds(1.5f);
        }

        /// <summary>Bahis sırası gelen oyuncunun omzunun üstünden potu gösterir.</summary>
        void LookOverShoulder(Seat seat) => Rig.Orbit(new Vector3(0, 0.9f, 0), 13.5f, 27, seat.Pawn.TargetYaw + 14);

        IEnumerator OnBet(BetPlaced e)
        {
            Seat seat = _seats[e.Player];
            string text;
            switch (e.Action)
            {
                case BetAction.Fold: text = "Fold"; Audio.Play("fold"); seat.Pawn.Body.Sad = true; break;
                case BetAction.Raise: text = $"Raise {e.CurrentBet}"; Audio.Play("raise"); break;
                case BetAction.Call: text = "Call"; Audio.Play("endTurnClick"); break;
                default: text = seat.Money == 0 ? "All-in" : "Stand"; Audio.Play("endTurnClick"); break;
            }
            foreach (Seat s in _seats) s.Pawn.SetActiveTurn(s == seat);
            Hud.SetTurn(e.Player);
            Hud.Float(seat.Pawn.HeadPoint + Vector3.up * 0.4f, text, e.Action == BetAction.Fold ? "minus speech" : "speech");
            Log(seat, text);
            yield return new WaitForSeconds(0.75f);
        }

        IEnumerator OnResolved(ShowdownResolved e)
        {
            Rig.Orbit(new Vector3(0, 0.6f, 0), 15, 48, Rig.transform.eulerAngles.y, 7);
            foreach (ShowdownEntry entry in e.Entries)
            {
                if (entry.Folded) continue;
                Audio.Play("drawCard");
                LayCards(_seats[entry.Player], entry.Cards);
                yield return new WaitForSeconds(0.25f);
            }
            Seat winner = _seats[e.Entries[0].Player];
            yield return new WaitForSeconds(0.9f);
            string hand = e.Entries[0].Value.IsEmpty ? "" : Texts.Hand(e.Entries[0].Value.Category);
            Hud.Banner($"{winner.Name} kazandı!", hand, 2.2f);
            Log(winner, $"Showdown'ı kazandı ({hand})");
            Cheer(winner, true);
            Fx.Confetti(winner.Pawn.HeadPoint, 60);
            yield return Screens.ShowdownResult(e, _seats, _humans > 0);
        }

        /// <summary>Eli, sahibinin önüne yüzü açık dizer; üst kenarlar ortaya bakar.</summary>
        void LayCards(Seat seat, IReadOnlyList<Card> cards)
        {
            Vector3 inward = -seat.Pawn.transform.position;
            inward.y = 0;
            inward.Normalize();
            var right = new Vector3(inward.z, 0, -inward.x);
            Vector3 middle = -inward * (BoardLayout.ShowdownRadius - 1.95f) + Vector3.up * BoardLayout.FeltY;
            float gap = cards.Count <= 1 ? 0 : Mathf.Min(1.05f, 3.6f / (cards.Count - 1));
            for (int i = 0; i < cards.Count; i++)
            {
                GameObject card = CardShape.Make(Table.transform, Art.CardFace(cards[i]), 0.72f);
                float x = (i - (cards.Count - 1) / 2f) * gap;
                card.transform.position = middle + right * x + Vector3.up * (0.03f + 0.012f * i);
                card.transform.rotation = Quaternion.Euler(0, BoardLayout.YawOf(inward), 0);
                _tableCards.Add(card);
            }
        }

        IEnumerator OnCollected()
        {
            foreach (GameObject card in _tableCards) Destroy(card);
            _tableCards.Clear();
            int returned = 0;
            foreach (Seat seat in _seats)
            {
                returned += seat.Hand.Count;
                seat.Hand.Clear();
                Hud.Refresh(seat);
                seat.Pawn.Body.Cheering = false;
                seat.Pawn.Body.Sad = seat.InJail;
                seat.Pawn.SetActiveTurn(false);
            }
            _showdown = false;
            SetPot(0);
            Hud.SetPot(0, false);
            Table.Discard.Set(Table.Discard.Count + returned);
            Table.SetLogoVisible(true);

            // Herkes karesine ya da hücresine döner.
            for (int cell = 0; cell < Board.Size; cell++)
            {
                List<Seat> group = Standing(cell);
                for (int i = 0; i < group.Count; i++)
                    StartCoroutine(group[i].Pawn.Jump(BoardLayout.PawnSpot(cell, i, group.Count), BoardLayout.LeavingYaw(cell), 5f, 0.95f));
            }
            List<Seat> inmates = _seats.FindAll(s => s.InJail && !s.Out);
            for (int i = 0; i < inmates.Count; i++) StartCoroutine(inmates[i].Pawn.Jump(BoardLayout.JailSpot(i, inmates.Count), 0, 5f, 0.95f));
            yield return new WaitForSeconds(1.1f);
        }

        // ---------------------------------------------------------------- Bitiş

        IEnumerator OnEnded(GameEnded e)
        {
            Result = e;
            Seat winner = _seats[e.Winner];
            if (_showdown)
            {
                foreach (GameObject card in _tableCards) Destroy(card);
                _tableCards.Clear();
            }
            Audio.Play("victory");
            winner.Pawn.SetActiveTurn(true);
            Cheer(winner, true);
            Rig.Follow(winner.Pawn, true, 7);
            Hud.SetTurn(e.Winner);
            Hud.Banner($"{winner.Name} kazandı!", "", 3);
            for (int i = 0; i < 3; i++)
            {
                Fx.Confetti(winner.Pawn.HeadPoint, 70, 7);
                yield return new WaitForSeconds(0.7f);
            }
        }

        // ---------------------------------------------------------------- Yardımcılar

        void Cheer(Seat seat, bool on) => seat.Pawn.Body.Cheering = on;

        void Log(Seat seat, string text) => Hud.Log($"{seat.Name}: {text}", seat.Color);

        void Balance(int player, int money)
        {
            _seats[player].Money = money;
            Hud.Refresh(_seats[player]);
        }

        void SetDeck(int count)
        {
            Table.Deck.Set(count);
            Hud.SetDeck(count);
        }

        void SetPot(int amount)
        {
            Table.ShowPot(amount);
            Hud.SetPot(amount, _showdown);
        }

        Vector3 Account(int account)
        {
            if (account == MoneyMoved.Bank) return BoardLayout.BankSpot + Vector3.up * 0.8f;
            if (account == MoneyMoved.PotAccount) return BoardLayout.PotSpot + Vector3.up * 0.5f;
            return _seats[account].Pawn.transform.position + Vector3.up * 1.3f;
        }

        /// <summary>Karede duran (hapiste ya da elenmiş olmayan) oyuncular.</summary>
        List<Seat> Standing(int cell) => _seats.FindAll(s => s.Cell == cell && !s.InJail && !s.Out);

        /// <summary>Bir karedekileri yan yana dizer. arriving: yolda olan, kendisi yerine yürüyecek oyuncu.</summary>
        void Arrange(int cell, Seat arriving)
        {
            List<Seat> group = Standing(cell);
            // Son yer en arkadadır: sıradaki oyuncu orada durur, önü kapanır ama kamerası kapanmaz.
            Seat last = arriving ?? group.Find(s => _turn >= 0 && s == _seats[_turn]);
            if (last != null)
            {
                group.Remove(last);
                group.Add(last);
            }
            for (int i = 0; i < group.Count; i++)
                if (group[i] != arriving) StartCoroutine(StepAside(group[i].Pawn, BoardLayout.PawnSpot(cell, i, group.Count)));
        }

        void ArrangeJail()
        {
            List<Seat> inmates = _seats.FindAll(s => s.InJail && !s.Out);
            for (int i = 0; i < inmates.Count; i++) StartCoroutine(StepAside(inmates[i].Pawn, BoardLayout.JailSpot(i, inmates.Count)));
        }

        static IEnumerator StepAside(PawnView pawn, Vector3 to)
        {
            Vector3 from = pawn.transform.position;
            if ((from - to).sqrMagnitude < 0.01f) yield break;
            yield return Tween.Run(0.3f, t => pawn.transform.position = Tween.Arc(from, to, 0.25f, t));
        }
    }
}
