using System;
using System.Collections;
using RetroJackpotSlots.Bonus;
using UnityEngine;
using UnityEngine.UI;

namespace RetroJackpotSlots.UI
{
    public class SlotHudView : MonoBehaviour
    {
        [Header("Readouts")]
        [SerializeField] private Text creditsText;
        [SerializeField] private Text betText;
        [SerializeField] private Text winText;
        [SerializeField] private Text statusText;
        [SerializeField] private Text feverText;
        [SerializeField] private Image[] feverPips = new Image[3];
        [SerializeField] private Image paylineHighlight;

        [Header("Controls")]
        [SerializeField] private Button decreaseBetButton;
        [SerializeField] private Button increaseBetButton;
        [SerializeField] private Button spinButton;
        [SerializeField] private Text spinButtonLabel;
        [SerializeField] private Button paytableButton;
        [SerializeField] private Button muteButton;
        [SerializeField] private Text muteButtonLabel;

        private Coroutine paylineFlashRoutine;

        public event Action OnSpinClicked;
        public event Action OnDecreaseBetClicked;
        public event Action OnIncreaseBetClicked;
        public event Action OnPaytableClicked;
        public event Action OnMuteClicked;

        private void Awake()
        {
            BindListeners();
            SetPaylineActive(false);
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        public void Configure(
            Text credits,
            Text bet,
            Text win,
            Text status,
            Text fever,
            Image[] pips,
            Image payline,
            Button decBet,
            Button incBet,
            Button spin,
            Text spinLabel,
            Button paytable,
            Button mute,
            Text muteLabel)
        {
            UnbindListeners();

            creditsText = credits;
            betText = bet;
            winText = win;
            statusText = status;
            feverText = fever;
            feverPips = pips;
            paylineHighlight = payline;
            decreaseBetButton = decBet;
            increaseBetButton = incBet;
            spinButton = spin;
            spinButtonLabel = spinLabel;
            paytableButton = paytable;
            muteButton = mute;
            muteButtonLabel = muteLabel;

            BindListeners();
            SetPaylineActive(false);
        }

        public void UpdateEconomy(int credits, int bet, int lastWin)
        {
            if (creditsText != null)
                creditsText.text = $"CREDITS\n{credits:N0}";

            if (betText != null)
                betText.text = $"BET\n{bet:N0}";

            if (winText != null)
                winText.text = $"LAST WIN\n{lastWin:N0}";
        }

        public void SetStatus(string message, Color color)
        {
            if (statusText == null)
                return;

            statusText.text = message;
            statusText.color = color;
        }

        public void UpdateFever(int charge, bool isFeverActive)
        {
            if (feverPips != null)
            {
                for (int i = 0; i < feverPips.Length; i++)
                {
                    if (feverPips[i] == null)
                        continue;

                    if (isFeverActive)
                        feverPips[i].color = new Color(1f, 0.78f, 0.16f, 1f);
                    else if (i < charge)
                        feverPips[i].color = new Color(0.95f, 0.45f, 0.15f, 1f);
                    else
                        feverPips[i].color = new Color(0.25f, 0.22f, 0.42f, 0.85f);
                }
            }

            if (feverText != null)
            {
                feverText.text = isFeverActive
                    ? "FEVER 2X ACTIVE!"
                    : $"STREAK {charge}/{FeverMeter.MaxCharge}";
                feverText.color = isFeverActive
                    ? new Color(1f, 0.84f, 0.2f, 1f)
                    : new Color(0.84f, 0.86f, 0.98f, 1f);
            }
        }

        public void SetControlsInteractable(bool canSpin, bool canDecreaseBet, bool canIncreaseBet, string spinText = null)
        {
            if (spinButton != null)
                spinButton.interactable = canSpin;

            if (spinButtonLabel != null)
                spinButtonLabel.text = string.IsNullOrEmpty(spinText) ? (canSpin ? "SPIN" : "SPINNING...") : spinText;

            if (decreaseBetButton != null)
                decreaseBetButton.interactable = canSpin && canDecreaseBet;

            if (increaseBetButton != null)
                increaseBetButton.interactable = canSpin && canIncreaseBet;

            if (paytableButton != null)
                paytableButton.interactable = canSpin;
        }

        public void UpdateMuteLabel(bool isMuted)
        {
            if (muteButtonLabel != null)
                muteButtonLabel.text = isMuted ? "SFX: OFF" : "SFX: ON";
        }

        public void FlashPayline(float duration = 1.2f)
        {
            if (paylineHighlight == null)
                return;

            if (paylineFlashRoutine != null)
                StopCoroutine(paylineFlashRoutine);

            paylineFlashRoutine = StartCoroutine(FlashPaylineRoutine(duration));
        }

        public void SetPaylineActive(bool active)
        {
            if (paylineHighlight != null)
                paylineHighlight.enabled = active;
        }

        private IEnumerator FlashPaylineRoutine(float duration)
        {
            paylineHighlight.enabled = true;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(0.25f, 0.95f, 0.5f + 0.5f * Mathf.Sin(elapsed * 16f));
                paylineHighlight.color = new Color(1f, 0.82f, 0.18f, alpha);
                yield return null;
            }

            paylineHighlight.enabled = false;
            paylineFlashRoutine = null;
        }

        private void BindListeners()
        {
            if (spinButton != null)
                spinButton.onClick.AddListener(() => OnSpinClicked?.Invoke());
            if (decreaseBetButton != null)
                decreaseBetButton.onClick.AddListener(() => OnDecreaseBetClicked?.Invoke());
            if (increaseBetButton != null)
                increaseBetButton.onClick.AddListener(() => OnIncreaseBetClicked?.Invoke());
            if (paytableButton != null)
                paytableButton.onClick.AddListener(() => OnPaytableClicked?.Invoke());
            if (muteButton != null)
                muteButton.onClick.AddListener(() => OnMuteClicked?.Invoke());
        }

        private void UnbindListeners()
        {
            if (spinButton != null)
                spinButton.onClick.RemoveAllListeners();
            if (decreaseBetButton != null)
                decreaseBetButton.onClick.RemoveAllListeners();
            if (increaseBetButton != null)
                increaseBetButton.onClick.RemoveAllListeners();
            if (paytableButton != null)
                paytableButton.onClick.RemoveAllListeners();
            if (muteButton != null)
                muteButton.onClick.RemoveAllListeners();
        }
    }
}
