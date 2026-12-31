using System;
using System.Collections.Generic;

namespace Showdown.Core
{
    /// <summary>
    /// Motor bir oyuncudan cevap beklediğinde üretilir. Cevap iki tam sayıdan ibarettir
    /// (Choice ve Amount), böylece ağ üzerinden olduğu gibi gönderilebilir.
    /// </summary>
    public abstract class Decision
    {
        public const int No = 0, Yes = 1;

        public readonly int Player;
        public int Choice { get; private set; }
        public int Amount { get; private set; }

        protected Decision(int player) { Player = player; }

        public abstract bool IsValid(int choice, int amount);

        internal void SetAnswer(int choice, int amount)
        {
            if (!IsValid(choice, amount))
                throw new ArgumentException($"{GetType().Name} için geçersiz cevap: {choice}, {amount}");
            Choice = choice;
            Amount = amount;
        }

        protected static bool IsYesNo(int choice) => choice == No || choice == Yes;
    }

    /// <summary>Sıradaki oyuncu zar atacak.</summary>
    public sealed class RollDecision : Decision
    {
        public RollDecision(int player) : base(player) { }
        public override bool IsValid(int choice, int amount) => choice == Yes;
    }

    public sealed class BuyDecision : Decision
    {
        public readonly int CellId;
        public BuyDecision(int player, int cellId) : base(player) { CellId = cellId; }
        public override bool IsValid(int choice, int amount) => IsYesNo(choice);
    }

    public sealed class UpgradeDecision : Decision
    {
        public readonly int CellId, Cost, CurrentRent, NextRent;
        public UpgradeDecision(int player, int cellId, int cost, int currentRent, int nextRent) : base(player)
        {
            CellId = cellId; Cost = cost; CurrentRent = currentRent; NextRent = nextRent;
        }
        public override bool IsValid(int choice, int amount) => IsYesNo(choice);
    }

    /// <summary>El doluyken yeni kart geldi. Choice: atılacak kartın eldeki yeri, -1 ise yeni kart atılır.</summary>
    public sealed class DiscardDecision : Decision
    {
        public const int DiscardNewCard = -1;
        public readonly Card NewCard;
        public readonly int HandCount;
        public DiscardDecision(int player, Card newCard, int handCount) : base(player) { NewCard = newCard; HandCount = handCount; }
        public override bool IsValid(int choice, int amount) => choice >= DiscardNewCard && choice < HandCount;
    }

    /// <summary>Arsa satışından sonra el limiti düştü. Choice: atılacak kartın eldeki yeri.</summary>
    public sealed class TrimDecision : Decision
    {
        public readonly int Excess, HandCount;
        public TrimDecision(int player, int excess, int handCount) : base(player) { Excess = excess; HandCount = handCount; }
        public override bool IsValid(int choice, int amount) => choice >= 0 && choice < HandCount;
    }

    /// <summary>Ödeme için arsa satılmalı. Choice: satılacak karenin kimliği.</summary>
    public sealed class SellDecision : Decision
    {
        public readonly int AmountDue, Money;
        public readonly IReadOnlyList<int> Sellable;
        public SellDecision(int player, int amountDue, int money, IReadOnlyList<int> sellable) : base(player)
        {
            AmountDue = amountDue; Money = money; Sellable = sellable;
        }
        public override bool IsValid(int choice, int amount)
        {
            foreach (int id in Sellable) if (id == choice) return true;
            return false;
        }
    }

    public sealed class JailDecision : Decision
    {
        public const int Roll = 0, Pay = 1;
        public readonly bool CanPay;
        public JailDecision(int player, bool canPay) : base(player) { CanPay = canPay; }
        public override bool IsValid(int choice, int amount) => choice == Roll || (choice == Pay && CanPay);
    }

    /// <summary>Casus karesi. Choice: eli görülecek oyuncu.</summary>
    public sealed class SpyTargetDecision : Decision
    {
        public readonly IReadOnlyList<int> Targets;
        public SpyTargetDecision(int player, IReadOnlyList<int> targets) : base(player) { Targets = targets; }
        public override bool IsValid(int choice, int amount)
        {
            foreach (int t in Targets) if (t == choice) return true;
            return false;
        }
    }

    /// <summary>Casus, hedefin elini görüyor; oyuncu kapatınca devam edilir.</summary>
    public sealed class SpyRevealDecision : Decision
    {
        public readonly int Target;
        public readonly IReadOnlyList<Card> Cards;
        public SpyRevealDecision(int player, int target, IReadOnlyList<Card> cards) : base(player) { Target = target; Cards = cards; }
        public override bool IsValid(int choice, int amount) => choice == Yes;
    }

    /// <summary>Mavi Döngü. Choice: desteyle değiştirilecek kartın eldeki yeri, -1 ise geç.</summary>
    public sealed class SwapDecision : Decision
    {
        public const int Skip = -1;
        public readonly int HandCount;
        public SwapDecision(int player, int handCount) : base(player) { HandCount = handCount; }
        public override bool IsValid(int choice, int amount) => choice >= Skip && choice < HandCount;
    }

    /// <summary>
    /// Showdown bahsi. Choice: <see cref="Fold"/>, <see cref="Match"/> (stand/call) ya da <see cref="Raise"/>;
    /// Raise için Amount oyuncunun yeni toplam bahsidir.
    /// </summary>
    public sealed class BetDecision : Decision
    {
        public const int Fold = 0, Match = 1, Raise = 2;
        public readonly int CurrentBet, MyBet, Money, Pot;
        public BetDecision(int player, int currentBet, int myBet, int money, int pot) : base(player)
        {
            CurrentBet = currentBet; MyBet = myBet; Money = money; Pot = pot;
        }
        public int ToCall => Math.Max(0, CurrentBet - MyBet);
        public bool CanRaise => Money > ToCall;
        public int MinRaise => CurrentBet + 1;
        public int MaxRaise => MyBet + Money;
        public override bool IsValid(int choice, int amount)
        {
            if (choice == Fold || choice == Match) return true;
            return choice == Raise && CanRaise && amount >= MinRaise && amount <= MaxRaise;
        }
    }
}
