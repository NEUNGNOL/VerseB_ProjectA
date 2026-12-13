using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Knowledge
{
    /// <summary>
    /// 레스토랑 개발용 테스트 어댑터. 지식 팩토리를 거치지 않고 Inspector에서 해금 상태를 정한다.
    /// 실제 연결에서는 같은 인터페이스의 FeatureUnlockService로 바꾼다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Knowledge/Mock Race Knowledge", fileName = "MockRaceKnowledge")]
    public class MockRaceKnowledge : ScriptableObject, IRaceKnowledgeQuery
    {
        [Serializable]
        public class Entry
        {
            public string raceId;
            [Tooltip("몇 단계까지 해금한 것으로 칠지 (0 = 없음)")]
            [Range(0, 5)] public int unlockedStages;
            public List<string> dislikedIngredientIds = new List<string>();
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public event Action<string> KnowledgeChanged;

        public bool IsStageUnlocked(string raceId, int stageNumber)
        {
            var e = entries.Find(x => x.raceId == raceId);
            return e != null && stageNumber >= 1 && stageNumber <= e.unlockedStages;
        }

        public bool CanShowRaceInfo(string raceId) => IsStageUnlocked(raceId, 1);
        public bool CanShowDislikedIngredients(string raceId) => IsStageUnlocked(raceId, 3);
        public IReadOnlyList<string> GetDislikedIngredientIds(string raceId) =>
            CanShowDislikedIngredients(raceId) ? entries.Find(x => x.raceId == raceId).dislikedIngredientIds : (IReadOnlyList<string>)Array.Empty<string>();

        /// <summary>테스트 코드에서 해금 단계를 바꾼다.</summary>
        public void SetUnlockedStages(string raceId, int count)
        {
            var e = entries.Find(x => x.raceId == raceId);
            if (e == null) entries.Add(e = new Entry { raceId = raceId });
            e.unlockedStages = Mathf.Clamp(count, 0, 5);
            KnowledgeChanged?.Invoke(raceId);
        }
    }
}
