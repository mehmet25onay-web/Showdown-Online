using System;
using System.Collections.Generic;

namespace Showdown.Core
{
    /// <summary>HTML sürümündeki bot davranışı. Yalnızca kendi görebileceği bilgiyi kullanır.</summary>
    public sealed class BotBrain
    {
        readonly Rng _rng;

        public BotBrain(int seed) { _rng = new Rng(seed); }

        public void Decide(GameState state, Decision decision, out int choice, out int amount)
        {
            PlayerState me = state.Players[decision.Player];
            amount = 0;
            switch (decision)
            {
                case BuyDecision buy: choice = ShouldBuy(state, me, Board.Cells[buy.CellId]) ? Decision.Yes : Decision.No; break;
                case UpgradeDecision _: choice = _rng.NextDouble() > 0.4 ? Decision.Yes : Decision.No; break;
                case DiscardDecision discard: choice = PickDiscard(me, discard.NewCard); break;
                case TrimDecision _: choice = WeakestCard(me); break;
                case SwapDecision _: choice = WeakestCard(me); break;
                case SellDecision sell: choice = Cheapest(sell.Sellable); break;
                case JailDecision jail:
                    // Son parasını verip iflas etmez.
                    choice = jail.CanPay && (me.Money > GameEngine.JailFee || me.Properties.Count > 0) ? JailDecision.Pay : JailDecision.Roll;
                    break;
                case SpyTargetDecision spy: choice = Richest(state, spy.Targets); break;
                case BetDecision bet: Bet(me, bet, out choice, out amount); break;
                default: choice = Decision.Yes; break;
            }
        }

        static bool ShouldBuy(GameState state, PlayerState me, Cell cell)
        {
            if (me.Money < cell.Price) return false;
            if (cell.Price <= 4 || me.Money >= cell.Price * 2) return true;
            foreach (int id in Board.PropertiesOf(cell.Suit))
                if (id != cell.Id && state.OwnerOf(id) != me.Index) return false;
            return true;
        }

        static int PickDiscard(PlayerState me, Card newCard)
        {
            var hand = new List<Card>(me.Hand);
            int best = DiscardDecision.DiscardNewCard;
            int bestScore = HandEvaluator.Evaluate(hand).Score;
            for (int i = 0; i < me.Hand.Count; i++)
            {
                hand[i] = newCard;
                int score = HandEvaluator.Evaluate(hand).Score;
                if (score > bestScore) { bestScore = score; best = i; }
                hand[i] = me.Hand[i];
            }
            return best;
        }

        static int WeakestCard(PlayerState me)
        {
            int worst = 0;
            for (int i = 1; i < me.Hand.Count; i++)
                if (me.Hand[i].Rank < me.Hand[worst].Rank) worst = i;
            return worst;
        }

        static int Cheapest(IReadOnlyList<int> cells)
        {
            int best = cells[0];
            foreach (int id in cells) if (Board.Cells[id].Price < Board.Cells[best].Price) best = id;
            return best;
        }

        static int Richest(GameState state, IReadOnlyList<int> players)
        {
            int best = players[0];
            foreach (int i in players) if (state.Players[i].Wealth > state.Players[best].Wealth) best = i;
            return best;
        }

        void Bet(PlayerState me, BetDecision bet, out int choice, out int amount)
        {
            HandCategory hand = HandEvaluator.Evaluate(me.Hand).Category;
            bool strong = hand >= HandCategory.Straight;
            bool medium = hand >= HandCategory.TwoPair;
            double roll = _rng.NextDouble();
            choice = BetDecision.Match;
            amount = 0;

            if (bet.ToCall >= bet.Money) return;
            if (bet.ToCall == 0)
            {
                if ((strong && roll > 0.25) || (!strong && medium && roll > 0.6)) choice = BetDecision.Raise;
            }
            else if (strong)
            {
                if (roll < 0.05) choice = BetDecision.Fold;
                else if (roll < 0.75) choice = BetDecision.Raise;
            }
            else if (medium)
            {
                if (roll < 0.20) choice = BetDecision.Fold;
                else if (roll < 0.50) choice = BetDecision.Raise;
            }
            else
            {
                if (roll < 0.50) choice = BetDecision.Fold;
                else if (roll < 0.60) choice = BetDecision.Raise;
            }

            if (choice == BetDecision.Raise)
                amount = Math.Min(bet.MinRaise + _rng.Next(3), bet.MaxRaise);
        }
    }
}
