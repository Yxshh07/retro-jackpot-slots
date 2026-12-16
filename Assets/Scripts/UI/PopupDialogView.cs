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
        private bool listenersBound;
        private bool isShowing;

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
            if (!isShowing)
                return;

            if (Input.GetKeyDown(KeyCode.Y))
                HandleYes();
            else if (Input.GetKeyDown(KeyCode.N) || Input.GetKeyDown(KeyCode.Escape))
                HandleNo();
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
            EnsureListenersBound();
            Hide();
        }

        public void Show(string title, string body, Action yesCallback, Action noCallback)
        {
            onYes = yesCallback;
            onNo = noCallback;
            // Set isShowing before SetActive(true) in case rootPanel shares this GameObject and triggers Awake.
            isShowing = true;

            if (titleText != null)
                titleText.text = title;

            if (bodyText != null)
                bodyText.text = body;

            if (rootPanel != null)
                rootPanel.SetActive(true);

            EnsureListenersBound();
        }

        public void Hide()
        {
            isShowing = false;
            onYes = null;
            onNo = null;

            if (rootPanel != null)
                rootPanel.SetActive(false);
        }

        private void EnsureListenersBound()
        {
            if (listenersBound)
                return;

            if (yesButton != null)
                yesButton.onClick.AddListener(HandleYes);
            if (noButton != null)
                noButton.onClick.AddListener(HandleNo);
            if (closeButton != null)
                closeButton.onClick.AddListener(HandleNo);

            listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!listenersBound)
                return;

            if (yesButton != null)
                yesButton.onClick.RemoveListener(HandleYes);
            if (noButton != null)
                noButton.onClick.RemoveListener(HandleNo);
            if (closeButton != null)
                closeButton.onClick.RemoveListener(HandleNo);

            listenersBound = false;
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
