using System.Collections;
using RetroJackpotSlots.Audio;
using RetroJackpotSlots.Bonus;
using RetroJackpotSlots.Data;
using RetroJackpotSlots.Reels;
using RetroJackpotSlots.UI;
using UnityEngine;

namespace RetroJackpotSlots.Core
{
    public class SlotMachineManager : MonoBehaviour
    {
        private enum MachineState
        {
            Idle,
            Spinning,
            BonusPrompt,
            ModalOpen
        }

        private const string CreditsPrefKey = "RetroJackpot_Credits";

        [Header("Configuration")]
        [SerializeField] private PaytableConfig paytableConfig;

        [Header("Scene References")]
        [SerializeField] private ReelColumn[] reels = new ReelColumn[3];
        [SerializeField] private LeverController leverController;
        [SerializeField] private SlotHudView hudView;
        [SerializeField] private PopupDialogView popupView;
        [SerializeField] private PaytableModalView paytableModal;
        [SerializeField] private AudioManager audioManager;

        [Header("Timing")]
        [SerializeField] private float firstReelStopDelay = 0.72f;
        [SerializeField] private float reelStopInterval = 0.44f;
        [SerializeField] private float nearMissExtraDelay = 0.45f;

        private IRngProvider rng;
        private PayoutEvaluator evaluator;
        private FeverMeter feverMeter;
        private BonusGambleController bonusController;

        private MachineState machineState = MachineState.Idle;
        private int credits;
        private int betIndex;
        private int lastWin;
        private int reelsRemainingToStop;
        private SpinOutcome pendingOutcome;

        private static readonly Color NeutralStatusColor = new Color(0.92f, 0.94f, 1f, 1f);
        private static readonly Color WinStatusColor = new Color(1f, 0.84f, 0.22f, 1f);
        private static readonly Color AlertStatusColor = new Color(1f, 0.45f, 0.42f, 1f);

        private void Awake()
        {
            rng = new SystemRngProvider();
            feverMeter = new FeverMeter();
            bonusController = new BonusGambleController(rng);

            if (paytableConfig != null)
            {
                evaluator = new PayoutEvaluator(paytableConfig);
                credits = PlayerPrefs.GetInt(CreditsPrefKey, paytableConfig.StartingCredits);
            }
        }

        private void Start()
        {
            InitializeSubsystems();
            RefreshUi();
            hudView?.SetStatus("PULL LEVER OR PRESS SPIN", NeutralStatusColor);
        }

        private void OnDestroy()
        {
            UnbindEvents();
        }

        private void Update()
        {
            if (machineState == MachineState.Idle &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            {
                TryStartSpin();
            }
        }

        public void Configure(
            PaytableConfig config,
            ReelColumn[] reelColumns,
            LeverController lever,
            SlotHudView hud,
            PopupDialogView popup,
            PaytableModalView paytable,
            AudioManager audio)
        {
            UnbindEvents();
            paytableConfig = config;
            reels = reelColumns;
            leverController = lever;
            hudView = hud;
            popupView = popup;
            paytableModal = paytable;
            audioManager = audio;

            if (rng == null)
                rng = new SystemRngProvider();
            if (feverMeter == null)
                feverMeter = new FeverMeter();
            if (bonusController == null)
                bonusController = new BonusGambleController(rng);

            if (paytableConfig != null)
            {
                evaluator = new PayoutEvaluator(paytableConfig);
                credits = PlayerPrefs.GetInt(CreditsPrefKey, paytableConfig.StartingCredits);
            }

            InitializeSubsystems();
            RefreshUi();
        }

        private void InitializeSubsystems()
        {
            if (paytableConfig == null || evaluator == null)
                return;

            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] == null)
                    continue;

                reels[i].Initialize(paytableConfig, rng);
                reels[i].OnCellStepped += HandleReelTick;
                reels[i].OnReelStopped += HandleSingleReelStopped;
            }

            if (leverController != null)
                leverController.OnLeverPulled += TryStartSpin;

            if (hudView != null)
            {
                hudView.OnSpinClicked += TryStartSpin;
                hudView.OnDecreaseBetClicked += DecreaseBet;
                hudView.OnIncreaseBetClicked += IncreaseBet;
                hudView.OnPaytableClicked += OpenPaytable;
                hudView.OnMuteClicked += ToggleMute;
                hudView.UpdateMuteLabel(audioManager != null && audioManager.IsMuted);
            }

            if (paytableModal != null)
                paytableModal.OnClosed += HandlePaytableClosed;

            feverMeter.OnStateChanged += HandleFeverChanged;
        }

        private void UnbindEvents()
        {
            if (reels != null)
            {
                for (int i = 0; i < reels.Length; i++)
                {
                    if (reels[i] == null)
                        continue;

                    reels[i].OnCellStepped -= HandleReelTick;
                    reels[i].OnReelStopped -= HandleSingleReelStopped;
                }
            }

            if (leverController != null)
                leverController.OnLeverPulled -= TryStartSpin;

            if (hudView != null)
            {
                hudView.OnSpinClicked -= TryStartSpin;
                hudView.OnDecreaseBetClicked -= DecreaseBet;
                hudView.OnIncreaseBetClicked -= IncreaseBet;
                hudView.OnPaytableClicked -= OpenPaytable;
                hudView.OnMuteClicked -= ToggleMute;
            }

            if (paytableModal != null)
                paytableModal.OnClosed -= HandlePaytableClosed;

            if (feverMeter != null)
                feverMeter.OnStateChanged -= HandleFeverChanged;
        }

        private int CurrentBet
        {
            get
            {
                if (paytableConfig == null || paytableConfig.BetSteps == null || paytableConfig.BetSteps.Count == 0)
                    return 10;

                int clamped = Mathf.Clamp(betIndex, 0, paytableConfig.BetSteps.Count - 1);
                return paytableConfig.BetSteps[clamped];
            }
        }

        public void TryStartSpin()
        {
            if (machineState != MachineState.Idle || paytableConfig == null)
                return;

            int bet = CurrentBet;
            if (credits < bet)
            {
                int minBet = paytableConfig.BetSteps[0];
                if (credits >= minBet)
                {
                    // Drop to the highest affordable bet automatically if player lowered credits.
                    betIndex = 0;
                    RefreshUi();
                    hudView?.SetStatus("BET ADJUSTED TO BALANCE", AlertStatusColor);
                    return;
                }

                PromptCreditRefill();
                return;
            }

            machineState = MachineState.Spinning;
            credits -= bet;
            lastWin = 0;
            SaveCredits();

            bool feverApplied = feverMeter.IsFeverActive;
            SymbolId[] targetRow = new SymbolId[3];
            for (int i = 0; i < 3; i++)
                targetRow[i] = paytableConfig.PickWeightedSymbol(rng);

            pendingOutcome = evaluator.Evaluate(targetRow, bet, feverMeter.ActiveMultiplier);

            audioManager?.PlayLeverPull();
            leverController?.PlayPullAnimation();
            leverController?.SetInteractable(false);
            hudView?.SetPaylineActive(false);
            hudView?.SetStatus(feverApplied ? "FEVER 2X SPIN!" : "GOOD LUCK...", NeutralStatusColor);
            RefreshUi();

            reelsRemainingToStop = reels.Length;
            for (int i = 0; i < reels.Length; i++)
                reels[i]?.StartSpin();

            StartCoroutine(StopReelsSequence(targetRow, pendingOutcome.IsNearMiss, feverApplied));
        }

        private IEnumerator StopReelsSequence(SymbolId[] targets, bool isNearMiss, bool feverApplied)
        {
            yield return new WaitForSeconds(firstReelStopDelay);
            reels[0]?.StopAt(targets[0], extraFillerCells: 3);

            yield return new WaitForSeconds(reelStopInterval);
            reels[1]?.StopAt(targets[1], extraFillerCells: 4);

            float thirdDelay = isNearMiss ? reelStopInterval + nearMissExtraDelay : reelStopInterval;
            if (isNearMiss)
                hudView?.SetStatus("SO CLOSE... COME ON!", WinStatusColor);

            yield return new WaitForSeconds(thirdDelay);
            reels[2]?.StopAt(targets[2], extraFillerCells: isNearMiss ? 7 : 5);

            while (reelsRemainingToStop > 0)
                yield return null;

            ResolveOutcome(feverApplied);
        }

        private void HandleReelTick()
        {
            audioManager?.PlayReelTick();
        }

        private void HandleSingleReelStopped(ReelColumn _)
        {
            reelsRemainingToStop = Mathf.Max(0, reelsRemainingToStop - 1);
            audioManager?.PlayReelStop();
        }

        private void ResolveOutcome(bool feverConsumed)
        {
            feverMeter.RegisterSpinResult(pendingOutcome.IsWin, feverConsumed);

            if (!pendingOutcome.IsWin)
            {
                machineState = MachineState.Idle;
                leverController?.SetInteractable(true);
                hudView?.SetStatus(
                    credits < paytableConfig.BetSteps[0] ? "OUT OF CREDITS - SPIN TO REFILL" : "TRY AGAIN!",
                    NeutralStatusColor);
                RefreshUi();
                return;
            }

            audioManager?.PlayWin(pendingOutcome.IsJackpot);
            hudView?.FlashPayline(1.4f);
            for (int i = 0; i < reels.Length; i++)
                reels[i]?.PlayCenterWinPulse();

            if (pendingOutcome.IsJackpot)
            {
                AwardPayout(pendingOutcome.Payout, $"JACKPOT! +{pendingOutcome.Payout:N0}");
                return;
            }

            // Offer optional Double-or-Nothing bonus on non-jackpot wins.
            if (popupView != null)
            {
                machineState = MachineState.BonusPrompt;
                bonusController.BeginOffer(pendingOutcome.Payout);
                RefreshUi();

                popupView.Show(
                    "DOUBLE OR NOTHING?",
                    $"You won {pendingOutcome.Payout:N0} credits!\n\nRisk it on a 50/50 flip for {pendingOutcome.Payout * 2:N0}?",
                    AcceptDoubleOrNothing,
                    DeclineDoubleOrNothing);
            }
            else
            {
                AwardPayout(pendingOutcome.Payout, $"WINNER! +{pendingOutcome.Payout:N0}");
            }
        }

        private void AcceptDoubleOrNothing()
        {
            bool doubled = bonusController.TryDoubleOrNothing(out int finalPayout);
            audioManager?.PlayBonusOutcome(doubled);

            if (doubled)
                AwardPayout(finalPayout, $"DOUBLED! +{finalPayout:N0}");
            else
                AwardPayout(0, "DOUBLE FAILED - BETTER LUCK NEXT SPIN");
        }

        private void DeclineDoubleOrNothing()
        {
            audioManager?.PlayButtonClick();
            int safePayout = bonusController.CollectWithoutRisk();
            AwardPayout(safePayout, $"COLLECTED +{safePayout:N0}");
        }

        private void AwardPayout(int amount, string message)
        {
            if (amount > 0)
            {
                credits += amount;
                lastWin = amount;
                SaveCredits();
            }

            machineState = MachineState.Idle;
            leverController?.SetInteractable(true);
            hudView?.SetStatus(message, amount > 0 ? WinStatusColor : AlertStatusColor);
            RefreshUi();
        }

        private void PromptCreditRefill()
        {
            if (popupView == null)
            {
                credits += paytableConfig.RefillCreditsAmount;
                SaveCredits();
                RefreshUi();
                return;
            }

            machineState = MachineState.ModalOpen;
            RefreshUi();
            popupView.Show(
                "OUT OF CREDITS",
                $"Need more chips?\nClaim a free +{paytableConfig.RefillCreditsAmount:N0} credit top-up?",
                () =>
                {
                    audioManager?.PlayBonusOutcome(true);
                    credits += paytableConfig.RefillCreditsAmount;
                    SaveCredits();
                    machineState = MachineState.Idle;
                    hudView?.SetStatus("CREDITS REFILLED!", WinStatusColor);
                    RefreshUi();
                },
                () =>
                {
                    audioManager?.PlayButtonClick();
                    machineState = MachineState.Idle;
                    RefreshUi();
                });
        }

        private void DecreaseBet()
        {
            if (machineState != MachineState.Idle)
                return;

            audioManager?.PlayButtonClick();
            betIndex = Mathf.Max(0, betIndex - 1);
            RefreshUi();
        }

        private void IncreaseBet()
        {
            if (machineState != MachineState.Idle || paytableConfig == null)
                return;

            audioManager?.PlayButtonClick();
            betIndex = Mathf.Min(paytableConfig.BetSteps.Count - 1, betIndex + 1);
            RefreshUi();
        }

        private void OpenPaytable()
        {
            if (machineState != MachineState.Idle || paytableModal == null)
                return;

            audioManager?.PlayButtonClick();
            machineState = MachineState.ModalOpen;
            RefreshUi();
            paytableModal.Show();
        }

        private void HandlePaytableClosed()
        {
            audioManager?.PlayButtonClick();
            machineState = MachineState.Idle;
            RefreshUi();
        }

        private void ToggleMute()
        {
            if (audioManager == null)
                return;

            audioManager.ToggleMute();
            audioManager.PlayButtonClick();
            hudView?.UpdateMuteLabel(audioManager.IsMuted);
        }

        private void HandleFeverChanged()
        {
            hudView?.UpdateFever(feverMeter.CurrentCharge, feverMeter.IsFeverActive);
        }

        private void RefreshUi()
        {
            if (hudView == null || paytableConfig == null)
                return;

            bool isIdle = machineState == MachineState.Idle;
            bool canDec = betIndex > 0;
            bool canInc = betIndex < paytableConfig.BetSteps.Count - 1;

            string spinLabel = machineState switch
            {
                MachineState.Idle => "SPIN",
                MachineState.Spinning => "SPINNING...",
                MachineState.BonusPrompt => "CHOOSE",
                _ => "PAUSED"
            };

            hudView.UpdateEconomy(credits, CurrentBet, lastWin);
            hudView.UpdateFever(feverMeter.CurrentCharge, feverMeter.IsFeverActive);
            hudView.SetControlsInteractable(isIdle, canDec, canInc, spinLabel);
            leverController?.SetInteractable(isIdle);
        }

        private void SaveCredits()
        {
            PlayerPrefs.SetInt(CreditsPrefKey, credits);
            PlayerPrefs.Save();
        }
    }
}
