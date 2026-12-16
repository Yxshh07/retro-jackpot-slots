using RetroJackpotSlots.Core;

namespace RetroJackpotSlots.Bonus
{
    public sealed class BonusGambleController
    {
        private readonly IRngProvider rng;

        public BonusGambleController(IRngProvider rngProvider)
        {
            rng = rngProvider;
        }

        public int PendingWinAmount { get; private set; }
        public bool HasPendingOffer => PendingWinAmount > 0;

        public void BeginOffer(int winAmount)
        {
            PendingWinAmount = winAmount;
        }

        public int CollectWithoutRisk()
        {
            int payout = PendingWinAmount;
            PendingWinAmount = 0;
            return payout;
        }

        public bool TryDoubleOrNothing(out int finalPayout)
        {
            // Fair 50/50 double-or-nothing coin flip using the active RNG provider.
            bool won = rng.NextInt(0, 2) == 1;
            finalPayout = won ? PendingWinAmount * 2 : 0;
            PendingWinAmount = 0;
            return won;
        }

        public void Clear()
        {
            PendingWinAmount = 0;
        }
    }
}
