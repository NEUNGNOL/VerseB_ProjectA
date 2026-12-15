using System;
using System.Collections.Generic;
using ProjectA.Data.Save;
using ProjectA.Save;

namespace ProjectA.Knowledge
{
    /// <summary>
    /// 지식 해금으로 열리는 기능을 다룬다. 어떤 단계가 무엇을 여는지는 Master 데이터(Feature Unlocks)만 본다.
    /// 레스토랑 기능은 해금 상태에서 계산하고, 로비 캐릭터는 공통 저장의 보유 목록에 넣는다.
    /// </summary>
    public class FeatureUnlockService : IRaceKnowledgeQuery
    {
        private readonly KnowledgeFactoryDatabase database;
        private readonly KnowledgeSaveAdapter save;

        public event Action<string> KnowledgeChanged;

        public FeatureUnlockService(KnowledgeFactoryDatabase database, KnowledgeSaveAdapter save)
        {
            this.database = database;
            this.save = save;
        }

        /// <summary>다른 씬(레스토랑 등)에서 조회만 할 때 쓰는 생성자.</summary>
        public FeatureUnlockService(KnowledgeFactoryDatabase database, SaveService save)
            : this(database, new KnowledgeSaveAdapter(save)) { }

        public bool IsStageUnlocked(string raceId, int stageNumber)
        {
            var race = database.FindRace(raceId);
            if (race == null) return false;
            foreach (var s in race.Stages)
                if (s != null && s.StageNumber == stageNumber) return IsUnlocked(s);
            return false;
        }

        public bool CanShowRaceInfo(string raceId) => HasFeature(FeatureType.RestaurantRaceInfo, raceId);

        public bool CanShowDislikedIngredients(string raceId) => HasFeature(FeatureType.RestaurantDislikedIngredientGuide, raceId);

        public IReadOnlyList<string> GetDislikedIngredientIds(string raceId) =>
            CanShowDislikedIngredients(raceId) ? database.FindRace(raceId).DislikedIngredientIds : Array.Empty<string>();

        public bool HasFeature(FeatureType type, string raceId)
        {
            if (database.FindRace(raceId) == null) return false;
            foreach (var race in database.Races)
            {
                if (race == null) continue;
                foreach (var s in race.Stages)
                {
                    if (s == null || !IsUnlocked(s)) continue;
                    foreach (var f in s.FeatureUnlocks)
                        if (f.featureType == type && f.targetId == raceId) return true;
                }
            }
            return false;
        }

        /// <summary>해금과 같은 저장 묶음 안에서 호출된다.</summary>
        internal void Apply(SaveData data, KnowledgeStageMaster stage)
        {
            foreach (var f in stage.FeatureUnlocks)
            {
                if (f.featureType != FeatureType.LobbyCharacterPlacement) continue;
                var race = database.FindRace(f.targetId);
                if (race == null) continue;
                foreach (string id in race.LobbyCharacterIds)
                    if (!string.IsNullOrEmpty(id) && !data.ownedCharacterIds.Contains(id)) data.ownedCharacterIds.Add(id);
            }
        }

        internal void NotifyChanged(string raceId) => KnowledgeChanged?.Invoke(raceId);

        private bool IsUnlocked(KnowledgeStageMaster s) => save.Find(s.Id)?.unlocked == true;
    }
}
