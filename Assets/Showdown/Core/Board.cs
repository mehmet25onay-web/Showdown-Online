using System.Collections.Generic;

namespace Showdown.Core
{
    public enum CellType { Start, Property, Suit, Draw, Spy, Swap, Police, Jail, FreePark }

    public sealed class Cell
    {
        public readonly int Id;
        public readonly CellType Type;
        public readonly string Name;
        /// <summary>Arsa ve suit karelerinde geçerli.</summary>
        public readonly Suit Suit;
        public readonly int Price;
        public readonly int Rent;
        /// <summary>Renk seti tamamlanınca geçerli olan taban kira.</summary>
        public readonly int FullSetRent;
        public readonly int DrawCount;

        internal Cell(int id, CellType type, string name, Suit suit = Suit.Heart,
            int price = 0, int rent = 0, int fullSetRent = 0, int drawCount = 0)
        {
            Id = id; Type = type; Name = name; Suit = suit;
            Price = price; Rent = rent; FullSetRent = fullSetRent; DrawCount = drawCount;
        }

        /// <summary>Alış fiyatının yarısı, yukarı yuvarlanmış.</summary>
        public int UpgradeCost => (Price + 1) / 2;
    }

    /// <summary>32 karelik tahta. Köşeler: 0 Başlangıç, 8 Ziyaret/Ceza, 16 Polis, 24 Serbest Park.</summary>
    public static class Board
    {
        public const int Size = 32;
        public const int SideLength = 8;
        public const int JailCell = 8;
        public const int MaxLevel = 4;

        public static readonly IReadOnlyList<Cell> Cells = Build();

        static readonly int[][] PropertyIdsBySuit = CollectProperties();

        /// <summary>Bir arsanın el limitine kattığı ek kart sayısı.</summary>
        public static int HandBonus(Suit suit)
        {
            switch (suit)
            {
                case Suit.Heart: return 1;
                case Suit.Club: return 2;
                case Suit.Spade: return 3;
                default: return 4;
            }
        }

        public static IReadOnlyList<int> PropertiesOf(Suit suit) => PropertyIdsBySuit[(int)suit];

        static Cell[] Build()
        {
            var cells = new List<Cell>(Size);
            void Add(CellType type, string name, int draw = 0) => cells.Add(new Cell(cells.Count, type, name, drawCount: draw));
            void AddSuit(Suit suit, string name) => cells.Add(new Cell(cells.Count, CellType.Suit, name, suit));
            void Prop(Suit suit, string name)
            {
                int price, rent, full;
                switch (suit)
                {
                    case Suit.Heart: price = 2; rent = 1; full = 3; break;
                    case Suit.Club: price = 4; rent = 2; full = 5; break;
                    case Suit.Spade: price = 6; rent = 3; full = 8; break;
                    default: price = 10; rent = 5; full = 14; break;
                }
                cells.Add(new Cell(cells.Count, CellType.Property, name, suit, price, rent, full));
            }

            Add(CellType.Start, "Başlangıç");
            Prop(Suit.Heart, "Sevgi Meydanı");
            AddSuit(Suit.Heart, "Kupa");
            Prop(Suit.Heart, "Yurts Arası");
            Add(CellType.Draw, "Kart +1", 1);
            Prop(Suit.Heart, "Pars Kalesi");
            Add(CellType.Spy, "Casus");
            Prop(Suit.Heart, "Kalpler Vadisi");

            Add(CellType.Jail, "Ziyaret / Ceza");
            Prop(Suit.Club, "Doğa Hent");
            AddSuit(Suit.Club, "Sinek");
            Prop(Suit.Club, "Yaşlı Tepe");
            Add(CellType.Draw, "Kart +2", 2);
            Prop(Suit.Club, "Yonca Yolu");
            Add(CellType.Swap, "Mavi Döngü");
            Prop(Suit.Club, "Garş Beton");

            Add(CellType.Police, "Polis");
            Prop(Suit.Spade, "İmran Kalesi");
            AddSuit(Suit.Spade, "Maça");
            Prop(Suit.Spade, "Gökkuşağı Zirvesi");
            Add(CellType.Draw, "Kart +1", 1);
            Prop(Suit.Spade, "İhtişamlı Köy");
            Add(CellType.Draw, "Kart +1", 1);
            Add(CellType.Draw, "Kart +1", 1);

            Add(CellType.FreePark, "Serbest Park");
            Prop(Suit.Diamond, "Cennet Vadisi");
            AddSuit(Suit.Diamond, "Karo");
            Prop(Suit.Diamond, "Parıltılı Kule");
            Add(CellType.Draw, "Kart +2", 2);
            Prop(Suit.Diamond, "Kristal Saray");
            Add(CellType.Draw, "Kart +1", 1);
            Add(CellType.Draw, "Kart +2", 2);
            return cells.ToArray();
        }

        static int[][] CollectProperties()
        {
            var result = new int[4][];
            for (int s = 0; s < 4; s++)
            {
                var ids = new List<int>();
                foreach (Cell c in Cells)
                    if (c.Type == CellType.Property && (int)c.Suit == s) ids.Add(c.Id);
                result[s] = ids.ToArray();
            }
            return result;
        }
    }
}
