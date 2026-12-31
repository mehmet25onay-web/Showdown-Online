using System.Collections.Generic;

namespace Showdown.Core
{
    /// <summary>
    /// Oyunda olan her şey sırayla bir olay olarak yayınlanır. Görünüm katmanı bu akışı oynatır;
    /// online modda aynı akış istemcilere gönderilecek.
    /// </summary>
    public abstract class GameEvent { }

    public enum DrawReason { Lucky, Cell, Swap, NewHand }
    public enum MoneyReason { Salary, Rent, SuitBonus, SuitPenalty, Purchase, Upgrade, PropertySale, JailFee, Ante, Bet, Prize }
    public enum JailExit { Paid, RolledSix, Served }
    public enum BetAction { Fold, Stand, Call, Raise }
    public enum EndReason { LastStanding, RoundLimit, Requested }

    public sealed class TurnStarted : GameEvent
    {
        public readonly int Player, Round;
        public TurnStarted(int player, int round) { Player = player; Round = round; }
    }

    public sealed class DiceRolled : GameEvent
    {
        public readonly int Player, Value;
        /// <summary>Hapisten çıkmak için atılan zar; piyonu yürütmez.</summary>
        public readonly bool ForJail;
        public DiceRolled(int player, int value, bool forJail) { Player = player; Value = value; ForJail = forJail; }
    }

    public sealed class PawnMoved : GameEvent
    {
        public readonly int Player, From, Steps;
        public int To => (From + Steps) % Board.Size;
        public PawnMoved(int player, int from, int steps) { Player = player; From = from; Steps = steps; }
    }

    public sealed class CellLanded : GameEvent
    {
        public readonly int Player, CellId;
        public CellLanded(int player, int cellId) { Player = player; CellId = cellId; }
    }

    public sealed class MoneyMoved : GameEvent
    {
        public const int Bank = -1, PotAccount = -2;
        /// <summary>Oyuncu sırası, <see cref="Bank"/> ya da <see cref="PotAccount"/>.</summary>
        public readonly int From, To, Amount;
        public readonly MoneyReason Reason;
        /// <summary>İşlemden sonraki bakiyeler (banka için 0).</summary>
        public readonly int FromBalance, ToBalance;
        public MoneyMoved(int from, int to, int amount, MoneyReason reason, int fromBalance, int toBalance)
        {
            From = from; To = to; Amount = amount; Reason = reason; FromBalance = fromBalance; ToBalance = toBalance;
        }
    }

    public sealed class CardDrawn : GameEvent
    {
        public readonly int Player, DeckLeft;
        public readonly Card Card;
        public readonly DrawReason Reason;
        /// <summary>El doluysa kart ele girmez, önce atma kararı beklenir.</summary>
        public readonly bool HandFull;
        public CardDrawn(int player, Card card, DrawReason reason, bool handFull, int deckLeft)
        {
            Player = player; Card = card; Reason = reason; HandFull = handFull; DeckLeft = deckLeft;
        }
    }

    /// <summary>Bir kart atıldı. HandIndex -1 ise ele hiç girmemiş yeni kart atılmıştır.</summary>
    public sealed class CardDiscarded : GameEvent
    {
        public readonly int Player, HandIndex;
        public readonly Card Card;
        public CardDiscarded(int player, int handIndex, Card card) { Player = player; HandIndex = handIndex; Card = card; }
    }

    /// <summary>El doluyken bekleyen kart, yer açıldığı için ele girdi.</summary>
    public sealed class CardKept : GameEvent
    {
        public readonly int Player;
        public readonly Card Card;
        public CardKept(int player, Card card) { Player = player; Card = card; }
    }

    public sealed class DeckReshuffled : GameEvent
    {
        public readonly int DeckCount;
        public DeckReshuffled(int deckCount) { DeckCount = deckCount; }
    }

    public sealed class PropertyBought : GameEvent
    {
        public readonly int Player, CellId;
        public readonly bool CompletesSet;
        public PropertyBought(int player, int cellId, bool completesSet) { Player = player; CellId = cellId; CompletesSet = completesSet; }
    }

    public sealed class PropertyUpgraded : GameEvent
    {
        public readonly int Player, CellId, Level;
        public PropertyUpgraded(int player, int cellId, int level) { Player = player; CellId = cellId; Level = level; }
    }

    public sealed class PropertySold : GameEvent
    {
        public readonly int Player, CellId;
        public PropertySold(int player, int cellId) { Player = player; CellId = cellId; }
    }

    public sealed class PlayerJailed : GameEvent
    {
        public readonly int Player;
        public PlayerJailed(int player) { Player = player; }
    }

    /// <summary>Hapiste geçen tur. Roll 0 ise zar atılmadan beklendi.</summary>
    public sealed class JailWaited : GameEvent
    {
        public readonly int Player, Roll;
        public JailWaited(int player, int roll) { Player = player; Roll = roll; }
    }

    public sealed class JailReleased : GameEvent
    {
        public readonly int Player;
        public readonly JailExit How;
        public JailReleased(int player, JailExit how) { Player = player; How = how; }
    }

    public sealed class SpyUsed : GameEvent
    {
        public readonly int Player, Target;
        public SpyUsed(int player, int target) { Player = player; Target = target; }
    }

    public sealed class PlayerEliminated : GameEvent
    {
        public readonly int Player;
        public PlayerEliminated(int player) { Player = player; }
    }

    public sealed class ShowdownStarted : GameEvent
    {
        public readonly int TriggeredBy;
        public ShowdownStarted(int triggeredBy) { TriggeredBy = triggeredBy; }
    }

    public sealed class BetPlaced : GameEvent
    {
        public readonly int Player;
        public readonly BetAction Action;
        /// <summary>Bu hamlede pota eklenen miktar.</summary>
        public readonly int Paid;
        public readonly int CurrentBet, Pot;
        public BetPlaced(int player, BetAction action, int paid, int currentBet, int pot)
        {
            Player = player; Action = action; Paid = paid; CurrentBet = currentBet; Pot = pot;
        }
    }

    public sealed class ShowdownEntry
    {
        public readonly int Player, Prize;
        public readonly bool Folded;
        public readonly HandValue Value;
        public readonly IReadOnlyList<Card> Cards;
        public ShowdownEntry(int player, int prize, bool folded, HandValue value, IReadOnlyList<Card> cards)
        {
            Player = player; Prize = prize; Folded = folded; Value = value; Cards = cards;
        }
    }

    /// <summary>Kazanandan başlayarak sıralı sonuç; fold yapanlar en sonda ve kartları gizli.</summary>
    public sealed class ShowdownResolved : GameEvent
    {
        public readonly IReadOnlyList<ShowdownEntry> Entries;
        public readonly int Pot;
        public ShowdownResolved(IReadOnlyList<ShowdownEntry> entries, int pot) { Entries = entries; Pot = pot; }
    }

    /// <summary>Showdown sonrası herkesin eli toplandı; ardından yeni kartlar dağıtılır.</summary>
    public sealed class HandsCollected : GameEvent { }

    public sealed class GameEnded : GameEvent
    {
        public readonly int Winner;
        public readonly EndReason Reason;
        public readonly IReadOnlyList<int> Ranking;
        public GameEnded(int winner, EndReason reason, IReadOnlyList<int> ranking) { Winner = winner; Reason = reason; Ranking = ranking; }
    }
}
