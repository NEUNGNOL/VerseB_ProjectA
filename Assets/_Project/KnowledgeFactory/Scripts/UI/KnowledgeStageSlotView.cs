using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Knowledge
{
    /// <summary>왼쪽 페이지의 지식 단계 한 줄 (KnowledgeStageSlot 프리팹).</summary>
    public class KnowledgeStageSlotView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text statusText;
        [Tooltip("비우면 종족 아이콘을 쓴다")]
        [SerializeField] private Image icon;

        [Header("상태별로 켜지는 것")]
        [SerializeField] private GameObject selectedBorder;
        [SerializeField] private GameObject lockedOverlay;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject costRoot;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private GameObject rewardMark;
        [SerializeField] private GameObject completeMark;

        [Header("문구")]
        [SerializeField] private string lockedLabel = "이전 단계 해금 필요";
        [SerializeField] private string availableLabel = "클릭해서 해금";
        [SerializeField] private string unclaimedLabel = "보상 수령 가능";
        [SerializeField] private string claimedLabel = "해금 완료";

        private Sprite defaultBackground;
        private bool captured;

        public string KnowledgeId { get; private set; }
        public KnowledgeSlotState State { get; private set; }
        public event Action<string> Clicked;

        private void Capture()
        {
            if (captured) return;
            captured = true;
            defaultBackground = background.sprite;
            button.onClick.AddListener(() => Clicked?.Invoke(KnowledgeId));
        }

        public void Bind(KnowledgeStageMaster stage, RaceMaster race, KnowledgeSlotState state, bool selected)
        {
            Capture();
            KnowledgeId = stage.Id;
            State = state;
            background.sprite = stage.SlotBackgroundSprite != null ? stage.SlotBackgroundSprite : defaultBackground;
            numberText.text = stage.StageNumber.ToString();
            titleText.text = stage.DisplayName;
            descriptionText.text = stage.Description;
            icon.sprite = stage.StageIcon != null ? stage.StageIcon : race.RaceIcon;
            costText.text = stage.UnlockCoinCost.ToString("N0");

            selectedBorder.SetActive(selected);
            lockedOverlay.SetActive(state == KnowledgeSlotState.Locked);
            lockIcon.SetActive(state == KnowledgeSlotState.Locked);
            costRoot.SetActive(state == KnowledgeSlotState.Available);
            rewardMark.SetActive(state == KnowledgeSlotState.UnlockedUnclaimed);
            completeMark.SetActive(state == KnowledgeSlotState.UnlockedClaimed);
            statusText.text = state == KnowledgeSlotState.Locked ? lockedLabel
                : state == KnowledgeSlotState.Available ? availableLabel
                : state == KnowledgeSlotState.UnlockedUnclaimed ? unclaimedLabel
                : claimedLabel;
        }
    }
}
