using System;
using RetroJackpotSlots.Data;

namespace RetroJackpotSlots.Core
{
    public sealed class PayoutEvaluator
    {
        private readonly PaytableConfig paytable;

        public PayoutEvaluator(PaytableConfig paytable)
        {
            this.paytable = paytable ?? throw new ArgumentNullException(nameof(paytable));
        }

        public SpinOutcome Evaluate(SymbolId[] centerRow, int betAmount, int feverMultiplier)
        {
            if (centerRow == null || centerRow.Length != 3)
                throw new ArgumentException("Expected exactly 3 center symbols.", nameof(centerRow));

            int appliedFever = feverMultiplier > 1 ? feverMultiplier : 1;
            bool allMatch = centerRow[0] == centerRow[1] && centerRow[1] == centerRow[2];

            if (!allMatch)
            {
                bool nearMiss = centerRow[0] == centerRow[1];
                return new SpinOutcome(
                    centerRow,
                    isWin: false,
                    isJackpot: false,
                    isNearMiss: nearMiss,
                    winningSymbol: centerRow[0],
                    baseMultiplier: 0,
                    feverMultiplier: appliedFever,
                    payout: 0);
            }

            SymbolId winner = centerRow[0];
            SymbolConfig config = paytable.GetSymbol(winner);
            int baseMult = config != null ? config.ThreeOfAKindMultiplier : 1;
            int totalPayout = betAmount * baseMult * appliedFever;
            bool isJackpot = winner == SymbolId.Seven;

            return new SpinOutcome(
                centerRow,
                isWin: true,
                isJackpot: isJackpot,
                isNearMiss: false,
                winningSymbol: winner,
                baseMultiplier: baseMult,
                feverMultiplier: appliedFever,
                payout: totalPayout);
        }
    }
}
