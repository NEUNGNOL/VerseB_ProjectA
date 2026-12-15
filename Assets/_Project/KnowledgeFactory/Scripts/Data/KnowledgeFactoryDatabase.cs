using System.Collections.Generic;
using ProjectA.Data.Master;
using ProjectA.Farm;
using UnityEngine;

namespace ProjectA.Knowledge
{
    /// <summary>지식 팩토리 Master 데이터 모음. 종족 탭은 이 목록 순서대로 나온다.</summary>
    [CreateAssetMenu(menuName = "ProjectA/Knowledge/Database", fileName = "KnowledgeFactoryDatabase")]
    public class KnowledgeFactoryDatabase : ScriptableObject
    {
        [SerializeField] private List<RaceMaster> races = new List<RaceMaster>();
        [Tooltip("보상 종류별 공통 이름·아이콘")]
        [SerializeField] private List<RewardTypeInfo> rewardTypes = new List<RewardTypeInfo>();
        [Tooltip("씨앗 보상의 이름·아이콘을 찾는 기존 씨앗 목록")]
        [SerializeField] private SeedDatabase seedDatabase;

        public IReadOnlyList<RaceMaster> Races => races;
        public SeedDatabase Seeds => seedDatabase;

        public RaceMaster FindRace(string raceId) => races.Find(r => r != null && r.Id == raceId);

        public KnowledgeStageMaster FindStage(string knowledgeId)
        {
            if (string.IsNullOrEmpty(knowledgeId)) return null;
            foreach (var race in races)
            {
                if (race == null) continue;
                foreach (var stage in race.Stages)
                    if (stage != null && stage.Id == knowledgeId) return stage;
            }
            return null;
        }

        public void GetRewardView(KnowledgeRewardData reward, out string displayName, out Sprite icon)
        {
            var info = rewardTypes.Find(x => x.rewardType == reward.rewardType);
            displayName = info != null ? info.displayName : reward.rewardId;
            icon = info != null ? info.icon : null;
            if (reward.rewardType != RewardType.Seed || seedDatabase == null) return;
            var seed = seedDatabase.Find(reward.rewardId);
            if (seed == null) return;
            displayName = seed.DisplayName;
            if (seed.Icon != null) icon = seed.Icon;
        }

        /// <summary>기획 데이터 실수를 찾는다. 문제가 없으면 빈 목록. master를 주면 로비 캐릭터 ID도 확인한다.</summary>
        public List<string> Validate(MasterDatabase master = null)
        {
            var errors = new List<string>();
            var ids = new HashSet<string>();
            foreach (var race in races)
            {
                if (race == null) { errors.Add("Races에 빈 칸이 있어요."); continue; }
                if (string.IsNullOrEmpty(race.Id) || !ids.Add(race.Id)) errors.Add($"{race.name}: 종족 ID가 비었거나 중복이에요.");
                if (master != null)
                    foreach (string id in race.LobbyCharacterIds)
                        if (master.Get<CharacterData>(id) == null) errors.Add($"{race.name}: 로비 캐릭터 '{id}'가 MasterDatabase에 없어요.");

                for (int i = 0; i < race.Stages.Count; i++)
                {
                    var s = race.Stages[i];
                    if (s == null) { errors.Add($"{race.name}: Stages {i}번 칸이 비어 있어요."); continue; }
                    if (string.IsNullOrEmpty(s.Id) || !ids.Add(s.Id)) errors.Add($"{s.name}: 지식 ID가 비었거나 중복이에요.");
                    if (s.RaceId != race.Id) errors.Add($"{s.name}: Race Id가 '{race.Id}'가 아니에요.");
                    if (s.StageNumber != i + 1) errors.Add($"{s.name}: Stage Number가 {i + 1}이어야 해요.");
                    foreach (var f in s.FeatureUnlocks)
                        if (FindRace(f.targetId) == null) errors.Add($"{s.name}: 기능 해금 Target Id '{f.targetId}' 종족이 없어요.");
                    foreach (var r in s.Rewards)
                    {
                        if (string.IsNullOrEmpty(r.rewardId) || r.quantity < 1) errors.Add($"{s.name}: 보상 ID나 수량이 비어 있어요.");
                        if (r.rewardType == RewardType.Seed && seedDatabase != null && seedDatabase.Find(r.rewardId) == null)
                            errors.Add($"{s.name}: 씨앗 '{r.rewardId}'가 SeedDatabase에 없어요.");
                        if (r.rewardType == RewardType.Illustration && r.rewardId != s.IllustrationId)
                            errors.Add($"{s.name}: 일러스트 보상 ID와 Illustration Id가 달라요.");
                    }
                }
            }
            return errors;
        }

#if UNITY_EDITOR
        public void EditorSetup(List<RaceMaster> newRaces, List<RewardTypeInfo> types, SeedDatabase seeds)
        {
            races = newRaces; rewardTypes = types; seedDatabase = seeds;
        }
#endif
    }
}
