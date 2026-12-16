using System;
using UnityEngine;
using UnityEngine.UI;

namespace RetroJackpotSlots.UI
{
    public class PaytableModalView : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Button closeButton;

        public event Action OnClosed;

        private void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
            Hide();
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);
        }

        public void Configure(GameObject root, Button close)
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);

            rootPanel = root;
            closeButton = close;

            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);

            Hide();
        }

        public void Show()
        {
            if (rootPanel != null)
                rootPanel.SetActive(true);
        }

        public void Hide()
        {
            if (rootPanel != null && rootPanel.activeSelf)
            {
                rootPanel.SetActive(false);
                OnClosed?.Invoke();
            }
            else if (rootPanel != null)
            {
                rootPanel.SetActive(false);
            }
        }
    }
}
