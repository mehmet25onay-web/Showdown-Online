using System.Collections.Generic;
using Showdown.Core;

namespace Showdown.Game
{
    /// <summary>Ekranda görünen Türkçe metinler.</summary>
    public static class Texts
    {
        public static readonly string[] Characters = { "Rocker", "Hawaii", "Dede", "Tuggo", "Pilot", "Profesor" };

        public static string CharacterName(string key) => key == "Profesor" ? "Profesör" : key;

        public static string Hand(HandCategory category)
        {
            switch (category)
            {
                case HandCategory.RoyalFlush: return "Royal Flush";
                case HandCategory.StraightFlush: return "Straight Flush";
                case HandCategory.FourOfAKind: return "Kare";
                case HandCategory.FullHouse: return "Full House";
                case HandCategory.Flush: return "Flush";
                case HandCategory.Straight: return "Kent";
                case HandCategory.ThreeOfAKind: return "Üçlü";
                case HandCategory.TwoPair: return "Döper";
                case HandCategory.OnePair: return "Per";
                default: return "Yüksek Kart";
            }
        }

        public static string Hand(IReadOnlyList<Card> cards)
        {
            HandValue value = HandEvaluator.Evaluate(cards);
            if (value.IsEmpty) return "Elin boş";
            return value.Category == HandCategory.HighCard ? $"Yüksek Kart ({Card.NameOfRank(value.TopRank)})" : Hand(value.Category);
        }

        public static string SuitName(Suit suit)
        {
            switch (suit)
            {
                case Suit.Heart: return "Kupa";
                case Suit.Club: return "Sinek";
                case Suit.Spade: return "Maça";
                default: return "Karo";
            }
        }

        public static string Describe(Cell cell)
        {
            switch (cell.Type)
            {
                case CellType.Start: return $"Buradan her geçişte {GameEngine.StartSalary} altın alırsın. Tur sayında herkesin önüne geçersen Showdown başlar.";
                case CellType.Suit: return $"Elinde {SuitName(cell.Suit)} varsa 1 altın alırsın, yoksa 1 altın ödersin.";
                case CellType.Draw: return cell.DrawCount == 1 ? "Desteden 1 kart çekersin." : $"Desteden {cell.DrawCount} kart çekersin.";
                case CellType.Spy: return "Bir rakibin elini görürsün.";
                case CellType.Swap: return "İstersen elindeki bir kartı desteyle değiştirirsin.";
                case CellType.Police: return "Doğruca hapse gidersin.";
                case CellType.Jail: return $"Ziyaretçiysen bir şey olmaz. Tutukluysan bir tur bekler, sonra {GameEngine.JailFee} altın öder ya da 6 atmaya çalışırsın.";
                case CellType.FreePark: return "Dinlenme yeri. Bir şey olmaz.";
                default: return $"El limitine +{Board.HandBonus(cell.Suit)} kart ekler.";
            }
        }

        public static string Money(MoneyReason reason)
        {
            switch (reason)
            {
                case MoneyReason.Salary: return "Başlangıç";
                case MoneyReason.Rent: return "Kira";
                case MoneyReason.SuitBonus: return "Renk ödülü";
                case MoneyReason.SuitPenalty: return "Renk cezası";
                case MoneyReason.Purchase: return "Arsa";
                case MoneyReason.Upgrade: return "Geliştirme";
                case MoneyReason.PropertySale: return "Satış";
                case MoneyReason.JailFee: return "Kefalet";
                case MoneyReason.Ante: return "Masa payı";
                case MoneyReason.Bet: return "Bahis";
                default: return "Pot";
            }
        }

        public static readonly (string Title, string Body)[] Rules =
        {
            ("Amaç", "Arsa topla, kart biriktir ve Showdown'larda potu kazan. Altını ve arsası kalmayan elenir. Son kalan ya da tur sınırı dolunca en zengin olan kazanır."),
            ("Sıran gelince", $"Zar at. Piyonun kendi yürür. Her zar atışında %{(int)(GameEngine.LuckyCardChance * 100)} ihtimalle bir şans kartı da çekersin."),
            ("Arsalar", "Sahipsiz arsayı alabilirsin. Kendi arsana yeniden gelirsen 4. seviyeye kadar geliştirirsin. Bir rengin bütün arsaları seninse kira yükselir. Her arsa el limitini de artırır: Kupa +1, Sinek +2, Maça +3, Karo +4."),
            ("Hapis", $"Polis karesi hapse götürür. İlk tur beklersin. İkinci tur {GameEngine.JailFee} altın öder ya da zarda 6 ararsın. Üçüncü tur serbestsin."),
            ("Showdown", $"Başlangıçtan geçip tur sayısında tek başına öne geçen Showdown başlatır. Herkes pota {GameEngine.Ante} altın koyar, sonra bahisler döner: Stand, Call, Raise ya da Fold. En iyi 5 kartlık el kazanır."),
            ("Pot", "2 kişi kaldıysa kazanan hepsini alır. 3 ya da daha fazla kişi kaldıysa birinci %75'ini, ikinci gerisini alır. Showdown bitince eller toplanır ve herkese 1 kart dağıtılır."),
            ("El sırası", "Royal Flush > Straight Flush > Kare > Full House > Flush > Kent > Üçlü > Döper > Per > Yüksek Kart"),
        };
    }
}
