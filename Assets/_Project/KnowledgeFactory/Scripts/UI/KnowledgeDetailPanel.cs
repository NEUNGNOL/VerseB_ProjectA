using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Knowledge
{
    /// <summary>오른쪽 페이지. 본문 레이아웃 두 가지와, 위치가 고정된 아래쪽 조건·보상 영역을 다룬다.</summary>
    public class KnowledgeDetailPanel : MonoBehaviour
    {
        [Header("본문 레이아웃")]
        [SerializeField] private DetailLayoutView illustrationLayout;
        [SerializeField] private DetailLayoutView textOnlyLayout;

        [Header("해금 조건 (해금 전)")]
        [SerializeField] private GameObject unlockConditionPanel;
        [SerializeField] private TMP_Text unlockConditionText;
        [SerializeField] private Button unlockButton;
        [SerializeField] private TMP_Text unlockButtonText;

        [Header("보상")]
        [SerializeField] private Transform rewardContainer;
        [SerializeField] private RewardSlotView rewardSlotPrefab;
        [SerializeField] private GameObject noRewardText;
        [SerializeField] private Button claimButton;
        [SerializeField] private GameObject claimedMark;

        [Header("문구")]
        [Tooltip("{0}=필요 코인")]
        [SerializeField] private string conditionFormat = "해금 조건: {0} 코인";
        [SerializeField] private string unlockLabel = "해금하기";
        [SerializeField] private string previousRequiredLabel = "이전 단계를 먼저 해금하세요";

        private readonly List<RewardSlotView> slots = new List<RewardSlotView>();
        private bool initialized;

        public DetailLayoutView IllustrationLayout => illustrationLayout;
        public DetailLayoutView TextOnlyLayout => textOnlyLayout;
        public IReadOnlyList<RewardSlotView> RewardSlots => slots;

        public event Action UnlockClicked, ClaimClicked, IllustrationClicked;

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            unlockButton.onClick.AddListener(() => UnlockClicked?.Invoke());
            claimButton.onClick.AddListener(() => ClaimClicked?.Invoke());
            illustrationLayout.IllustrationClicked += () => IllustrationClicked?.Invoke();
        }

        public void Bind(KnowledgeStageMaster stage, KnowledgeSlotState state, KnowledgeFactoryDatabase database)
        {
            Initialize();
            bool unlocked = state == KnowledgeSlotState.UnlockedUnclaimed || state == KnowledgeSlotState.UnlockedClaimed;
            illustrationLayout.gameObject.SetActive(stage.HasIllustration);
            textOnlyLayout.gameObject.SetActive(!stage.HasIllustration);
            (stage.HasIllustration ? illustrationLayout : textOnlyLayout).Bind(stage, unlocked);

            unlockConditionPanel.SetActive(!unlocked);
            unlockConditionText.text = string.Format(conditionFormat, stage.UnlockCoinCost.ToString("N0"));
            unlockButton.gameObject.SetActive(!unlocked);
            unlockButton.interactable = state == KnowledgeSlotState.Available;
            unlockButtonText.text = state == KnowledgeSlotState.Available ? unlockLabel : previousRequiredLabel;

            UIListUtil.Resize(slots, rewardContainer, rewardSlotPrefab, stage.Rewards.Count);
            for (int i = 0; i < stage.Rewards.Count; i++)
            {
                database.GetRewardView(stage.Rewards[i], out _, out var icon);
                slots[i].Bind(stage.Rewards[i], icon, state == KnowledgeSlotState.UnlockedClaimed);
            }
            noRewardText.SetActive(!stage.HasRewards);
            claimButton.gameObject.SetActive(state == KnowledgeSlotState.UnlockedUnclaimed);
            claimedMark.SetActive(stage.HasRewards && state == KnowledgeSlotState.UnlockedClaimed);
        }
    }
}
