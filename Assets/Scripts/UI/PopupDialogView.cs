using System;
using UnityEngine;
using UnityEngine.UI;

namespace RetroJackpotSlots.UI
{
    public class PopupDialogView : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;
        [SerializeField] private Button closeButton;

        private Action onYes;
        private Action onNo;

        private void Awake()
        {
            BindListeners();
            Hide();
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        public void Configure(
            GameObject root,
            Text title,
            Text body,
            Button yes,
            Button no,
            Button close)
        {
            UnbindListeners();
            rootPanel = root;
            titleText = title;
            bodyText = body;
            yesButton = yes;
            noButton = no;
            closeButton = close;
            BindListeners();
            Hide();
        }

        public void Show(string title, string body, Action yesCallback, Action noCallback)
        {
            onYes = yesCallback;
            onNo = noCallback;

            if (titleText != null)
                titleText.text = title;

            if (bodyText != null)
                bodyText.text = body;

            if (rootPanel != null)
                rootPanel.SetActive(true);
        }

        public void Hide()
        {
            onYes = null;
            onNo = null;

            if (rootPanel != null)
                rootPanel.SetActive(false);
        }

        private void BindListeners()
        {
            if (yesButton != null)
                yesButton.onClick.AddListener(HandleYes);
            if (noButton != null)
                noButton.onClick.AddListener(HandleNo);
            if (closeButton != null)
                closeButton.onClick.AddListener(HandleNo);
        }

        private void UnbindListeners()
        {
            if (yesButton != null)
                yesButton.onClick.RemoveListener(HandleYes);
            if (noButton != null)
                noButton.onClick.RemoveListener(HandleNo);
            if (closeButton != null)
                closeButton.onClick.RemoveListener(HandleNo);
        }

        private void HandleYes()
        {
            Action callback = onYes;
            Hide();
            callback?.Invoke();
        }

        private void HandleNo()
        {
            Action callback = onNo;
            Hide();
            callback?.Invoke();
        }
    }
}
