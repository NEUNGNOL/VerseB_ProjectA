using System;
using ProjectA.Data.Master;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Lobby
{
    /// <summary>캐릭터 선택 팝업의 세로형 카드 한 장. 크기·배치는 모두 프리팹에서 정한다.</summary>
    public class CharacterCardView : MonoBehaviour
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image illustrationImage;
        [SerializeField] private TMP_Text nameText;
        [Tooltip("현재 로비 캐릭터일 때만 켜지는 강조 테두리")]
        [SerializeField] private GameObject selectionBorder;
        [Tooltip("현재 로비 캐릭터일 때만 켜지는 표시")]
        [SerializeField] private GameObject currentBadge;
        [Tooltip("캐릭터에 카드 이미지가 없을 때 쓰는 이미지")]
        [SerializeField] private Sprite placeholderSprite;

        private Action<string> onClick;

        public string CharacterId { get; private set; }

        public void Bind(CharacterData data, bool isCurrent, Action<string> clicked)
        {
            CharacterId = data.Id;
            onClick = clicked;
            nameText.text = data.DisplayName;
            illustrationImage.sprite = data.CardSprite != null ? data.CardSprite : placeholderSprite;
            illustrationImage.enabled = illustrationImage.sprite != null;
            if (data.CardBackgroundSprite != null) backgroundImage.sprite = data.CardBackgroundSprite;
            selectionBorder.SetActive(isCurrent);
            currentBadge.SetActive(isCurrent);
        }

        /// <summary>Button.onClick(프리팹)에 연결된다. 목록을 드래그하면 호출되지 않는다.</summary>
        public void OnClick() => onClick?.Invoke(CharacterId);
    }
}
