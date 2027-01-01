using System.Collections;
using System.Collections.Generic;
using Showdown.Core;
using UnityEngine;

namespace Showdown.Game
{
    /// <summary>Dev poker masası: tahta, kareler, binalar, deste, pot ve süsler.</summary>
    public sealed class TableView : MonoBehaviour
    {
        sealed class Plot
        {
            public Transform Anchor;
            public GameObject Building, Marker;
            public int Level;
        }

        public CardPile Deck { get; private set; }
        public CardPile Discard { get; private set; }
        public IReadOnlyList<Bounds> Obstacles => _obstacles;

        readonly Plot[] _plots = new Plot[Board.Size];
        readonly List<Bounds> _obstacles = new List<Bounds>();
        readonly List<GameObject> _potChips = new List<GameObject>();
        Transform _world, _potRoot, _logo, _tray;
        GameObject _glow;
        Material _glowMaterial;
        Color _glowColor;
        bool _glowOn;

        public static TableView Create(Transform parent)
        {
            var table = new GameObject("Masa").AddComponent<TableView>();
            table.transform.SetParent(parent, false);
            table.Build();
            return table;
        }

        void Build()
        {
            _world = transform;
            Art.Spawn("Table", _world, Vector3.zero);
            Art.Spawn("Board", _world, Vector3.zero);
            Art.Spawn("Lamp", _world, new Vector3(0, 27, 0));
            _logo = Shapes.Make("Logo", _world, Shapes.Quad(11, 11), Art.Printed(Art.Load<Texture2D>("UI/board_logo"), "Decal"), new Vector3(0, BoardLayout.FeltY + 0.005f, 0)).transform;

            foreach (Cell cell in Board.Cells) BuildCell(cell);
            BuildDeck();
            BuildBank();
            BuildDecorations();

            _potRoot = new GameObject("Pot").transform;
            _potRoot.SetParent(_world, false);
            _potRoot.localPosition = BoardLayout.PotSpot;

            _glowMaterial = Art.NewGlow(Color.white);
            _glow = Shapes.Make("Işık", _world, Shapes.Quad(1, 1), _glowMaterial, Vector3.zero);
            _glow.SetActive(false);
        }

        void BuildCell(Cell cell)
        {
            bool corner = BoardLayout.IsCorner(cell.Id);
            Vector3 center = BoardLayout.Center(cell.Id);
            float yaw = BoardLayout.ArrivingYaw(cell.Id);
            var tile = Art.Spawn(corner ? "Tile_Corner" : "Tile_Edge", _world, new Vector3(center.x, 0.22f, center.z), yaw).transform;
            tile.name = $"Kare {cell.Id} {cell.Name}";
            float depth = corner ? BoardLayout.CornerSize : BoardLayout.EdgeSize;
            Shapes.Make("Yüz", tile, Shapes.Quad(BoardLayout.CornerSize - 0.16f, depth - 0.16f), Art.Printed(Art.TileFace(cell.Id)), new Vector3(0, 0.166f, 0));

            int side = BoardLayout.SideOf(cell.Id);
            Vector3 spot = BoardLayout.BuildingSpot(cell.Id);
            float inward = BoardLayout.InwardYaw(side);
            switch (cell.Type)
            {
                case CellType.Property:
                    var anchor = new GameObject("Arsa " + cell.Name).transform;
                    anchor.SetParent(_world, false);
                    anchor.localPosition = spot;
                    anchor.localRotation = Quaternion.Euler(0, inward, 0);
                    _plots[cell.Id] = new Plot { Anchor = anchor };
                    ShowBuilding(cell.Id, 0);
                    _obstacles.Add(new Bounds(spot + Vector3.up * 1.6f, new Vector3(3, 3.2f, 3)));
                    break;
                case CellType.Suit:
                    Art.Spawn("Prop_" + cell.Suit, _world, spot, inward);
                    break;
                case CellType.Draw:
                    BuildCardStand(cell.DrawCount, spot, inward);
                    break;
                case CellType.Spy:
                    Art.Spawn("Prop_Spy", _world, spot, inward);
                    break;
                case CellType.Swap:
                    Art.Spawn("Prop_Swap", _world, spot, inward);
                    break;
                case CellType.Start:
                    // Kapı, başlangıç karesinin çıkışında yolun üstünde durur.
                    Vector3 exit = center + BoardLayout.TravelOf(0) * (BoardLayout.CornerSize / 2);
                    Art.Spawn("Prop_Start", _world, new Vector3(exit.x, 0.22f, exit.z), BoardLayout.LeavingYaw(0) + 180, 1.3f);
                    break;
                case CellType.Jail:
                    Art.Spawn("Prop_Jail", _world, BoardLayout.JailCage, 0, 1.15f);
                    _obstacles.Add(new Bounds(BoardLayout.JailCage + Vector3.up * 1.5f, new Vector3(3.4f, 3, 2.7f)));
                    break;
                case CellType.Police:
                    Vector3 police = new Vector3(17.5f, 0, center.z);
                    Art.Spawn("Prop_Police", _world, police, BoardLayout.InwardYaw(1), 1.15f);
                    _obstacles.Add(new Bounds(police + Vector3.up * 1.3f, new Vector3(2.7f, 2.6f, 3.4f)));
                    break;
                case CellType.FreePark:
                    Vector3 park = new Vector3(center.x, 0, 17.9f);
                    Art.Spawn("Prop_Park", _world, park, BoardLayout.InwardYaw(2));
                    _obstacles.Add(new Bounds(park + Vector3.up * 1.3f, new Vector3(4, 2.6f, 3.6f)));
                    break;
            }
        }

        /// <summary>Kart çekme karelerinin yanındaki sehpaya dik duran kartlar.</summary>
        void BuildCardStand(int count, Vector3 spot, float yaw)
        {
            Transform stand = Art.Spawn("Prop_Draw" + count, _world, spot, yaw, 1.15f).transform;
            for (int i = 0; i < count; i++)
            {
                GameObject card = CardShape.Make(stand, Art.CardBack, 0.62f);
                card.transform.localPosition = new Vector3(-(i - (count - 1) / 2f) * 0.75f, 1.24f, 0);
                card.transform.localRotation = Quaternion.Euler(-84, 180, 0);
            }
        }

        void BuildDeck()
        {
            _tray = Art.Spawn("DeckTray", _world, BoardLayout.DeckSpot, 135).transform;
            Deck = new CardPile(_tray, new Vector3(-0.85f, 0.19f, 0));
            Discard = new CardPile(_tray, new Vector3(0.85f, 0.19f, 0));
            Deck.Set(52);
            Discard.Set(0);
        }

        void BuildBank()
        {
            Vector3 c = BoardLayout.BankSpot;
            ChipStack("Black", 9, c + new Vector3(0.9f, 0, -0.9f), 0.85f);
            ChipStack("Red", 6, c + new Vector3(1.1f, 0, 0.95f), 0.85f);
            ChipStack("Green", 5, c + new Vector3(-0.95f, 0, -1.1f), 0.85f);
            var random = new System.Random(4);
            for (int i = 0; i < 16; i++)
            {
                double a = random.NextDouble() * 6.28, r = random.NextDouble() * 0.8;
                Transform coin = Art.Spawn("Coin", _world, c + new Vector3((float)(System.Math.Cos(a) * r) - 0.1f, 0.05f + i * 0.045f, (float)(System.Math.Sin(a) * r) + 0.1f), random.Next(360), 0.8f).transform;
                coin.localRotation = Quaternion.Euler(random.Next(-14, 14), random.Next(360), random.Next(-14, 14));
            }
        }

        void BuildDecorations()
        {
            ChipStack("Red", 11, new Vector3(20.6f, 0, 20.4f), 1.5f);
            ChipStack("Green", 7, new Vector3(17.2f, 0, 21.6f), 1.5f);
            ChipStack("Black", 5, new Vector3(21.9f, 0, 16.9f), 1.5f);
            ChipStack("Blue", 12, new Vector3(-20.8f, 0, -20.2f), 1.5f);
            ChipStack("Red", 6, new Vector3(-17.4f, 0, -21.7f), 1.5f);
            ChipStack("Green", 9, new Vector3(-21.8f, 0, 19.2f), 1.5f);
            ChipStack("Black", 8, new Vector3(20.6f, 0, -20.6f), 1.5f);
            ChipStack("Blue", 4, new Vector3(22.1f, 0, -17.1f), 1.5f);

            // Masanın kenarında açık duran floş ve birkaç dağınık kart.
            string[] royal = { "10", "J", "Q", "K", "A" };
            for (int i = 0; i < royal.Length; i++)
                LooseCard("spade_" + royal[i], new Vector3(-5.6f + i * 2.6f, 0.05f + i * 0.02f, 21.7f - Mathf.Abs(i - 2) * 0.3f), 180 + (i - 2) * 7);
            LooseCard("heart_A", new Vector3(-21.6f, 0.04f, -4.5f), 70);
            LooseCard("diamond_7", new Vector3(-21.2f, 0.06f, -1.3f), 108);
            LooseCard("club_Q", new Vector3(21.5f, 0.04f, 3.2f), -76);
            LooseCard("back", new Vector3(4.2f, 0.04f, -21.8f), 24);

            BigDie(new Vector3(-21.7f, 0, 8.2f), 5, 24);
            BigDie(new Vector3(-20.2f, 0, 11.4f), 3, 61);
            BigDie(new Vector3(9.8f, 0, -21.6f), 6, 12);
        }

        void ChipStack(string color, int count, Vector3 at, float scale)
        {
            var random = new System.Random(count * 31 + color.Length);
            for (int i = 0; i < count; i++)
            {
                var jitter = new Vector3((float)random.NextDouble() - 0.5f, 0, (float)random.NextDouble() - 0.5f) * (0.12f * scale);
                Art.Spawn("Chip_" + color, _world, at + jitter + Vector3.up * (i * 0.262f * scale), random.Next(360), scale);
            }
        }

        void LooseCard(string face, Vector3 at, float yaw)
        {
            GameObject card = CardShape.Make(_world, Art.Load<Texture2D>("Cards/" + face), 2.1f);
            card.transform.localPosition = at;
            card.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        void BigDie(Vector3 at, int value, float yaw)
        {
            DiceView die = DiceView.Create(_world);
            die.gameObject.SetActive(true);
            die.transform.localScale = Vector3.one * 2.3f;
            die.transform.localPosition = at + Vector3.up * 1.15f;
            die.transform.localRotation = Quaternion.Euler(0, yaw, 0) * DiceView.RotationFor(value);
        }

        // ---------------------------------------------------------------- Arsalar

        /// <summary>level 0: satılık tabelası, 1-4: bina.</summary>
        void ShowBuilding(int cell, int level)
        {
            Plot plot = _plots[cell];
            if (plot.Building != null) Destroy(plot.Building);
            plot.Level = level;
            plot.Building = Art.Spawn(level == 0 ? "SaleSign" : $"{Board.Cells[cell].Suit}_{level}", plot.Anchor, Vector3.zero);
        }

        public Vector3 BuildingTop(int cell) => _plots[cell].Anchor.position + Vector3.up * (1.6f + _plots[cell].Level * 1.2f);

        public IEnumerator Construct(int cell, int level, Color owner, string character)
        {
            Plot plot = _plots[cell];
            yield return Tween.Run(0.18f, t => plot.Building.transform.localScale = new Vector3(1, 1 - 0.95f * t, 1));
            ShowBuilding(cell, level);
            if (plot.Marker == null) plot.Marker = BuildMarker(plot.Anchor, owner, character);
            Transform b = plot.Building.transform;
            yield return Tween.Run(0.55f, t =>
            {
                float k = Tween.BackOut(t);
                b.localScale = new Vector3(Mathf.Lerp(0.8f, 1, k), Mathf.Max(0.02f, k), Mathf.Lerp(0.8f, 1, k));
            });
        }

        public IEnumerator Demolish(int cell)
        {
            Plot plot = _plots[cell];
            yield return Tween.Run(0.35f, t => plot.Building.transform.localScale = new Vector3(1, 1 - 0.97f * t * t, 1));
            if (plot.Marker != null) Destroy(plot.Marker);
            plot.Marker = null;
            ShowBuilding(cell, 0);
        }

        /// <summary>Sahibin renginde zemin çerçevesi ve portreli bayrak.</summary>
        static GameObject BuildMarker(Transform anchor, Color color, string character)
        {
            var marker = new GameObject("Sahip");
            marker.transform.SetParent(anchor, false);
            Material paint = Art.Paint(color);
            var ink = Art.Load<Material>("Base/Ink");
            Shapes.Make("Zemin", marker.transform, Shapes.Box(3.0f, 0.07f, 3.6f), paint, Vector3.zero);
            Shapes.Make("Zemin çizgisi", marker.transform, Shapes.Box(3.12f, 0.05f, 3.72f), ink, Vector3.zero);
            Art.Spawn("FlagPole", marker.transform, new Vector3(1.36f, 0, 1.75f));
            var flag = new GameObject("Bayrak").transform;
            flag.SetParent(marker.transform, false);
            flag.localPosition = new Vector3(0.86f, 1.78f, 1.75f);
            // Dik duran bayrak: yüzü tahtaya bakar.
            flag.localRotation = Quaternion.Euler(-90, 180, 0);
            Shapes.Make("Çizgi", flag, Shapes.Quad(1.04f, 1.04f), ink, Vector3.zero, true);
            Shapes.Make("Arka çizgi", flag, Shapes.Quad(1.04f, 1.04f, true), ink, new Vector3(0, -0.01f, 0));
            Shapes.Make("Kenarlık", flag, Shapes.Quad(0.96f, 0.96f), paint, new Vector3(0, 0.01f, 0));
            Shapes.Make("Arka", flag, Shapes.Quad(0.96f, 0.96f, true), paint, new Vector3(0, -0.02f, 0));
            Shapes.Make("Portre", flag, Shapes.Quad(0.84f, 0.84f), Art.Printed(Art.Portrait(character), "Card"), new Vector3(0, 0.02f, 0));
            return marker;
        }

        // ---------------------------------------------------------------- Işık, pot

        /// <summary>Bir kareyi parlatır; cell -1 ise söndürür.</summary>
        public void Highlight(int cell, Color color)
        {
            _glowOn = cell >= 0;
            _glow.SetActive(_glowOn);
            if (!_glowOn) return;
            _glowColor = color;
            _glow.transform.localPosition = BoardLayout.Center(cell) + Vector3.up * 0.015f;
            _glow.transform.localRotation = Quaternion.Euler(0, BoardLayout.ArrivingYaw(cell), 0);
            _glow.transform.localScale = new Vector3(BoardLayout.CornerSize, 1, BoardLayout.IsCorner(cell) ? BoardLayout.CornerSize : BoardLayout.EdgeSize);
        }

        void Update()
        {
            if (!_glowOn) return;
            Color c = _glowColor;
            c.a = 0.2f + 0.14f * Mathf.Sin(Time.time * 4);
            Art.SetColor(_glowMaterial, c);
        }

        /// <summary>Pottaki altını fiş yığınlarıyla gösterir.</summary>
        public void ShowPot(int amount)
        {
            string[] colors = { "Red", "Green", "Blue", "Black" };
            while (_potChips.Count > amount)
            {
                Destroy(_potChips[_potChips.Count - 1]);
                _potChips.RemoveAt(_potChips.Count - 1);
            }
            while (_potChips.Count < Mathf.Min(amount, 60))
            {
                int i = _potChips.Count, stack = i % 6, level = i / 6;
                float a = stack * Mathf.PI / 3;
                var at = new Vector3(Mathf.Cos(a) * 1.15f, level * 0.17f, Mathf.Sin(a) * 1.15f);
                _potChips.Add(Art.Spawn("Chip_" + colors[(stack + level) % 4], _potRoot, at, i * 47, 0.62f));
            }
        }

        public void SetLogoVisible(bool visible) => _logo.gameObject.SetActive(visible);
    }
}
