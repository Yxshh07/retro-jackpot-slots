using System;
using UnityEngine;
using UnityEngine.UI;

namespace RetroJackpotSlots.UI
{
    public class PaytableModalView : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Button closeButton;

        private bool listenersBound;
        private bool isShowing;

        public event Action OnClosed;

        private void Awake()
        {
            EnsureListenersBound();
            if (!isShowing)
                Hide();
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        private void Update()
        {
            if (isShowing && Input.GetKeyDown(KeyCode.Escape))
                Hide();
        }

        public void Configure(GameObject root, Button close)
        {
            UnbindListeners();
            rootPanel = root;
            closeButton = close;
            EnsureListenersBound();
            Hide();
        }

        public void Show()
        {
            isShowing = true;
            if (rootPanel != null)
                rootPanel.SetActive(true);
            EnsureListenersBound();
        }

        public void Hide()
        {
            bool wasShowing = isShowing;
            isShowing = false;

            if (rootPanel != null)
                rootPanel.SetActive(false);

            if (wasShowing)
                OnClosed?.Invoke();
        }

        private void EnsureListenersBound()
        {
            if (listenersBound)
                return;

            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);

            listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!listenersBound)
                return;

            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);

            listenersBound = false;
        }
    }
}
