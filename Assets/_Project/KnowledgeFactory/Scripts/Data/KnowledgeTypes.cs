using System;
using UnityEngine;

namespace ProjectA.Knowledge
{
    // 값은 에셋에 숫자로 저장되므로 새 종류는 항상 맨 뒤에 추가한다.
    public enum RewardType { Seed = 0, Illustration = 1, GachaTicket = 2 }

    public enum FeatureType { RestaurantRaceInfo = 0, RestaurantDislikedIngredientGuide = 1, LobbyCharacterPlacement = 2, RestaurantPreferredIngredientGuide = 3 }

    public enum KnowledgeSlotState { Locked, Available, UnlockedUnclaimed, UnlockedClaimed }

    /// <summary>지식 단계를 해금하고 "보상 획득"을 눌렀을 때 받는 아이템 하나.</summary>
    [Serializable]
    public class KnowledgeRewardData
    {
        public RewardType rewardType;
        [Tooltip("인벤토리에 저장되는 아이템 ID.\n씨앗: SeedData ID (seed_tomato)\n가챠 티켓: ticket_gacha\n일러스트: 이 단계의 Illustration Id와 같게")]
        public string rewardId;
        [Min(1)] public int quantity = 1;
    }

    /// <summary>지식 단계를 해금하는 순간 열리는 기능 하나.</summary>
    [Serializable]
    public class FeatureUnlockData
    {
        public FeatureType featureType;
        [Tooltip("기능이 적용되는 종족 ID (race_human)")]
        public string targetId;
    }

    /// <summary>보상 종류별 공통 이름·아이콘.</summary>
    [Serializable]
    public class RewardTypeInfo
    {
        public RewardType rewardType;
        public string displayName;
        [Tooltip("씨앗은 SeedData에 아이콘이 있으면 그것이 우선한다")]
        public Sprite icon;
    }
}
