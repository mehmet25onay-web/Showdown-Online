using System;
using System.Collections;
using System.Collections.Generic;
using Showdown.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Showdown.Game
{
    /// <summary>Tam ekran pencereler: giriş, kurulum, kurallar, ayarlar, duraklatma, sonuçlar.</summary>
    public sealed class Screens
    {
        enum SlotKind { Human, Bot, Closed }

        sealed class Slot
        {
            public SlotKind Kind;
            public string Name, Character;
            /// <summary>Oyuncu adı değiştirmediyse karakter değişince ad da değişir.</summary>
            public bool Named;
        }

        static readonly int[] RoundChoices = { 0, 10, 20, 30 };
        static List<Slot> _slots;
        static int _rounds = 20;

        public event Action<GameConfig> StartRequested;
        public event Action Resumed, EndRequested, MenuRequested, SettingsChanged, Clicked;

        readonly VisualElement _root, _title, _setup, _rules, _settings, _pause, _pass, _result, _end;
        Action _back;

        public Screens(VisualElement parent)
        {
            _root = Ui.Box("layer");
            parent.Add(_root);
            _title = Layer("screen title-screen");
            _setup = Layer("screen dim");
            _pause = Layer("screen dim");
            _result = Layer("screen result-screen");
            _end = Layer("screen end-screen");
            _pass = Layer("screen solid");
            _rules = Layer("screen dim");
            _settings = Layer("screen dim");
            BuildTitle();
            BuildPause();
            BuildRules();
            BuildSettings();
        }

        VisualElement Layer(string classes)
        {
            VisualElement layer = Ui.Box(classes);
            // Arkadaki sahneye ve butonlara tıklamayı keser.
            layer.pickingMode = PickingMode.Position;
            _root.Add(layer);
            Ui.Show(layer, false);
            return layer;
        }

        Button Btn(string text, string classes, Action act) => Ui.Button(text, classes, () => { Clicked?.Invoke(); act(); });

        static bool IsOpen(VisualElement e) => e.style.display == DisplayStyle.Flex;
        public bool PauseOpen => IsOpen(_pause) || IsOpen(_rules) || IsOpen(_settings);

        // ---------------------------------------------------------------- Giriş

        void BuildTitle()
        {
            _title.Add(Ui.Box("title-card",
                Ui.Text("SHOWDOWN", "title logo-text"),
                Ui.Text("Dev poker masasında arsa, kart ve blöf", "bold logo-sub"),
                Btn("OYNA", "gold menu-btn", ShowSetup),
                Btn("KURALLAR", "dark menu-btn", () => OpenRules(null)),
                Btn("AYARLAR", "dark menu-btn", () => OpenSettings(null)),
                Btn("ÇIKIŞ", "dark menu-btn", Application.Quit)));
        }

        public void ShowTitle()
        {
            Ui.Show(_title, true);
        }

        void ShowSetup()
        {
            if (_slots == null)
            {
                _slots = new List<Slot>();
                for (int i = 0; i < GameConfig.MaxPlayers; i++)
                    _slots.Add(new Slot { Character = Texts.Characters[i], Kind = i == 0 ? SlotKind.Human : i < 4 ? SlotKind.Bot : SlotKind.Closed });
            }
            Ui.Show(_title, false);
            Ui.Show(_setup, true);
            BuildSetup();
        }

        void BuildSetup()
        {
            Controls.Typing = false;
            _setup.Clear();
            VisualElement slots = Ui.Box("slots");
            for (int i = 0; i < _slots.Count; i++) slots.Add(BuildSlot(i));

            VisualElement rounds = Ui.Box("rounds", Ui.Text("Oyun ne zaman bitsin?", "setup-label"));
            foreach (int r in RoundChoices)
            {
                int value = r;
                rounds.Add(Btn(r == 0 ? "SON KALAN" : $"{r} TUR", (r == _rounds ? "gold" : "dark") + " round-btn", () => { _rounds = value; BuildSetup(); }));
            }
            int active = _slots.FindAll(s => s.Kind != SlotKind.Closed).Count;
            Button start = Btn("BAŞLA", "gold start-btn", StartGame);
            start.SetEnabled(active >= GameConfig.MinPlayers);
            _setup.Add(Ui.Box("window setup-window",
                Ui.Text("Masaya kimler oturuyor?", "title window-title"), slots, rounds,
                Ui.Text(_rounds == 0 ? "Oyun tek kişi kalana kadar sürer." : $"{_rounds} tur sonunda altın + arsa toplamı en yüksek olan kazanır.", "setup-hint"),
                Ui.Box("buttons", Btn("GERİ", "dark", () => { Ui.Show(_setup, false); ShowTitle(); }), start)));
        }

        VisualElement BuildSlot(int index)
        {
            Slot slot = _slots[index];
            if (!slot.Named) slot.Name = slot.Kind == SlotKind.Human && index == 0 ? "Oyuncu" : Texts.CharacterName(slot.Character);
            bool closed = slot.Kind == SlotKind.Closed;

            var name = new TextField { value = slot.Name, maxLength = 14 };
            name.AddToClassList("name-field");
            Ui.SetFont(name, "Grandstander-SemiBold");
            name.RegisterValueChangedCallback(e =>
            {
                slot.Name = e.newValue;
                slot.Named = true;
            });
            name.RegisterCallback<FocusInEvent>(_ => Controls.Typing = true);
            name.RegisterCallback<FocusOutEvent>(_ => Controls.Typing = false);
            name.SetEnabled(!closed);

            string kind = slot.Kind == SlotKind.Human ? "İNSAN" : slot.Kind == SlotKind.Bot ? "BOT" : "BOŞ";
            VisualElement portrait = Ui.Picture(Art.Portrait(slot.Character), "portrait large");
            portrait.style.borderTopColor = portrait.style.borderBottomColor = portrait.style.borderLeftColor = portrait.style.borderRightColor = Seat.Colors[index];
            return Ui.Box("slot" + (closed ? " closed" : ""),
                Ui.Tile("bare", () => { Clicked?.Invoke(); NextCharacter(index); }, portrait, Ui.Text("değiştir", "slot-hint")),
                name,
                Btn(kind, (slot.Kind == SlotKind.Human ? "gold" : "dark") + " kind-btn", () =>
                {
                    slot.Kind = (SlotKind)(((int)slot.Kind + 1) % 3);
                    BuildSetup();
                }));
        }

        void NextCharacter(int index)
        {
            Slot slot = _slots[index];
            int next = (Array.IndexOf(Texts.Characters, slot.Character) + 1) % Texts.Characters.Length;
            Slot other = _slots.Find(s => s.Character == Texts.Characters[next]);
            if (other != null) other.Character = slot.Character;
            slot.Character = Texts.Characters[next];
            BuildSetup();
        }

        void StartGame()
        {
            var config = new GameConfig { Seed = Environment.TickCount, RoundLimit = _rounds };
            foreach (Slot s in _slots)
            {
                if (s.Kind == SlotKind.Closed) continue;
                string name = string.IsNullOrWhiteSpace(s.Name) ? Texts.CharacterName(s.Character) : s.Name.Trim();
                config.Players.Add(new PlayerSetup(name, s.Kind == SlotKind.Bot, s.Character));
            }
            Controls.Typing = false;
            StartRequested?.Invoke(config);
        }

        // ---------------------------------------------------------------- Kurallar, ayarlar, duraklatma

        void OpenRules(Action back)
        {
            _back = back;
            Ui.Show(_rules, true);
        }

        void BuildRules()
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("rules-scroll");
            foreach ((string title, string body) in Texts.Rules)
            {
                scroll.Add(Ui.Text(title, "bold rule-title"));
                scroll.Add(Ui.Text(body, "rule-body"));
            }
            scroll.Add(Ui.Text("Tuşlar", "bold rule-title"));
            scroll.Add(Ui.Text("Boşluk: zar at / onayla. Oklar: seçenekler arasında gez. Sağ tuş basılı: kamerayı çevir. Tekerlek ya da Q / E: yaklaş, uzaklaş. Sol Shift basılı: hızlandır. L: olay listesi. Esc: menü. Bir kareye tıklayınca bilgisi açılır.", "rule-body"));
            _rules.Add(Ui.Box("window rules-window", Ui.Text("Kurallar", "title window-title"), scroll,
                Ui.Box("buttons", Btn("TAMAM", "gold", CloseSub))));
        }

        void OpenSettings(Action back)
        {
            _back = back;
            Ui.Show(_settings, true);
        }

        void CloseSub()
        {
            Ui.Show(_rules, false);
            Ui.Show(_settings, false);
            PlayerPrefs.Save();
            Action back = _back;
            _back = null;
            back?.Invoke();
        }

        void BuildSettings()
        {
            _settings.Clear();
            VisualElement speeds = Ui.Box("setting", Ui.Text("Bot hızı", "setup-label"));
            string[] names = { "NORMAL", "HIZLI", "ÇOK HIZLI" };
            for (int i = 0; i < names.Length; i++)
            {
                int value = i;
                speeds.Add(Btn(names[i], (Settings.BotSpeed == i ? "gold" : "dark") + " round-btn", () => { Settings.BotSpeed = value; BuildSettings(); }));
            }
            bool full = Screen.fullScreen;
            _settings.Add(Ui.Box("window settings-window", Ui.Text("Ayarlar", "title window-title"),
                Range("Müzik", 0, 1, Settings.Music, v => Settings.Music = v),
                Range("Efektler", 0, 1, Settings.Effects, v => Settings.Effects = v),
                Range("Kamera hassasiyeti", 0.3f, 2.5f, Settings.Camera, v => Settings.Camera = v),
                speeds,
                Ui.Box("setting", Ui.Text("Ekran", "setup-label"), Btn(full ? "TAM EKRAN" : "PENCERE", "dark round-btn", () =>
                {
                    Screen.fullScreen = !full;
                    // Değişiklik bir sonraki karede geçerli olur.
                    _settings.schedule.Execute(BuildSettings).StartingIn(120);
                })),
                Ui.Box("buttons", Btn("TAMAM", "gold", CloseSub))));
        }

        VisualElement Range(string label, float min, float max, float value, Action<float> set)
        {
            var slider = new Slider(min, max) { value = value };
            slider.AddToClassList("slider");
            slider.RegisterValueChangedCallback(e =>
            {
                set(e.newValue);
                SettingsChanged?.Invoke();
            });
            VisualElement row = Ui.Box("setting", Ui.Text(label, "setup-label"));
            row.Add(slider);
            return row;
        }

        void BuildPause()
        {
            _pause.Add(Ui.Box("window pause-window", Ui.Text("Duraklatıldı", "title window-title"),
                Btn("DEVAM ET", "gold menu-btn", () => Resumed?.Invoke()),
                Btn("KURALLAR", "dark menu-btn", () => { Ui.Show(_pause, false); OpenRules(() => Ui.Show(_pause, true)); }),
                Btn("AYARLAR", "dark menu-btn", () => { Ui.Show(_pause, false); BuildSettings(); OpenSettings(() => Ui.Show(_pause, true)); }),
                Btn("OYUNU ŞİMDİ BİTİR", "dark menu-btn", () => EndRequested?.Invoke()),
                Btn("ANA MENÜ", "dark menu-btn", () => MenuRequested?.Invoke())));
        }

        public void ShowPause(bool visible)
        {
            _back = null;
            Ui.Show(_rules, false);
            Ui.Show(_settings, false);
            Ui.Show(_pause, visible);
        }

        // ---------------------------------------------------------------- Oyun içi ekranlar

        /// <summary>Aynı bilgisayarda birden çok insan varken ellerin görünmemesi için araya girer.</summary>
        public IEnumerator PassDevice(Seat to)
        {
            bool ready = false;
            _pass.Clear();
            _pass.Add(Ui.Box("window pass-window", Ui.Picture(Art.Portrait(to.Character), "portrait huge"),
                Ui.Text($"Sıra {to.Name} oyuncusunda", "title window-title"),
                Ui.Text("Bilgisayarı ona verin. Hazır olunca devam edin.", "prompt-text"),
                Ui.Box("buttons", Btn("HAZIRIM", "gold", () => ready = true))));
            Ui.Show(_pass, true);
            yield return null;
            while (!ready && !Controls.Confirm) yield return null;
            Ui.Show(_pass, false);
            yield return null; // Aynı tuş basışı arkadaki soruyu da onaylamasın.
        }

        /// <summary>Showdown sonucunu gösterir; wait true ise oyuncu devam deyince, değilse süre dolunca kapanır.</summary>
        public IEnumerator ShowdownResult(ShowdownResolved result, IReadOnlyList<Seat> seats, bool wait)
        {
            bool next = false;
            _result.Clear();
            VisualElement list = Ui.Box("result-list");
            foreach (ShowdownEntry e in result.Entries)
            {
                Seat seat = seats[e.Player];
                VisualElement cards = Ui.Box("result-cards");
                foreach (Card c in e.Cards) cards.Add(Ui.CardFace(c, e.Cards.Count > 7 ? "mini squeeze" : "mini"));
                list.Add(Ui.Box("result-row" + (e.Prize > 0 ? " winner" : "") + (e.Folded ? " folded" : ""),
                    Ui.Picture(Art.Portrait(seat.Character), "portrait"),
                    Ui.Box("result-who", Ui.Text(seat.Name, "bold row-name"), Ui.Text(e.Folded ? "Fold" : e.Value.IsEmpty ? "Eli boş" : Texts.Hand(e.Value.Category), "row-small")),
                    cards, e.Prize > 0 ? Ui.Coins(e.Prize, "prize") : null));
            }
            _result.Add(Ui.Box("window result-window", Ui.Text($"Pot: {result.Pot} altın", "title window-title"), list,
                Ui.Box("buttons", Btn("DEVAM", "gold", () => next = true))));
            Ui.Show(_result, true);
            yield return null;
            float left = wait ? 60 : 5;
            while (!next && left > 0)
            {
                if (Time.timeScale > 0)
                {
                    left -= Time.unscaledDeltaTime;
                    if (Controls.Confirm) next = true;
                }
                yield return null;
            }
            Ui.Show(_result, false);
            yield return null;
        }

        public void ShowEnd(GameEnded end, IReadOnlyList<Seat> seats, GameState state, Action again)
        {
            string reason = end.Reason == EndReason.LastStanding ? "Masada tek o kaldı." : end.Reason == EndReason.RoundLimit ? "Tur sınırı doldu, en zengin o." : "Oyun bitirildi, en zengin o.";
            _end.Clear();
            VisualElement list = Ui.Box("result-list");
            int place = 1;
            foreach (int i in end.Ranking)
            {
                Seat seat = seats[i];
                PlayerState p = state.Players[i];
                list.Add(Ui.Box("result-row" + (i == end.Winner ? " winner" : "") + (p.Eliminated ? " folded" : ""),
                    Ui.Text(place++.ToString(), "bold place"), Ui.Picture(Art.Portrait(seat.Character), "portrait"),
                    Ui.Box("result-who", Ui.Text(seat.Name, "bold row-name"), Ui.Text(p.Eliminated ? "Elendi" : $"{p.Money} altın, {p.Properties.Count} arsa, {p.Laps} tur", "row-small")),
                    Ui.Coins(p.Wealth, "prize")));
            }
            _end.Add(Ui.Box("window end-window",
                Ui.Text($"{seats[end.Winner].Name} kazandı!", "title window-title"), Ui.Text(reason, "prompt-text"), list,
                Ui.Box("buttons", Btn("ANA MENÜ", "dark", () => MenuRequested?.Invoke()), Btn("TEKRAR OYNA", "gold", again))));
            Ui.Show(_end, true);
        }
    }
}
