using System;
using System.Collections.Generic;
using Showdown.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Showdown.Game
{
    /// <summary>Oyun sırasında ekranda duran her şey: oyuncular, el, günlük, bildirimler ve isim etiketleri.</summary>
    public sealed class Hud
    {
        sealed class Row
        {
            public VisualElement Root, Jail, Estate;
            public Label Money, Cards, Laps;
        }

        sealed class Popup
        {
            public Label Label;
            public Vector3 At;
            public float Age;
        }

        const int LogLimit = 60;

        public readonly VisualElement Root;
        public event Action MenuClicked;

        readonly VisualElement _players, _hand, _handPanel, _log, _logPanel, _tags, _banner, _card, _info;
        readonly Label _round, _deck, _pot, _handName, _handLimit, _bannerText, _bannerSub, _cardTitle, _fast;
        readonly VisualElement _potBox, _cardFace;
        readonly ScrollView _logScroll;
        readonly Dictionary<int, Row> _rows = new Dictionary<int, Row>();
        readonly Dictionary<int, Label> _names = new Dictionary<int, Label>();
        readonly List<Popup> _popups = new List<Popup>();
        IReadOnlyList<Seat> _seats = Array.Empty<Seat>();
        float _bannerLeft, _cardLeft;
        Seat _viewer;

        public Hud(VisualElement parent)
        {
            Root = Ui.Box("layer hud");
            parent.Add(Root);
            _tags = Ui.Box("layer");
            Root.Add(_tags);

            _round = Ui.Text("", "bold round-text");
            _deck = Ui.Text("", "bold chip-text");
            _pot = Ui.Text("0", "bold pot-text");
            _potBox = Ui.Box("pot", Ui.Text("POT", "bold chip-text"), Ui.Picture(Art.Icon("coin"), "coin-icon"), _pot);
            Button menu = Ui.Tile("icon-btn", () => MenuClicked?.Invoke(), Ui.Picture(Art.Icon("menu"), "icon"));
            Root.Add(Ui.Box("topbar", menu, _round, Ui.Box("deck", Ui.Picture(Art.Icon("cards"), "icon small"), _deck), _potBox));

            _players = Ui.Box("players");
            Root.Add(_players);

            _handName = Ui.Text("", "bold hand-name");
            _handLimit = Ui.Text("", "hand-limit");
            _hand = Ui.Box("hand-cards");
            _handPanel = Ui.Box("hand", Ui.Box("hand-head", _handName, _handLimit), _hand);
            Root.Add(_handPanel);

            _logScroll = new ScrollView(ScrollViewMode.Vertical);
            _logScroll.AddToClassList("log-scroll");
            _log = _logScroll;
            _logPanel = Ui.Box("log", Ui.Text("Olanlar  (L)", "log-title"), _logScroll);
            Root.Add(_logPanel);
            Ui.Show(_logPanel, false); // İlk olaya kadar gizli.

            _bannerText = Ui.Text("", "title banner-text");
            _bannerSub = Ui.Text("", "bold banner-sub");
            _banner = Ui.Box("banner", _bannerText, _bannerSub);
            Root.Add(_banner);

            _cardTitle = Ui.Text("", "bold reveal-title");
            _cardFace = Ui.Box("picture card big");
            _card = Ui.Box("reveal", _cardTitle, _cardFace);
            Root.Add(_card);

            _info = Ui.Box("info");
            Root.Add(_info);
            Ui.Show(_info, false);
            _fast = Ui.Text("HIZLI", "bold fast");
            Root.Add(_fast);
            Ui.Show(_fast, false);
            Ui.Show(_potBox, false);
        }

        // ---------------------------------------------------------------- Kurulum

        public void Begin(IReadOnlyList<Seat> seats)
        {
            _seats = seats;
            _players.Clear();
            _rows.Clear();
            _names.Clear();
            foreach (Seat seat in seats)
            {
                var row = new Row
                {
                    Money = Ui.Text("", "bold row-money"),
                    Cards = Ui.Text("", "row-small"),
                    Laps = Ui.Text("", "row-small"),
                    Jail = Ui.Picture(Art.Icon("jail"), "row-jail"),
                    Estate = Ui.Box("row-estate")
                };
                VisualElement portrait = Ui.Picture(Art.Portrait(seat.Character), "portrait");
                portrait.style.borderTopColor = portrait.style.borderBottomColor = portrait.style.borderLeftColor = portrait.style.borderRightColor = seat.Color;
                portrait.Add(row.Jail);
                row.Root = Ui.Box("row", portrait,
                    Ui.Box("row-body",
                        Ui.Box("row-line", Ui.Text(seat.Name, "bold row-name"), Ui.Box("coins", Ui.Picture(Art.Icon("coin"), "coin-icon"), row.Money)),
                        Ui.Box("row-line",
                            Ui.Box("row-stat", Ui.Picture(Art.Icon("cards"), "icon tiny"), row.Cards),
                            Ui.Box("row-stat", Ui.Picture(Art.Icon("start"), "icon tiny"), row.Laps),
                            row.Estate)));
                _rows[seat.Index] = row;
                _players.Add(row.Root);

                Label name = Ui.Text(seat.Name, "bold tag");
                name.style.borderBottomColor = seat.Color;
                _tags.Add(name);
                _names[seat.Index] = name;
                Refresh(seat);
            }
        }

        public void SetRound(int round, int limit) => _round.text = limit > 0 ? $"TUR {round} / {limit}" : $"TUR {round}";
        public void SetDeck(int count) => _deck.text = count.ToString();

        public void SetPot(int amount, bool visible)
        {
            _pot.text = amount.ToString();
            Ui.Show(_potBox, visible);
        }

        // ---------------------------------------------------------------- Oyuncular ve el

        public void Refresh(Seat seat)
        {
            Row row = _rows[seat.Index];
            row.Money.text = seat.Money.ToString();
            row.Cards.text = $"{seat.Hand.Count}/{seat.HandLimit}";
            row.Laps.text = seat.Laps.ToString();
            Ui.Show(row.Jail, seat.InJail);
            row.Root.EnableInClassList("out", seat.Out);
            row.Estate.Clear();
            foreach (Suit suit in new[] { Suit.Heart, Suit.Club, Suit.Spade, Suit.Diamond })
            {
                int n = seat.CountOf(suit);
                if (n == 0) continue;
                bool full = n == Board.PropertiesOf(suit).Count;
                row.Estate.Add(Ui.Box("estate" + (full ? " full" : ""), Ui.Picture(Art.SuitIcon(suit), "estate-icon"), Ui.Text(n.ToString(), "row-small")));
            }
            if (seat == _viewer) RefreshHand();
        }

        public void SetTurn(int player)
        {
            foreach (KeyValuePair<int, Row> pair in _rows) pair.Value.Root.EnableInClassList("turn", pair.Key == player);
        }

        /// <summary>Alt taraftaki eli bu oyuncuya göre gösterir; null ise el gizlenir.</summary>
        public void SetViewer(Seat seat)
        {
            _viewer = seat;
            Ui.Show(_handPanel, seat != null);
            if (seat != null) RefreshHand();
        }

        public Seat Viewer => _viewer;

        void RefreshHand()
        {
            _hand.Clear();
            int n = _viewer.Hand.Count;
            // Kalabalık elde kartlar üst üste biner.
            float overlap = n <= 5 ? -14 : -Mathf.Min(74, 14 + (n - 5) * 11);
            for (int i = 0; i < n; i++)
            {
                VisualElement card = Ui.CardFace(_viewer.Hand[i], "in-hand");
                float fromMiddle = i - (n - 1) / 2f;
                card.style.marginLeft = i == 0 ? 0 : overlap;
                card.style.rotate = new Rotate(Angle.Degrees(fromMiddle * Mathf.Min(5, 24f / Mathf.Max(1, n))));
                card.style.translate = new Translate(0, Mathf.Min(26, fromMiddle * fromMiddle * 2.4f));
                _hand.Add(card);
            }
            _handName.text = Texts.Hand(_viewer.Hand);
            _handLimit.text = $"{n} / {_viewer.HandLimit} kart";
        }

        // ---------------------------------------------------------------- Bildirimler

        public void Log(string text, Color? color = null)
        {
            Label line = Ui.Text(text, "log-line");
            if (color.HasValue) line.style.borderLeftColor = color.Value;
            _logScroll.Add(line);
            Ui.Show(_logPanel, true);
            while (_logScroll.contentContainer.childCount > LogLimit) _logScroll.contentContainer.RemoveAt(0);
            // Yeni satır yerleştikten sonra en alta kaydır.
            _log.schedule.Execute(() => _logScroll.scrollOffset = new Vector2(0, float.MaxValue)).StartingIn(30);
        }

        public void ToggleLog() => _logPanel.ToggleInClassList("closed");

        public void Banner(string text, string sub = "", float seconds = 1.8f)
        {
            _bannerText.text = text;
            _bannerSub.text = sub;
            Ui.Show(_bannerSub, sub.Length > 0);
            _banner.AddToClassList("in");
            _bannerLeft = seconds;
        }

        /// <summary>Çekilen kartı ekranın ortasında büyük gösterir.</summary>
        public void RevealCard(string title, Card card, float seconds)
        {
            _cardTitle.text = title;
            _cardFace.style.backgroundImage = new StyleBackground(Art.CardFace(card));
            _card.AddToClassList("in");
            _cardLeft = seconds;
        }

        /// <summary>Dünyadaki bir noktadan yükselen kısa yazı (+5, -3, Fold...).</summary>
        public void Float(Vector3 at, string text, string classes)
        {
            Label label = Ui.Text(text, "bold popup " + classes);
            _tags.Add(label);
            _popups.Add(new Popup { Label = label, At = at });
        }

        public void SetFast(bool fast) => Ui.Show(_fast, fast);

        /// <summary>Tıklanan karenin bilgi kartı; null kapatır.</summary>
        public void ShowCell(Cell cell, Seat owner, int level, int rent)
        {
            _info.Clear();
            Ui.Show(_info, cell != null);
            if (cell == null) return;
            _info.Add(Ui.Picture(Art.TileFace(cell.Id), "info-tile" + (BoardLayout.IsCorner(cell.Id) ? " square" : "")));
            _info.Add(Ui.Text(cell.Name, "title info-name"));
            if (cell.Type == CellType.Property)
            {
                _info.Add(Ui.Text(owner != null ? $"Sahibi: {owner.Name}" : "Sahibi yok", "info-text"));
                if (owner != null) _info.Add(Ui.Text($"Seviye {level} / {Board.MaxLevel}, şu anki kira {rent}", "info-text"));
                _info.Add(Ui.Text($"Kira: seviye başına {cell.Rent}, renk tamamlanınca {cell.FullSetRent}", "info-text"));
                _info.Add(Ui.Text($"Geliştirme: {cell.UpgradeCost} altın", "info-text"));
            }
            _info.Add(Ui.Text(Texts.Describe(cell), "info-text"));
        }

        // ---------------------------------------------------------------- Her kare

        /// <summary>Kamera yerleştikten sonra çağrılır: etiketleri piyonların üstüne taşır.</summary>
        public void Tick(Camera camera)
        {
            float dt = Time.unscaledDeltaTime;
            if (_bannerLeft > 0 && (_bannerLeft -= dt) <= 0) _banner.RemoveFromClassList("in");
            if (_cardLeft > 0 && (_cardLeft -= dt) <= 0) _card.RemoveFromClassList("in");
            if (Root.panel == null) return;

            foreach (Seat seat in _seats)
            {
                bool visible = seat.Pawn != null && seat.Pawn.gameObject.activeInHierarchy;
                Pin(_names[seat.Index], visible, seat.Pawn != null ? seat.Pawn.HeadPoint : Vector3.zero, camera, 0);
            }
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                Popup p = _popups[i];
                p.Age += Time.deltaTime;
                if (p.Age > 1.5f)
                {
                    p.Label.RemoveFromHierarchy();
                    _popups.RemoveAt(i);
                    continue;
                }
                p.Label.style.opacity = Mathf.Clamp01((1.5f - p.Age) * 2.5f);
                Pin(p.Label, true, p.At, camera, Tween.Out(p.Age / 1.5f) * 90);
            }
        }

        void Pin(VisualElement element, bool visible, Vector3 world, Camera camera, float rise)
        {
            if (visible) visible = camera.WorldToViewportPoint(world).z > 0.5f;
            Ui.Show(element, visible);
            if (!visible) return;
            Vector2 at = RuntimePanelUtils.CameraTransformWorldToPanel(Root.panel, world, camera);
            element.style.left = at.x;
            element.style.top = at.y - rise;
        }

        /// <summary>Fare bir arayüz parçasının üstünde mi?</summary>
        public bool IsOverUi(Vector2 screen)
        {
            if (Root.panel == null) return false;
            var flipped = new Vector2(screen.x, Screen.height - screen.y);
            return Root.panel.Pick(RuntimePanelUtils.ScreenToPanel(Root.panel, flipped)) != null;
        }
    }
}
