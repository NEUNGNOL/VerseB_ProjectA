using UnityEngine;

namespace ProjectA.Farm
{
    public enum FieldUnlockResult { Success, UnknownField, AlreadyUnlocked, ConditionNotMet, NotEnoughGold, SaveFailed }

    /// <summary>밭 해금: 비용·조건은 Master(FarmPageData의 밭 목록)에서 읽는다. 코인을 차감하고 밭을 해금한다.</summary>
    public class FarmUnlockService : MonoBehaviour
    {
        public FieldUnlockResult Check(FarmContext ctx, string fieldId, out FieldDefinition def, out string reason)
        {
            reason = null;
            def = null;
            if (ctx == null || ctx.Db == null || !ctx.Db.TryGetField(fieldId, out _, out def)) { reason = "없는 밭이에요."; return FieldUnlockResult.UnknownField; }
            if (ctx.IsUnlocked(fieldId)) { reason = "이미 해금된 밭이에요."; return FieldUnlockResult.AlreadyUnlocked; }
            var c = def.unlockCondition;
            switch (c.rule)
            {
                case FieldUnlockRule.PlayerLevel when ctx.Main.player.masteryLevel < c.value:
                    reason = $"레벨 {c.value} 이상 필요"; return FieldUnlockResult.ConditionNotMet;
                case FieldUnlockRule.FieldUnlocked when !ctx.IsUnlocked(c.requiredFieldId):
                    ctx.Db.TryGetField(c.requiredFieldId, out _, out var req);
                    reason = $"'{req?.displayName ?? c.requiredFieldId}' 먼저 해금 필요"; return FieldUnlockResult.ConditionNotMet;
            }
            if (ctx.Main.player.gold < def.unlockCost)
            {
                reason = $"{def.unlockCost - ctx.Main.player.gold:N0} G 부족"; return FieldUnlockResult.NotEnoughGold;
            }
            return FieldUnlockResult.Success;
        }

        public FieldUnlockResult TryUnlock(FarmContext ctx, string fieldId)
        {
            var check = Check(ctx, fieldId, out var def, out _);
            if (check != FieldUnlockResult.Success) return check;
            bool ok = ctx.Commit(() =>
            {
                ctx.Main.player.gold -= def.unlockCost;
                ctx.Field(fieldId).unlocked = true;
                return true;
            });
            return ok ? FieldUnlockResult.Success : FieldUnlockResult.SaveFailed;
        }
    }
}
