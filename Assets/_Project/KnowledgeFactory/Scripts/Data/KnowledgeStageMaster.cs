using System.Collections.Generic;
using ProjectA.Data.Master;
using UnityEngine;

namespace ProjectA.Knowledge
{
    /// <summary>
    /// 종족 지식 한 단계. ID·제목(Display Name)·간단한 설명(Description)은 공통 베이스(MasterDataEntry)에 있다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Knowledge/Stage", fileName = "know_")]
    public class KnowledgeStageMaster : MasterDataEntry
    {
        [SerializeField] private string raceId;
        [Tooltip("1부터. 앞 번호를 해금해야 다음 번호를 해금할 수 있다")]
        [Min(1)] [SerializeField] private int stageNumber = 1;
        [Tooltip("해금한 뒤 오른쪽 페이지에 나오는 본문")]
        [TextArea(4, 10)] [SerializeField] private string detailDescription;

        [Header("해금")]
        [Min(0)] [SerializeField] private int unlockCoinCost;
        [Tooltip("해금하는 순간 열리는 기능")]
        [SerializeField] private List<FeatureUnlockData> featureUnlocks = new List<FeatureUnlockData>();

        [Header("보상 (비우면 보상 없는 단계)")]
        [Tooltip("Illustration 보상이 있으면 오른쪽 페이지가 자동으로 일러스트 포함형이 된다")]
        [SerializeField] private List<KnowledgeRewardData> rewards = new List<KnowledgeRewardData>();

        [Header("이미지 (비우면 프리팹의 기본 이미지)")]
        [SerializeField] private Sprite stageIcon;
        [SerializeField] private Sprite slotBackgroundSprite;
        [SerializeField] private string illustrationId;
        [SerializeField] private Sprite illustrationSprite;

        public string RaceId => raceId;
        public int StageNumber => stageNumber;
        public string DetailDescription => detailDescription;
        public int UnlockCoinCost => unlockCoinCost;
        public IReadOnlyList<FeatureUnlockData> FeatureUnlocks => featureUnlocks;
        public IReadOnlyList<KnowledgeRewardData> Rewards => rewards;
        public Sprite StageIcon => stageIcon;
        public Sprite SlotBackgroundSprite => slotBackgroundSprite;
        public string IllustrationId => illustrationId;
        public Sprite IllustrationSprite => illustrationSprite;

        public bool HasRewards => rewards.Count > 0;
        public bool HasIllustration => rewards.Exists(r => r.rewardType == RewardType.Illustration);

#if UNITY_EDITOR
        /// <summary>에디터 도구·테스트에서 초기값을 채울 때만 사용한다.</summary>
        public void EditorSetup(string newRaceId, int number, string detail, int cost, List<KnowledgeRewardData> newRewards,
            List<FeatureUnlockData> features, Sprite icon = null, Sprite illustration = null)
        {
            raceId = newRaceId; stageNumber = number; detailDescription = detail; unlockCoinCost = cost;
            rewards = newRewards; featureUnlocks = features; stageIcon = icon; illustrationSprite = illustration;
            var r = rewards.Find(x => x.rewardType == RewardType.Illustration);
            illustrationId = r != null ? r.rewardId : "";
        }
#endif
    }
}
