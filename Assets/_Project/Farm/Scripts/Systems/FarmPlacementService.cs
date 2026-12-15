using System.Linq;
using UnityEngine;

namespace ProjectA.Farm
{
    public enum PlacementResult
    {
        Success, UnknownField, Locked, UnknownPet, AssignedElsewhere, Occupied, AlreadyHere,
        SeedNotOwned, FieldBusy, NothingToCancel, SaveFailed,
    }

    /// <summary>
    /// 펫·씨앗 배치 규칙:
    /// - 해금된 밭 한 칸에 펫 1마리 (농장 전체 별도 제한 없음 → 해금된 밭 수만큼 배치 가능)
    /// - 잠긴 밭에는 펫·씨앗 배치 불가, 같은 펫은 한 밭에만 (다른 밭에 놓으면 이동)
    /// - 레스토랑 등 다른 곳에 배치된 펫은 농장에 놓을 수 없음
    /// - 재배 중인 펫을 옮기거나 해제하면 재배를 취소하고 씨앗을 돌려준다 (예약 씨앗·수령 대기 작물은 밭에 남음)
    /// </summary>
    public class FarmPlacementService : MonoBehaviour
    {
        public PlacementResult CheckPet(FarmContext ctx, string petInstanceId, string fieldId, out FieldSave occupied)
        {
            occupied = null;
            if (ctx.Db == null || !ctx.Db.TryGetField(fieldId, out _, out _)) return PlacementResult.UnknownField;
            var field = ctx.Field(fieldId);
            if (field == null || !field.unlocked) return PlacementResult.Locked;
            var pet = ctx.GetPet(petInstanceId);
            if (pet == null) return PlacementResult.UnknownPet;
            if (FarmContext.IsAssignedElsewhere(pet)) return PlacementResult.AssignedElsewhere;
            if (field.petInstanceId == petInstanceId) return PlacementResult.AlreadyHere;
            if (field.HasPet) { occupied = field; return PlacementResult.Occupied; }
            return PlacementResult.Success;
        }

        /// <summary>펫을 밭에 놓는다. 다른 펫이 있으면 replace=true일 때만 교체 (기존 펫은 대기로).</summary>
        public PlacementResult PlacePet(FarmContext ctx, string petInstanceId, string fieldId, bool replace)
        {
            var check = CheckPet(ctx, petInstanceId, fieldId, out _);
            if (check == PlacementResult.Occupied && !replace) return check;
            if (check != PlacementResult.Success && check != PlacementResult.Occupied) return check;
            bool ok = ctx.Commit(() =>
            {
                var target = ctx.Field(fieldId);
                var from = ctx.Farm.FindByPet(petInstanceId);
                if (from != null) Detach(ctx, from);
                if (target.HasPet) Detach(ctx, target);
                target.petInstanceId = petInstanceId;
                ctx.GetPet(petInstanceId).assignment = FarmContext.FarmAssignment;
                if (target.state == FieldState.Reserved) FarmProductionService.StartGrowth(ctx, target);
                return true;
            });
            return ok ? PlacementResult.Success : PlacementResult.SaveFailed;
        }

        /// <summary>펫 배치 해제 (대기 상태로).</summary>
        public PlacementResult RemovePet(FarmContext ctx, string petInstanceId)
        {
            var from = ctx.Farm.FindByPet(petInstanceId);
            if (from == null) return PlacementResult.NothingToCancel;
            bool ok = ctx.Commit(() => { Detach(ctx, from); return true; });
            return ok ? PlacementResult.Success : PlacementResult.SaveFailed;
        }

        /// <summary>밭에서 펫을 뗀다 (Commit 안에서). 재배 중이면 취소하고 씨앗을 돌려주고, 예약 씨앗은 남긴다.</summary>
        private static void Detach(FarmContext ctx, FieldSave f)
        {
            var pet = ctx.GetPet(f.petInstanceId);
            if (pet != null && pet.assignment == FarmContext.FarmAssignment) pet.assignment = "";
            if (f.state == FieldState.Growing && !FarmProductionService.IsReady(ctx, f))
                FarmProductionService.CancelAndReturnSeed(ctx, f);
            f.petInstanceId = "";
        }

        /// <summary>씨앗 배치: 씨앗 1개를 쓰고, 펫이 있으면 바로 재배 시작, 없으면 예약 상태로 둔다.</summary>
        public PlacementResult PlaceSeed(FarmContext ctx, string fieldId, string seedId)
        {
            if (ctx.Db == null || !ctx.Db.TryGetField(fieldId, out _, out _)) return PlacementResult.UnknownField;
            var f = ctx.Field(fieldId);
            if (f == null || !f.unlocked) return PlacementResult.Locked;
            if (FarmProductionService.EffectiveState(ctx, f) != FieldState.Empty) return PlacementResult.FieldBusy;
            if (ctx.ItemCount(seedId) < 1) return PlacementResult.SeedNotOwned;
            bool ok = ctx.Commit(() =>
            {
                if (!ctx.TakeItem(seedId, 1)) return false;
                f.seedId = seedId;
                f.autoStopped = false;
                if (f.HasPet) FarmProductionService.StartGrowth(ctx, f);
                else f.state = FieldState.Reserved;
                return true;
            });
            return ok ? PlacementResult.Success : PlacementResult.SaveFailed;
        }

        /// <summary>씨앗 예약·재배 취소 (씨앗 1개 돌려받음).</summary>
        public PlacementResult CancelSeed(FarmContext ctx, string fieldId)
        {
            var f = ctx.Field(fieldId);
            var state = FarmProductionService.EffectiveState(ctx, f);
            if (f == null || (state != FieldState.Reserved && state != FieldState.Growing)) return PlacementResult.NothingToCancel;
            bool ok = ctx.Commit(() => { FarmProductionService.CancelAndReturnSeed(ctx, f); return true; });
            return ok ? PlacementResult.Success : PlacementResult.SaveFailed;
        }

        /// <summary>펫이 배치된 밭 (없으면 null).</summary>
        public static FieldSave LocationOf(FarmContext ctx, string petInstanceId) => ctx.Farm.FindByPet(petInstanceId);

        /// <summary>배치할 수 있는 빈 밭이 있는지 (해금 + 펫 없음).</summary>
        public static int FreeFieldCount(FarmContext ctx) =>
            ctx.Db == null ? 0 : ctx.Db.AllFields().Count(x => { var f = ctx.Field(x.field.fieldId); return f != null && f.unlocked && !f.HasPet; });

        /// <summary>
        /// 첫 농장 방문: 튜토리얼 펫(모찌)이 없으면 지급하고 기본 밭에 배치한다. 한 번만 실행된다.
        /// 다른 펫은 플레이어가 직접 배치하기 전까지 농장에 나타나지 않는다.
        /// </summary>
        public bool EnsureFirstVisit(FarmContext ctx)
        {
            if (ctx.Farm.initialized) return false;
            return ctx.Commit(() =>
            {
                ctx.Farm.initialized = true;
                string petId = ctx.Db != null ? ctx.Db.TutorialPetId : null;
                string fieldId = ctx.Db != null ? ctx.Db.TutorialFieldId : null;
                if (string.IsNullOrEmpty(petId) || string.IsNullOrEmpty(fieldId)) return true;
                var pet = ctx.OwnedPets.FirstOrDefault(p => p.petId == petId) ?? ctx.GrantPet(petId);
                var field = ctx.Field(fieldId);
                if (field != null && field.unlocked && !field.HasPet && !FarmContext.IsAssignedElsewhere(pet) && ctx.Farm.FindByPet(pet.instanceId) == null)
                {
                    field.petInstanceId = pet.instanceId;
                    pet.assignment = FarmContext.FarmAssignment;
                }
                return true;
            });
        }
    }
}
