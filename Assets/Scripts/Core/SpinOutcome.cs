using RetroJackpotSlots.Data;

namespace RetroJackpotSlots.Core
{
    public readonly struct SpinOutcome
    {
        public SymbolId[] CenterSymbols { get; }
        public bool IsWin { get; }
        public bool IsJackpot { get; }
        public bool IsNearMiss { get; }
        public SymbolId WinningSymbol { get; }
        public int BaseMultiplier { get; }
        public int FeverMultiplier { get; }
        public int Payout { get; }

        public SpinOutcome(
            SymbolId[] centerSymbols,
            bool isWin,
            bool isJackpot,
            bool isNearMiss,
            SymbolId winningSymbol,
            int baseMultiplier,
            int feverMultiplier,
            int payout)
        {
            CenterSymbols = centerSymbols;
            IsWin = isWin;
            IsJackpot = isJackpot;
            IsNearMiss = isNearMiss;
            WinningSymbol = winningSymbol;
            BaseMultiplier = baseMultiplier;
            FeverMultiplier = feverMultiplier;
            Payout = payout;
        }
    }
}
