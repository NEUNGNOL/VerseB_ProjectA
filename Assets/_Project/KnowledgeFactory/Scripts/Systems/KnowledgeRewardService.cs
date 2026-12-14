using System;
using ProjectA.Data.Save;

namespace ProjectA.Knowledge
{
    public enum ClaimResult { Success, UnknownKnowledge, NotUnlocked, NoReward, AlreadyClaimed, InvalidReward, SaveFailed }

    /// <summary>
    /// 단계 보상 지급. 씨앗·가챠 티켓·일러스트 모두 공통 인벤토리(SaveData.inventory.items)에 ID로 넣는다.
    /// 그래서 씨앗은 씨앗 창고와 농장에, 티켓(ticket_gacha)은 가챠에 그대로 보인다.
    /// </summary>
    public class KnowledgeRewardService
    {
        private readonly KnowledgeFactoryDatabase database;
        private readonly KnowledgeSaveAdapter save;

        public KnowledgeRewardService(KnowledgeFactoryDatabase database, KnowledgeSaveAdapter save)
        {
            this.database = database;
            this.save = save;
        }

        /// <summary>보상 지급과 수령 표시를 한 번에 저장한다. 실패하면 아무것도 지급되지 않는다.</summary>
        public ClaimResult TryClaim(string knowledgeId)
        {
            var stage = database.FindStage(knowledgeId);
            if (stage == null) return ClaimResult.UnknownKnowledge;
            var state = save.Find(knowledgeId);
            if (state == null || !state.unlocked) return ClaimResult.NotUnlocked;
            if (!stage.HasRewards) return ClaimResult.NoReward;
            if (state.rewardClaimed) return ClaimResult.AlreadyClaimed;
            foreach (var r in stage.Rewards)
            {
                if (string.IsNullOrEmpty(r.rewardId) || r.quantity < 1) return ClaimResult.InvalidReward;
                if (r.rewardType == RewardType.Seed && (database.Seeds == null || database.Seeds.Find(r.rewardId) == null))
                    return ClaimResult.InvalidReward;
            }

            bool ok = save.TryCommit(data =>
            {
                foreach (var r in stage.Rewards) Grant(data.inventory, r);
                data.knowledge.Find(k => k != null && k.knowledgeId == knowledgeId).rewardClaimed = true;
            });
            return ok ? ClaimResult.Success : ClaimResult.SaveFailed;
        }

        private static void Grant(InventoryState inventory, KnowledgeRewardData reward)
        {
            var stack = inventory.items.Find(s => s != null && s.itemId == reward.rewardId);
            if (stack == null) inventory.items.Add(stack = new ItemStack { itemId = reward.rewardId });
            // 일러스트는 수집품이라 항상 1장만 가진다
            stack.count = reward.rewardType == RewardType.Illustration
                ? 1
                : (int)Math.Min((long)stack.count + reward.quantity, int.MaxValue);
        }
    }
}
