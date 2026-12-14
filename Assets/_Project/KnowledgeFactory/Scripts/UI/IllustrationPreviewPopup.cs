using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Knowledge
{
    /// <summary>일러스트 확대 보기. Image의 Preserve Aspect로 원본 비율을 지킨다.</summary>
    public class IllustrationPreviewPopup : MonoBehaviour
    {
        [SerializeField] private Image illustration;
        [SerializeField] private Button closeButton;

        private bool initialized;

        public event Action Closed;

        public void Open(Sprite sprite)
        {
            if (!initialized)
            {
                initialized = true;
                closeButton.onClick.AddListener(Close);
            }
            illustration.sprite = sprite;
            gameObject.SetActive(true);
        }

        public void Close()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }
    }
}
