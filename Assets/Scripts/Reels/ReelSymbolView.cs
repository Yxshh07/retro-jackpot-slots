using System.Collections;
using RetroJackpotSlots.Data;
using UnityEngine;
using UnityEngine.UI;

namespace RetroJackpotSlots.Reels
{
    [RequireComponent(typeof(RectTransform))]
    public class ReelSymbolView : MonoBehaviour
    {
        [SerializeField] private Image iconImage;

        private RectTransform rectTransform;
        private Coroutine pulseRoutine;
        private Vector3 baseScale = Vector3.one;

        public SymbolId CurrentSymbol { get; private set; }

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (iconImage == null)
                iconImage = GetComponentInChildren<Image>();
            baseScale = rectTransform.localScale;
        }

        public void Initialize(Image targetImage)
        {
            iconImage = targetImage;
            if (rectTransform == null)
                rectTransform = GetComponent<RectTransform>();
        }

        public void SetSymbol(SymbolId id, Sprite sprite)
        {
            CurrentSymbol = id;
            if (iconImage != null)
            {
                iconImage.sprite = sprite;
                iconImage.color = Color.white;
            }
        }

        public void SetAnchoredY(float y)
        {
            if (rectTransform == null)
                rectTransform = GetComponent<RectTransform>();

            Vector2 pos = rectTransform.anchoredPosition;
            pos.y = y;
            rectTransform.anchoredPosition = pos;
        }

        public void PlayWinPulse(float duration = 1.2f)
        {
            StopWinPulse();
            pulseRoutine = StartCoroutine(WinPulseRoutine(duration));
        }

        public void StopWinPulse()
        {
            if (pulseRoutine != null)
            {
                StopCoroutine(pulseRoutine);
                pulseRoutine = null;
            }

            if (rectTransform != null)
                rectTransform.localScale = baseScale;

            if (iconImage != null)
                iconImage.color = Color.white;
        }

        private IEnumerator WinPulseRoutine(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float wave = 0.5f + 0.5f * Mathf.Sin(elapsed * 14f);
                rectTransform.localScale = baseScale * Mathf.Lerp(1f, 1.14f, wave);
                yield return null;
            }

            rectTransform.localScale = baseScale;
            pulseRoutine = null;
        }
    }
}
