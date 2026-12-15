using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 확인/안내 팝업 (펫 교체 확인 팝업, 안내 팝업에 공용). 전체 틀(Frame)과 버튼 이미지는 Inspector에서 교체.
    /// 취소 문구를 비우면 확인 버튼만 보인다.
    /// </summary>
    public class FarmDialog : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TMP_Text confirmLabel;
        [SerializeField] private Button cancelButton;
        [SerializeField] private TMP_Text cancelLabel;

        private Action onConfirm, onCancel;
        public bool IsOpen => gameObject.activeSelf;
        public string Message => messageText != null ? messageText.text : "";

        private void Awake()
        {
            confirmButton.onClick.AddListener(() => Close(true));
            if (cancelButton != null) cancelButton.onClick.AddListener(() => Close(false));
        }

        public void Show(string title, string message, string confirm, string cancel, Action confirmed, Action cancelled = null)
        {
            if (titleText != null) titleText.text = title;
            if (messageText != null) messageText.text = message;
            if (confirmLabel != null) confirmLabel.text = confirm;
            bool hasCancel = !string.IsNullOrEmpty(cancel);
            if (cancelButton != null) cancelButton.gameObject.SetActive(hasCancel);
            if (cancelLabel != null && hasCancel) cancelLabel.text = cancel;
            onConfirm = confirmed;
            onCancel = cancelled;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Close(bool confirmed)
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            var a = confirmed ? onConfirm : onCancel;
            onConfirm = onCancel = null;
            a?.Invoke();
        }
    }
}
