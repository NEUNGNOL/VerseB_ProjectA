using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Knowledge
{
    /// <summary>오른쪽 페이지 윗부분. 일러스트 포함형과 미포함형이 같은 스크립트를 쓰고, 미포함형은 일러스트 칸을 비워 둔다.</summary>
    public class DetailLayoutView : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;

        [Header("일러스트 (미포함형은 비워 둔다)")]
        [SerializeField] private Image illustration;
        [SerializeField] private Button illustrationButton;
        [SerializeField] private GameObject illustrationLock;

        [Header("문구")]
        [Tooltip("해금 전 본문 자리. {0}=간단한 설명")]
        [TextArea(2, 4)] [SerializeField] private string lockedFormat = "{0}\n해금하면 자세한 내용을 볼 수 있어요.";

        private bool captured;

        public string Description => descriptionText.text;
        public Image Illustration => illustration;
        public event Action IllustrationClicked;

        public void Bind(KnowledgeStageMaster stage, bool unlocked)
        {
            if (!captured)
            {
                captured = true;
                if (illustrationButton != null) illustrationButton.onClick.AddListener(() => IllustrationClicked?.Invoke());
            }
            titleText.text = stage.DisplayName;
            descriptionText.text = unlocked ? stage.DetailDescription : string.Format(lockedFormat, stage.Description);
            if (illustration == null) return;
            illustration.sprite = unlocked ? stage.IllustrationSprite : null;
            illustration.enabled = unlocked && stage.IllustrationSprite != null;
            illustrationButton.interactable = illustration.enabled;
            illustrationLock.SetActive(!unlocked);
        }
    }
}
