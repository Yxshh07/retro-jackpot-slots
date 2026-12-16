using System;

namespace RetroJackpotSlots.Bonus
{
    public sealed class FeverMeter
    {
        public const int MaxCharge = 3;
        public const int FeverPayoutMultiplier = 2;

        public int CurrentCharge { get; private set; }
        public bool IsFeverActive { get; private set; }

        public int ActiveMultiplier => IsFeverActive ? FeverPayoutMultiplier : 1;

        public event Action OnStateChanged;

        public void RegisterSpinResult(bool wasWin, bool consumedFever)
        {
            if (consumedFever)
            {
                IsFeverActive = false;
                CurrentCharge = wasWin ? 1 : 0;
                OnStateChanged?.Invoke();
                return;
            }

            if (wasWin)
            {
                CurrentCharge = Math.Min(MaxCharge, CurrentCharge + 1);
                if (CurrentCharge >= MaxCharge)
                    IsFeverActive = true;
            }
            else if (CurrentCharge > 0)
            {
                // Decay slowly by 1 step on a miss rather than resetting immediately.
                CurrentCharge--;
            }

            OnStateChanged?.Invoke();
        }

        public void Reset()
        {
            CurrentCharge = 0;
            IsFeverActive = false;
            OnStateChanged?.Invoke();
        }
    }
}
