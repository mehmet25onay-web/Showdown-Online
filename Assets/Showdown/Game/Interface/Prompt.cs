using System;
using System.Collections;
using System.Collections.Generic;
using Showdown.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Showdown.Game
{
    /// <summary>
    /// Motorun beklediği kararı oyuncuya sorar. Her soru, fareyle tıklanan ya da ok tuşlarıyla
    /// gezilip Boşluk ile onaylanan bir seçenek listesidir.
    /// </summary>
    public sealed class Prompt
    {
        readonly VisualElement _panel, _rollPanel;
        readonly List<KeyValuePair<VisualElement, Action>> _options = new List<KeyValuePair<VisualElement, Action>>();
        int _selected, _choice, _amount;
        bool _done;

        /// <summary>Oyun duraklatıldığında kısayollar çalışmaz.</summary>
        public bool Paused;
        /// <summary>Soruyu cevapsız kapatır (oyun bitirilirken).</summary>
        public bool Abort;
        public event Action Clicked;

        public Prompt(VisualElement parent)
        {
            _panel = Ui.Box("prompt");
            _rollPanel = Ui.Box("roll-panel");
            parent.Add(_panel);
            parent.Add(_rollPanel);
            Ui.Show(_panel, false);
            Ui.Show(_rollPanel, false);
        }

        public IEnumerator Ask(Decision decision, Seat me, IReadOnlyList<Seat> seats, Action<int, int> answer)
        {
            _options.Clear();
            _panel.Clear();
            _rollPanel.Clear();
            _selected = 0;
            _done = false;
            Abort = false;

            bool roll = decision is RollDecision;
            VisualElement host = roll ? _rollPanel : _panel;
            Build(decision, me, seats);
            Select(0);
            Ui.Show(host, true);
            Ui.Appear(host);
            while (!_done && !Abort)
            {
                if (!Paused) HandleKeys();
                yield return null;
            }
            Ui.Show(host, false);
            if (_done) answer(_choice, _amount);
        }

        void HandleKeys()
        {
            if (_options.Count == 0) return;
            if (Controls.Next) Select((_selected + 1) % _options.Count);
            else if (Controls.Previous) Select((_selected + _options.Count - 1) % _options.Count);
            else if (Controls.Confirm) _options[_selected].Value();
        }

        void Select(int index)
        {
            _selected = index;
            for (int i = 0; i < _options.Count; i++) _options[i].Key.EnableInClassList("selected", i == index);
        }

        void Answer(int choice, int amount = 0)
        {
            if (_done) return;
            _choice = choice;
            _amount = amount;
            _done = true;
            Clicked?.Invoke();
        }

        // ---------------------------------------------------------------- Parçalar

        void Title(string title, string text = null)
        {
            _panel.Add(Ui.Text(title, "title prompt-title"));
            if (!string.IsNullOrEmpty(text)) _panel.Add(Ui.Text(text, "prompt-text"));
        }

        void Option(VisualElement parent, Button button, Action action)
        {
            _options.Add(new KeyValuePair<VisualElement, Action>(button, action));
            parent.Add(button);
        }

        void Choice(VisualElement parent, string label, string classes, int choice)
        {
            Action act = () => Answer(choice);
            Option(parent, Ui.Button(label, classes, act), act);
        }

        void YesNo(string yes, string no)
        {
            VisualElement row = Ui.Box("buttons");
            _panel.Add(row);
            Choice(row, yes, "gold", Decision.Yes);
            Choice(row, no, "dark", Decision.No);
        }

        static VisualElement Fact(string label, string value) =>
            Ui.Box("fact", Ui.Text(label, "fact-label"), Ui.Text(value, "bold fact-value"));

        /// <summary>Eldeki kartlardan birini seçtirir; altında kart gidince kalan elin adı yazar.</summary>
        void PickCard(IReadOnlyList<Card> hand, Card? incoming, Func<int, int> toChoice)
        {
            VisualElement row = Ui.Box("card-row");
            _panel.Add(row);
            int total = hand.Count + (incoming.HasValue ? 1 : 0);
            string size = total > 12 ? "pick tiny-card" : total > 6 ? "pick small-card" : "pick";
            for (int i = 0; i < total; i++)
            {
                bool isNew = i == hand.Count;
                var rest = new List<Card>(hand);
                if (isNew) { /* Yeni kart atılırsa el aynı kalır. */ }
                else
                {
                    rest.RemoveAt(i);
                    if (incoming.HasValue) rest.Add(incoming.Value);
                }
                int choice = toChoice(isNew ? -1 : i);
                Action act = () => Answer(choice);
                Option(row, Ui.Tile("card-pick " + size + (isNew ? " fresh" : ""), act,
                    Ui.CardFace(isNew ? incoming.Value : hand[i], size),
                    Ui.Text(isNew ? "YENİ" : Texts.Hand(rest), "pick-label")), act);
            }
        }

        // ---------------------------------------------------------------- Kararlar

        void Build(Decision decision, Seat me, IReadOnlyList<Seat> seats)
        {
            switch (decision)
            {
                case RollDecision _:
                    Action roll = () => Answer(Decision.Yes);
                    Option(_rollPanel, Ui.Tile("gold roll", roll, Ui.Picture(Art.Icon("dice"), "roll-icon"),
                        Ui.Text("ZAR AT", "bold roll-text"), Ui.Text("Boşluk", "roll-hint")), roll);
                    break;

                case BuyDecision buy: BuildBuy(buy, me); break;

                case UpgradeDecision up:
                    Cell upCell = Board.Cells[up.CellId];
                    Title(upCell.Name, "Arsanı geliştirebilirsin.");
                    _panel.Add(Ui.Picture(Art.TileFace(up.CellId), "prompt-tile"));
                    _panel.Add(Ui.Box("facts", Fact("Ücret", up.Cost.ToString()), Fact("Kira", $"{up.CurrentRent} > {up.NextRent}"), Fact("Altının", me.Money.ToString())));
                    YesNo($"GELİŞTİR ({up.Cost})", "GEÇ");
                    break;

                case DiscardDecision discard:
                    Title("Elin dolu", "Atacağın kartı seç. Kartın altında, onu atınca elinin ne olacağı yazar.");
                    PickCard(me.Hand, discard.NewCard, i => i < 0 ? DiscardDecision.DiscardNewCard : i);
                    break;

                case TrimDecision trim:
                    Title("El limitin düştü", $"{trim.Excess} kart atman gerekiyor. Birini seç.");
                    PickCard(me.Hand, null, i => i);
                    break;

                case SwapDecision _:
                    Title("Mavi Döngü", "Desteyle değiştireceğin kartı seç ya da geç.");
                    PickCard(me.Hand, null, i => i);
                    VisualElement skip = Ui.Box("buttons");
                    _panel.Add(skip);
                    Choice(skip, "GEÇ", "dark", SwapDecision.Skip);
                    break;

                case SellDecision sell: BuildSell(sell); break;

                case JailDecision jail:
                    Title("Hapistesin", jail.CanPay ? "Kefaleti öde ya da zarda 6 ara. 6 gelmezse bir tur daha beklersin." : "Kefalete altının yetmiyor. Zarda 6 ara.");
                    VisualElement row = Ui.Box("buttons");
                    _panel.Add(row);
                    if (jail.CanPay) Choice(row, $"{GameEngine.JailFee} ALTIN ÖDE", "gold", JailDecision.Pay);
                    Choice(row, "ZAR AT", jail.CanPay ? "dark" : "gold", JailDecision.Roll);
                    break;

                case SpyTargetDecision spy:
                    Title("Casus", "Kimin eline bakmak istersin?");
                    VisualElement targets = Ui.Box("targets");
                    _panel.Add(targets);
                    foreach (int t in spy.Targets)
                    {
                        int target = t;
                        Action pick = () => Answer(target);
                        Option(targets, Ui.Tile("target", pick, Ui.Picture(Art.Portrait(seats[t].Character), "portrait"),
                            Ui.Text(seats[t].Name, "bold"), Ui.Text($"{seats[t].Hand.Count} kart", "row-small")), pick);
                    }
                    break;

                case SpyRevealDecision reveal:
                    Title($"{seats[reveal.Target].Name} şunları tutuyor", Texts.Hand(reveal.Cards));
                    VisualElement cards = Ui.Box("card-row");
                    foreach (Card c in reveal.Cards) cards.Add(Ui.CardFace(c, reveal.Cards.Count > 6 ? "pick small-card" : "pick"));
                    _panel.Add(cards);
                    VisualElement close = Ui.Box("buttons");
                    _panel.Add(close);
                    Choice(close, "TAMAM", "gold", Decision.Yes);
                    break;

                case BetDecision bet: BuildBet(bet, me); break;

                default: throw new InvalidOperationException("Bilinmeyen karar: " + decision.GetType().Name);
            }
        }

        void BuildBuy(BuyDecision buy, Seat me)
        {
            Cell cell = Board.Cells[buy.CellId];
            int owned = me.CountOf(cell.Suit), total = Board.PropertiesOf(cell.Suit).Count;
            Title(cell.Name, "Bu arsa sahipsiz. Almak ister misin?");
            _panel.Add(Ui.Picture(Art.TileFace(cell.Id), "prompt-tile"));
            _panel.Add(Ui.Box("facts",
                Fact("Fiyat", cell.Price.ToString()), Fact("Kira", $"{cell.Rent} (set {cell.FullSetRent})"), Fact("Altının", me.Money.ToString()),
                Fact($"{Texts.SuitName(cell.Suit)} seti", $"{owned} / {total}"), Fact("El limiti", $"+{Board.HandBonus(cell.Suit)}")));
            YesNo($"SATIN AL ({cell.Price})", "GEÇ");
        }

        void BuildSell(SellDecision sell)
        {
            Title("Ödemeye altının yetmiyor", $"Borcun {sell.AmountDue}, altının {sell.Money}. Satacağın arsayı seç.");
            VisualElement list = Ui.Box("targets");
            _panel.Add(list);
            foreach (int id in sell.Sellable)
            {
                Cell cell = Board.Cells[id];
                Action pick = () => Answer(cell.Id);
                Option(list, Ui.Tile("target wide", pick, Ui.Picture(Art.SuitIcon(cell.Suit), "icon"),
                    Ui.Text(cell.Name, "bold"), Ui.Coins(cell.Price)), pick);
            }
        }

        void BuildBet(BetDecision bet, Seat me)
        {
            int raiseTo = bet.MinRaise;
            Title("Showdown", Texts.Hand(me.Hand));
            _panel.Add(Ui.Box("facts", Fact("Pot", bet.Pot.ToString()), Fact("Bahis", bet.CurrentBet.ToString()), Fact("Altının", bet.Money.ToString())));

            VisualElement row = Ui.Box("buttons");
            int toCall = Math.Min(bet.ToCall, bet.Money);
            Choice(row, toCall == 0 ? "STAND" : $"CALL ({toCall})", "gold", BetDecision.Match);
            if (bet.CanRaise)
            {
                Button raise = null;
                Action act = () => Answer(BetDecision.Raise, raiseTo);
                raise = Ui.Button("", "red", act);
                void Set(int amount)
                {
                    raiseTo = Mathf.Clamp(amount, bet.MinRaise, bet.MaxRaise);
                    raise.text = raiseTo == bet.MaxRaise ? $"ALL-IN ({raiseTo})" : $"RAISE ({raiseTo})";
                }
                Set(raiseTo);
                _panel.Add(Ui.Box("stepper",
                    Ui.Button("-", "dark step", () => Set(raiseTo - 1)), Ui.Text("Bahsi şuna çıkar", "prompt-text"),
                    Ui.Button("+", "dark step", () => Set(raiseTo + 1)), Ui.Button("HEPSİ", "dark step wide", () => Set(bet.MaxRaise))));
                Option(row, raise, act);
            }
            Choice(row, "FOLD", "dark", BetDecision.Fold);
            _panel.Add(row);
        }
    }
}
