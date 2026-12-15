using System;
using ProjectA.Data.Save;

namespace ProjectA.Knowledge
{
    public enum UnlockResult { Success, UnknownKnowledge, AlreadyUnlocked, PreviousStageLocked, NotEnoughCoins, SaveFailed }

    /// <summary>지식 단계의 상태 계산과 해금. 진행도는 종족마다 따로 계산된다.</summary>
    public class KnowledgeProgressService
    {
        private readonly KnowledgeFactoryDatabase database;
        private readonly KnowledgeSaveAdapter save;
        private readonly FeatureUnlockService features;

        /// <summary>단계가 해금되어 저장까지 끝났을 때.</summary>
        public event Action<KnowledgeStageMaster> Unlocked;

        public KnowledgeProgressService(KnowledgeFactoryDatabase database, KnowledgeSaveAdapter save, FeatureUnlockService features)
        {
            this.database = database;
            this.save = save;
            this.features = features;
        }

        public bool IsUnlocked(KnowledgeStageMaster stage) => stage != null && save.Find(stage.Id)?.unlocked == true;

        public KnowledgeSlotState GetState(KnowledgeStageMaster stage)
        {
            if (!IsUnlocked(stage)) return IsPreviousUnlocked(stage) ? KnowledgeSlotState.Available : KnowledgeSlotState.Locked;
            return !stage.HasRewards || save.Find(stage.Id).rewardClaimed
                ? KnowledgeSlotState.UnlockedClaimed
                : KnowledgeSlotState.UnlockedUnclaimed;
        }

        public int CountUnlocked(RaceMaster race)
        {
            int n = 0;
            foreach (var s in race.Stages) if (IsUnlocked(s)) n++;
            return n;
        }

        /// <summary>지금 해금할 수 있는지 확인만 한다(값을 바꾸지 않음).</summary>
        public UnlockResult Check(string knowledgeId)
        {
            var stage = database.FindStage(knowledgeId);
            if (stage == null) return UnlockResult.UnknownKnowledge;
            if (IsUnlocked(stage)) return UnlockResult.AlreadyUnlocked;
            if (!IsPreviousUnlocked(stage)) return UnlockResult.PreviousStageLocked;
            return save.Gold < stage.UnlockCoinCost ? UnlockResult.NotEnoughCoins : UnlockResult.Success;
        }

        /// <summary>코인 차감 + 해금 + 기능 해금을 한 번에 저장한다. 실패하면 아무것도 바뀌지 않는다.</summary>
        public UnlockResult TryUnlock(string knowledgeId)
        {
            var check = Check(knowledgeId);
            if (check != UnlockResult.Success) return check;
            var stage = database.FindStage(knowledgeId);
            bool ok = save.TryCommit(data =>
            {
                data.player.gold -= stage.UnlockCoinCost;
                var state = data.knowledge.Find(k => k != null && k.knowledgeId == stage.Id);
                if (state == null) data.knowledge.Add(state = new KnowledgeState { knowledgeId = stage.Id });
                state.unlocked = true;
                features.Apply(data, stage);
            });
            if (!ok) return UnlockResult.SaveFailed;
            Unlocked?.Invoke(stage);
            features.NotifyChanged(stage.RaceId);
            return UnlockResult.Success;
        }

        private bool IsPreviousUnlocked(KnowledgeStageMaster stage)
        {
            var race = stage != null ? database.FindRace(stage.RaceId) : null;
            if (race == null) return false;
            foreach (var s in race.Stages)
                if (s != null && s.StageNumber < stage.StageNumber && !IsUnlocked(s)) return false;
            return true;
        }
    }
}
