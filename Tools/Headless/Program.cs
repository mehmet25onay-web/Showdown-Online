// Oyunun gerçek kodunu taklit motorda oynatır: giriş ekranından geçer, rastgele tıklayan bir "insan"
// ve botlarla oyunları bitirir, her karar anında ekrandaki durumu kural motoruyla karşılaştırır.
//
//   dotnet run -- oyna [oyun sayısı] [tohum]    tam oyunlar
//   dotnet run -- kare <klasör> <tohum> an:kare ...   seçilen anlarda sahne (json) ve arayüz (html) dökümü
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Showdown.Core;
using Showdown.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;

static class Program
{
    static System.Random R = new System.Random(77);
    static GameRoot _root;

    static string FindRoot()
    {
        string d = Directory.GetCurrentDirectory();
        while (!Directory.Exists(Path.Combine(d, "Assets/Showdown"))) d = Path.GetDirectoryName(d);
        return d;
    }

    static void BuildScene()
    {
        var cam = new GameObject("Main Camera").AddComponent<Camera>();
        Camera.main = cam;
        _root = new GameObject("Oyun").AddComponent<GameRoot>();
    }

    static IEnumerable<Button> Buttons() => UIDocument.Current.All().OfType<Button>().Where(b => b.Shown && b.enabledSelf);
    static Button Find(string text) => Buttons().FirstOrDefault(b => b.text == text);
    static bool Visible(string cls) => UIDocument.Current.All().Any(e => e.Class.Contains(cls) && e.Shown);

    static void Tap(Btn key, float dt) { key.Down = true; World.Step(dt); key.Down = false; }

    static int Main(string[] args)
    {
        string root = FindRoot();
        Resources.Root = Path.Combine(root, "Assets/Showdown/Resources");
        World.BuildScene = BuildScene;
        BuildScene();
        World.Step(1 / 30f);
        if (args.Length > 0 && args[0] == "kare") return Shots(args);
        if (args.Length > 2) R = new System.Random(int.Parse(args[2]));
        return Play(args.Length > 1 ? int.Parse(args[1]) : 12);
    }

    // ---------------------------------------------------------------- Tam oyunlar

    static int Play(int games)
    {
        var ends = new Dictionary<EndReason, int>();
        var asked = new Dictionary<string, int>();
        for (int g = 0; g < games; g++)
        {
            int humans = g % 4 == 3 ? 3 : g % 4 == 2 ? 2 : 1, players = 2 + g % 5;
            if (g % 6 == 5) humans = 0;
            StartFromMenu(Math.Min(humans, players), players, g % 3 == 0 ? 0 : 10);
            string result = RunGame(asked, g);
            ends.TryGetValue(_root.Director.Result.Reason, out int n);
            ends[_root.Director.Result.Reason] = n + 1;
            Console.WriteLine($"oyun {g + 1}: {players} oyuncu ({humans} insan) {result}");
            (g % 2 == 0 ? Find("ANA MENÜ") : Find("TEKRAR OYNA")).Click();
            World.Step(1 / 30f); World.Step(1 / 30f);
            if (g % 2 == 1)
            {
                // Tekrar oyna: birkaç saniye sonra duraklatıp ana menüye dön.
                for (int i = 0; i < 200; i++) World.Step(1 / 30f);
                Tap(Keyboard.current.escapeKey, 1 / 30f);
                if (Time.timeScale != 0) { World.Step(1 / 30f); if (Time.timeScale != 0) throw new Exception("Duraklatma zamanı durdurmadı"); }
                Find("ANA MENÜ").Click();
                World.Step(1 / 30f); World.Step(1 / 30f);
            }
        }
        Console.WriteLine("bitişler: " + string.Join(", ", ends.Select(p => p.Key + " " + p.Value)));
        Console.WriteLine("insana sorulanlar: " + string.Join(", ", asked.Select(p => p.Key + " " + p.Value)));
        Console.WriteLine($"çalınan ses: {AudioSource.Played.Count}, hata: {Debug.Errors}");
        return Debug.Errors == 0 ? 0 : 1;
    }

    static void StartFromMenu(int humans, int players, int rounds)
    {
        Find("OYNA").Click();
        List<Button> kinds() => Buttons().Where(b => b.Class.Contains("kind-btn")).ToList();
        for (int i = 0; i < 6; i++)
        {
            string want = i < humans ? "İNSAN" : i < players ? "BOT" : "BOŞ";
            for (int k = 0; kinds()[i].text != want; k++) { if (k > 3) throw new Exception("Oyuncu türü değişmiyor"); kinds()[i].Click(); }
        }
        Buttons().First(b => b.Class.Contains("bare")).Click(); // karakter değiştir
        Find(rounds == 0 ? "SON KALAN" : rounds + " TUR").Click();
        Find("BAŞLA").Click();
        World.Step(1 / 30f);
        World.Step(1 / 30f);
        if (_root.Director.Engine == null) throw new Exception("Oyun başlamadı");
        if (_root.Director.Engine.State.Players.Count != players) throw new Exception("Oyuncu sayısı yanlış");
    }

    static string RunGame(Dictionary<string, int> asked, int g)
    {
        int frame = 0, start = World.Frame, checks = 0, idle = 0;
        while (Find("TEKRAR OYNA") == null)
        {
            if (++frame > 400000) throw new Exception("Oyun bitmiyor: " + _root.Director.Engine.Pending?.GetType().Name);
            World.Step(1 / 30f);
            if (frame % 97 == 0) { Mouse.current.position.V = new Vector2(R.Next(1920), R.Next(1080)); Mouse.current.leftButton.Down = true; } else Mouse.current.leftButton.Down = false;
            Mouse.current.rightButton.Held = frame % 300 < 40;
            Mouse.current.delta.V = new Vector2(R.Next(-20, 20), R.Next(-9, 9));
            Mouse.current.scroll.V = new Vector2(0, frame % 50 == 0 ? R.Next(-1, 2) : 0);
            CheckNumbers();

            Decision d = _root.Director.Engine.Pending;
            bool prompt = Visible("prompt") || Visible("roll-panel");
            if (prompt)
            {
                Compare(d); checks++;
                asked.TryGetValue(d.GetType().Name, out int n); asked[d.GetType().Name] = n + 1;
                for (int i = 0; i < 3; i++) World.Step(1 / 30f);
                if (R.Next(3) == 0) Tap(R.Next(2) == 0 ? Keyboard.current.rightArrowKey : Keyboard.current.leftArrowKey, 1 / 30f);
                if (R.Next(2) == 0) Tap(Keyboard.current.spaceKey, 1 / 30f);
                else { var options = Buttons().Where(b => Inside(b, "prompt") || Inside(b, "roll-panel")).ToList(); options[R.Next(options.Count)].Click(); }
                World.Step(1 / 30f);
            }
            else if (Find("HAZIRIM") is Button ready) ready.Click();
            else if (Find("DEVAM") is Button next) { if (++idle % 2 == 0) next.Click(); else Tap(Keyboard.current.enterKey, 1 / 30f); }
            // Bazı oyunları duraklatıp "şimdi bitir" ile kapat.
            if (g % 6 == 4 && frame == 6000)
            {
                Tap(Keyboard.current.escapeKey, 1 / 30f);
                Find("OYUNU ŞİMDİ BİTİR").Click();
            }
        }
        Compare(null);
        GameEnded r = _root.Director.Result;
        return $"-> {r.Reason}, kazanan {_root.Director.Seats[r.Winner].Name}, {_root.Director.Engine.State.Round} tur, {(World.Frame - start) / 30 / 60f:0.0} dk, {checks} karar kontrol edildi";
    }

    static bool Inside(VisualElement e, string cls) { for (; e != null; e = e.Parent) if (e.Class.Contains(cls)) return true; return false; }

    /// <summary>Karar anında ekrandaki durum motorla birebir aynı olmalı.</summary>
    static void Compare(Decision d)
    {
        Director dir = _root.Director;
        GameState state = dir.Engine.State;
        bool showdown = state.ShowdownActive;
        for (int i = 0; i < dir.Seats.Count; i++)
        {
            Seat seat = dir.Seats[i];
            string diff = seat.DifferenceFrom(state.Players[i]);
            if (diff != null) throw new Exception($"Ekran motordan farklı ({d?.GetType().Name}): {diff}");
            if (seat.Out || showdown || d == null) continue;
            var there = dir.Seats.Where(s => !s.Out && s.InJail == seat.InJail && (seat.InJail || s.Cell == seat.Cell)).ToList();
            float best = Enumerable.Range(0, there.Count).Min(k => (seat.Pawn.transform.position - (seat.InJail ? BoardLayout.JailSpot(k, there.Count) : BoardLayout.PawnSpot(seat.Cell, k, there.Count))).magnitude);
            if (best > 0.35f) throw new Exception($"{seat.Name} yanlış yerde: kare {seat.Cell}, hapis {seat.InJail}, konum {seat.Pawn.transform.position}, uzaklık {best}");
            foreach (Seat other in there)
                if (other != seat && (other.Pawn.transform.position - seat.Pawn.transform.position).magnitude < 0.6f) throw new Exception($"{seat.Name} ile {other.Name} iç içe");
        }
        TableView table = dir.Table;
        if (table.Deck.Count != state.DeckCount) throw new Exception($"Deste {table.Deck.Count} / {state.DeckCount}");
        if (table.Discard.Count != state.Discard.Count) throw new Exception($"Atılan {table.Discard.Count} / {state.Discard.Count}");
        for (int c = 0; c < Board.Size; c++)
        {
            if (dir.OwnerOf(c) != state.OwnerOf(c)) throw new Exception("Arsa sahibi farklı " + c);
            if (state.OwnerOf(c) >= 0 && (dir.LevelOf(c) != state.LevelOf(c) || dir.RentOf(c) != state.RentOf(c))) throw new Exception("Arsa seviyesi ya da kirası farklı " + c);
        }
    }

    static void CheckNumbers()
    {
        Vector3 p = Camera.main.transform.position;
        if (float.IsNaN(p.x + p.y + p.z) || p.magnitude > 80 || p.y < 0.2f) throw new Exception("Kamera kaçtı: " + p);
    }

    // ---------------------------------------------------------------- Sahne dökümü

    static int Shots(string[] args)
    {
        string folder = args[1];
        Directory.CreateDirectory(folder);
        int seed = int.Parse(args[2]);
        var wanted = args.Skip(3).ToList();
        if (wanted.Remove("giris")) { for (int i = 0; i < 40; i++) World.Step(1 / 30f); Dump(folder, "giris"); }
        foreach (string sub in new[] { "ayarlar", "kurallar" })
            if (wanted.Remove(sub)) { Find(sub.ToUpperInvariant()).Click(); World.Step(1 / 30f); Dump(folder, sub); Find("TAMAM").Click(); World.Step(1 / 30f); }
        if (wanted.Remove("kurulum")) { Find("OYNA").Click(); World.Step(1 / 30f); Dump(folder, "kurulum"); }
        if (wanted.Count == 0) return 0;

        var config = new GameConfig { Seed = seed, RoundLimit = 20 };
        string[] names = { "Oyuncu", "Hawaii", "Dede", "Tuggo" };
        for (int i = 0; i < 4; i++) config.Players.Add(new PlayerSetup(names[i], i > 0, Texts.Characters[i]));
        typeof(GameRoot).GetMethod("Load", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { config });
        World.Step(1 / 30f);
        var bot = new BotBrain(seed + 9);
        int since = 0;
        string last = "";
        for (int frame = 0; frame < 200000 && wanted.Count > 0; frame++)
        {
            World.Step(1 / 30f);
            Decision d = _root.Director.Engine?.Pending;
            string moment = Moment(d);
            since = moment == last ? since + 1 : 0;
            last = moment;
            foreach (string w in wanted.ToArray())
            {
                string[] parts = w.Split(':');
                if (parts[0] == moment && since == (parts.Length > 1 ? int.Parse(parts[1]) : 24)) { Dump(folder, parts[0]); wanted.Remove(w); }
            }
            bool waiting = Visible("prompt") || Visible("roll-panel");
            if (since < 60) continue;
            if (waiting)
            {
                bot.Decide(_root.Director.Engine.State, d, out int c, out int a);
                var prompt = (Prompt)typeof(Director).GetField("Prompt").GetValue(_root.Director);
                typeof(Prompt).GetMethod("Answer", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(prompt, new object[] { c, a });
                since = 0;
            }
            else if (since > 90 && Find("DEVAM") is Button next) next.Click();
        }
        foreach (string w in wanted) Console.WriteLine("bulunamadı: " + w);
        return 0;
    }

    static string Moment(Decision d)
    {
        if (Find("TEKRAR OYNA") != null) return "son";
        if (Find("DEVAM") != null) return "sonuc";
        if (Visible("roll-panel")) return "zar";
        if (Visible("prompt")) return d.GetType().Name.Replace("Decision", "").ToLowerInvariant();
        if (_root.Director.Seats.Any(s => s.Pawn.Body.Walking && s.IsBot)) return "botyuruyor";
        if (_root.Director.Seats.Any(s => s.Pawn.Body.Walking)) return "yuruyor";
        if (_root.Director.Engine != null && _root.Director.Seats.Any(s => s.InJail)) return "hapis";
        return "ara";
    }

    static void Dump(string folder, string name)
    {
        var nodes = new List<object>();
        float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
        float[] Matrix(Transform t)
        {
            Vector3 o = t.TransformPoint(Vector3.zero), x = t.TransformPoint(Vector3.right) - o, y = t.TransformPoint(Vector3.up) - o, z = t.TransformPoint(Vector3.forward) - o;
            return new[] { x.x, y.x, z.x, o.x, x.y, y.y, z.y, o.y, x.z, y.z, z.z, o.z };
        }
        foreach (GameObject g in Camera.main.gameObject.transform.parent == null ? AllObjects() : AllObjects())
        {
            if (!g.activeInHierarchy) continue;
            if (g.Model != null) nodes.Add(new { model = g.Model, part = g.Part, m = Matrix(g.transform) });
            var f = g.GetComponent<MeshFilter>();
            if (f == null) continue;
            Material mat = g.GetComponent<MeshRenderer>().sharedMaterial;
            Color c = mat.Color ?? Color.white;
            nodes.Add(new { mesh = f.sharedMesh.name, v = f.sharedMesh.vertices.SelectMany(V), uv = f.sharedMesh.uv.SelectMany(u => new[] { u.x, u.y }), t = f.sharedMesh.triangles, mat = mat.Base, tex = mat.Texture?.Path, color = new[] { c.r, c.g, c.b, c.a }, m = Matrix(g.transform) });
        }
        Transform cam = Camera.main.transform;
        var data = new { camera = new { pos = V(cam.position), fwd = V(cam.rotation * Vector3.forward), up = V(cam.rotation * Vector3.up), fov = Camera.main.fieldOfView }, nodes };
        File.WriteAllText(Path.Combine(folder, name + ".json"), JsonSerializer.Serialize(data));
        var sb = new StringBuilder();
        UIDocument.Current.Html(sb);
        File.WriteAllText(Path.Combine(folder, name + ".html"), sb.ToString());
        Console.WriteLine($"{name}: {nodes.Count} parça, kamera {cam.position}");
    }

    static IEnumerable<GameObject> AllObjects() => ((List<GameObject>)typeof(World).GetField("Objects", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).ToArray();
}
