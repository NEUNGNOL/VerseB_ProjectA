using System;
using TMPro;
using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>제목/본문/버튼 2개짜리 범용 팝업(확인·오류 안내).</summary>
    public class ModalPopup : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private GameObject primaryButton;
        [SerializeField] private TMP_Text primaryLabel;
        [SerializeField] private GameObject secondaryButton;
        [SerializeField] private TMP_Text secondaryLabel;

        private Action onPrimary, onSecondary;

        public bool IsOpen => root != null && root.activeSelf;

        public void Initialize() => root.SetActive(false);

        /// <summary>secondaryText가 null이면 버튼 하나만 표시한다.</summary>
        public void Show(string title, string message, string primaryText, Action primary,
            string secondaryText = null, Action secondary = null)
        {
            titleText.text = title;
            messageText.text = message;
            primaryLabel.text = primaryText;
            onPrimary = primary;
            onSecondary = secondary;
            bool hasSecondary = !string.IsNullOrEmpty(secondaryText);
            secondaryButton.SetActive(hasSecondary);
            if (hasSecondary) secondaryLabel.text = secondaryText;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void Close() => root.SetActive(false);

        /// <summary>Inspector onClick 연결용.</summary>
        public void OnClickPrimary()
        {
            var cb = onPrimary;
            Close();
            cb?.Invoke();
        }

        /// <summary>Inspector onClick 연결용.</summary>
        public void OnClickSecondary()
        {
            var cb = onSecondary;
            Close();
            cb?.Invoke();
        }
    }
}
