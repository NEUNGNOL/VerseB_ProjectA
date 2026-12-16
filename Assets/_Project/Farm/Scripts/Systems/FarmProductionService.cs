using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>수령 가능한 수확물 한 종류 (모든 페이지 합산).</summary>
    public struct HarvestEntry
    {
        public string cropId;
        public string seedId;
        public int amount;
    }

    /// <summary>수확으로 펫이 받은 경험치 한 건.</summary>
    public struct PetExpGain
    {
        public string petInstanceId;
        public int amount;
    }

    /// <summary>일괄 수령 결과.</summary>
    public class CollectResult
    {
        public readonly List<HarvestEntry> gained = new List<HarvestEntry>();
        public readonly List<string> replantedFieldIds = new List<string>();
        /// <summary>씨앗이 모자라 자동 재배가 멈춘 밭</summary>
        public readonly List<string> autoStoppedFieldIds = new List<string>();
        /// <summary>펫별 수확 경험치 (수확할 때 그 밭에 배치된 펫, 펫마다 합산)</summary>
        public readonly List<PetExpGain> petExp = new List<PetExpGain>();
        public bool saved;
        public int FieldCount;
    }

    /// <summary>
    /// 모든 밭의 재배를 한곳에서 관리한다. 재배 진행은 시작 시각 + 확정된 시간으로만 판단하므로
    /// 페이지가 화면에 없거나 GameObject가 꺼져 있어도, 씬을 나가 있어도 멈추지 않는다.
    /// </summary>
    public class FarmProductionService : MonoBehaviour
    {
        [Tooltip("완료된 밭이 생겼는지 확인하는 간격 (초, 실제 시간)")]
        [Min(0.1f)] [SerializeField] private float checkInterval = 1f;

        private FarmContext ctx;
        private float timer;
        private int lastReadyCount = -1;

        /// <summary>수령 가능한 밭 수가 바뀌었을 때 (시간이 지나 완료되는 경우 포함)</summary>
        public event Action ReadyChanged;

        public void Bind(FarmContext context) { ctx = context; lastReadyCount = -1; }

        private void Update()
        {
            if (ctx == null) return;
            timer += Time.unscaledDeltaTime;
            if (timer < checkInterval) return;
            timer = 0f;
            int ready = ctx.Farm.fields.Count(f => IsReady(ctx, f));
            if (ready != lastReadyCount) { lastReadyCount = ready; ReadyChanged?.Invoke(); }
        }

        // ---------------------------------------------------------------- 상태
        public static bool IsReady(FarmContext ctx, FieldSave f) =>
            f != null && (f.state == FieldState.Ready || (f.state == FieldState.Growing && ctx.Now >= f.EndUnix));

        /// <summary>지금 시각 기준 상태 (Growing이 시간이 다 되면 Ready).</summary>
        public static FieldState EffectiveState(FarmContext ctx, FieldSave f) =>
            f == null ? FieldState.Empty : IsReady(ctx, f) ? FieldState.Ready : f.state;

        /// <summary>0~1 진행도.</summary>
        public static float Progress(FarmContext ctx, FieldSave f)
        {
            if (f == null) return 0f;
            if (IsReady(ctx, f)) return 1f;
            if (f.state != FieldState.Growing || f.durationSeconds <= 0) return 0f;
            return Mathf.Clamp01((ctx.Now - f.startUnix) / (float)f.durationSeconds);
        }

        public static long RemainingSeconds(FarmContext ctx, FieldSave f) =>
            f == null || f.state != FieldState.Growing ? 0 : Math.Max(0, f.EndUnix - ctx.Now);

        /// <summary>재배 시작 (호출하는 쪽이 Commit 안에서 부른다). 펫과 씨앗이 모두 있어야 한다.</summary>
        public static bool StartGrowth(FarmContext ctx, FieldSave f)
        {
            if (f == null || !f.unlocked || !f.HasPet || !f.HasSeed) return false;
            var seed = ctx.Seeds != null ? ctx.Seeds.Find(f.seedId) : null;
            var eff = ComputeFor(ctx, f.petInstanceId, seed);
            f.state = FieldState.Growing;
            f.startUnix = ctx.Now;
            f.durationSeconds = eff.durationSeconds;
            f.timeMultiplier = eff.timeMultiplier;
            f.yieldCropId = seed != null ? seed.CropId : f.seedId;
            f.yieldAmount = eff.yieldAmount;
            f.autoStopped = false;
            return true;
        }

        /// <summary>그 펫이 이 씨앗을 지금 키우기 시작하면 받을 효율 (지금 레벨 기준).</summary>
        public static FarmEfficiencyResult ComputeFor(FarmContext ctx, string petInstanceId, SeedData seed)
        {
            var pet = ctx.GetPet(petInstanceId);
            return FarmEfficiency.Compute(ctx.Db != null ? ctx.Db.Balance : null, ctx.PetInfo(pet), pet != null ? pet.level : 1, seed);
        }

        /// <summary>재배 취소: 예약·재배 중이던 씨앗 1개를 돌려준다 (Commit 안에서 호출).</summary>
        public static void CancelAndReturnSeed(FarmContext ctx, FieldSave f)
        {
            if (f == null) return;
            if ((f.state == FieldState.Reserved || f.state == FieldState.Growing) && !IsReady(ctx, f) && f.HasSeed)
                ctx.AddItem(f.seedId, 1);
            ClearCrop(f);
        }

        private static void ClearCrop(FieldSave f)
        {
            f.state = FieldState.Empty;
            f.seedId = "";
            f.startUnix = 0;
            f.durationSeconds = 0;
            f.timeMultiplier = 0f;
            f.yieldCropId = "";
            f.yieldAmount = 0;
        }

        // ---------------------------------------------------------------- 수령
        /// <summary>모든 페이지에서 수령 가능한 수확물 (작물별 합산).</summary>
        public static List<HarvestEntry> GetCollectable(FarmContext ctx)
        {
            var map = new List<HarvestEntry>();
            foreach (var f in ctx.Farm.fields)
            {
                if (!IsReady(ctx, f) || f.yieldAmount <= 0) continue;
                int i = map.FindIndex(x => x.cropId == f.yieldCropId);
                if (i < 0) map.Add(new HarvestEntry { cropId = f.yieldCropId, seedId = f.seedId, amount = f.yieldAmount });
                else { var e = map[i]; e.amount += f.yieldAmount; map[i] = e; }
            }
            return map;
        }

        public static int CollectableFieldCount(FarmContext ctx) => ctx.Farm.fields.Count(f => IsReady(ctx, f));

        /// <summary>
        /// 모든 페이지의 완료된 밭을 한 번에 수령한다 (fieldId를 주면 그 밭만).
        /// 수확물은 공용 인벤토리(레스토랑 재료)에 더하고, 자동 재배가 켜져 있으면 같은 씨앗을 다시 심는다.
        /// 씨앗이 모자란 밭만 자동 재배를 멈춘다. 지급·씨앗 소모·밭 상태를 한 번에 저장해서 두 번 처리되지 않는다.
        /// </summary>
        public CollectResult CollectAll(FarmContext context, string onlyFieldId = null)
        {
            var result = new CollectResult();
            var targets = context.Farm.fields.Where(f => IsReady(context, f) && (onlyFieldId == null || f.fieldId == onlyFieldId)).ToList();
            if (targets.Count == 0) return result;
            result.saved = context.Commit(() =>
            {
                foreach (var f in targets)
                {
                    string seedId = f.seedId;
                    if (f.yieldAmount > 0)
                    {
                        context.AddItem(f.yieldCropId, f.yieldAmount);
                        int i = result.gained.FindIndex(x => x.cropId == f.yieldCropId);
                        if (i < 0) result.gained.Add(new HarvestEntry { cropId = f.yieldCropId, seedId = seedId, amount = f.yieldAmount });
                        else { var e = result.gained[i]; e.amount += f.yieldAmount; result.gained[i] = e; }
                        AddHarvestExp(context, f, seedId, result);
                    }
                    ClearCrop(f);
                    if (!context.Farm.autoCultivation || !f.HasPet) continue;
                    if (context.TakeItem(seedId, 1))
                    {
                        f.seedId = seedId;
                        StartGrowth(context, f);
                        result.replantedFieldIds.Add(f.fieldId);
                    }
                    else
                    {
                        f.autoStopped = true;
                        result.autoStoppedFieldIds.Add(f.fieldId);
                    }
                }
                result.FieldCount = targets.Count;
                return true;
            });
            if (!result.saved) { result.gained.Clear(); result.replantedFieldIds.Clear(); result.autoStoppedFieldIds.Clear(); result.petExp.Clear(); }
            lastReadyCount = -1;
            return result;
        }

        /// <summary>
        /// 수확 경험치 (노션 3-4·3-5): 수확할 때 그 밭에 배치된 펫이 받는다. 작물 1개당 10, 좋아하는 일 +20%, 싫어하는 일 −20%.
        /// 최대 레벨 펫은 받지 않는다. 레벨업은 펫 관리 화면의 버튼으로 한다. Commit 안에서 호출되므로 저장 실패 시 같이 되돌아간다.
        /// </summary>
        private static void AddHarvestExp(FarmContext context, FieldSave f, string seedId, CollectResult result)
        {
            var pet = context.GetPet(f.petInstanceId);
            if (pet == null) return;
            var seed = context.Seeds != null ? context.Seeds.Find(seedId) : null;
            int exp = FarmHarvestExp.For(f.yieldAmount, seed, context.PetInfo(pet), pet.level);
            if (exp <= 0) return;
            long total = (long)pet.exp + exp;
            pet.exp = total > int.MaxValue ? int.MaxValue : (int)total;
            int i = result.petExp.FindIndex(x => x.petInstanceId == pet.instanceId);
            if (i < 0) result.petExp.Add(new PetExpGain { petInstanceId = pet.instanceId, amount = exp });
            else { var e = result.petExp[i]; e.amount += exp; result.petExp[i] = e; }
        }

        public bool SetAutoCultivation(FarmContext context, bool on) =>
            context.Farm.autoCultivation == on || context.Commit(() => { context.Farm.autoCultivation = on; return true; });

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>테스트용: 재배 중인 모든 밭의 남은 시간을 minutes만큼 줄인다 (저장됨).</summary>
        public void DebugAdvance(FarmContext context, int minutes) =>
            context.Commit(() =>
            {
                foreach (var f in context.Farm.fields)
                    if (f.state == FieldState.Growing) f.startUnix -= minutes * 60L;
                return true;
            });
#endif
    }
}
