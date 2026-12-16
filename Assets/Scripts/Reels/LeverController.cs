using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace RetroJackpotSlots.Reels
{
    public class LeverController : MonoBehaviour
    {
        [SerializeField] private Image leverUpImage;
        [SerializeField] private Image leverDownImage;
        [SerializeField] private Button leverButton;
        [SerializeField] private float pullHoldSeconds = 0.22f;

        private Coroutine pullRoutine;

        public event Action OnLeverPulled;

        private void Awake()
        {
            if (leverButton != null)
                leverButton.onClick.AddListener(HandleClick);

            SetPulledState(false);
        }

        private void OnDestroy()
        {
            if (leverButton != null)
                leverButton.onClick.RemoveListener(HandleClick);
        }

        public void Configure(Image upImage, Image downImage, Button clickTarget)
        {
            if (leverButton != null)
                leverButton.onClick.RemoveListener(HandleClick);

            leverUpImage = upImage;
            leverDownImage = downImage;
            leverButton = clickTarget;

            if (leverButton != null)
                leverButton.onClick.AddListener(HandleClick);

            SetPulledState(false);
        }

        public void SetInteractable(bool interactable)
        {
            if (leverButton != null)
                leverButton.interactable = interactable;
        }

        public void PlayPullAnimation()
        {
            if (pullRoutine != null)
                StopCoroutine(pullRoutine);

            pullRoutine = StartCoroutine(PullRoutine());
        }

        private void HandleClick()
        {
            OnLeverPulled?.Invoke();
        }

        private IEnumerator PullRoutine()
        {
            SetPulledState(true);
            yield return new WaitForSeconds(pullHoldSeconds);
            SetPulledState(false);
            pullRoutine = null;
        }

        private void SetPulledState(bool isPulled)
        {
            if (leverUpImage != null)
                leverUpImage.enabled = !isPulled;

            if (leverDownImage != null)
                leverDownImage.enabled = isPulled;
        }
    }
}
