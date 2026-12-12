using System;

namespace Gacha.Core
{
    /// <summary>
    /// 펫 레벨 · 경험치 수치 (노션 '시스템 디자인 - 메인 시스템' 3-5).
    /// 다음 레벨까지 필요한 경험치 = 100 × 1.1^(현재 레벨 − 1) 을 10 단위로 반올림. 최대 30레벨, 30레벨까지 총 14,860.
    /// </summary>
    public static class PetLevelTable
    {
        public const int MaxLevel = 30;
        private const double BaseExp = 100.0;
        private const double Growth = 1.1;

        /// <summary>level → level+1 에 필요한 경험치. 최대 레벨이면 0.</summary>
        public static int ExpToNext(int level)
        {
            if (level < 1) level = 1;
            if (level >= MaxLevel) return 0;
            double raw = BaseExp * Math.Pow(Growth, level - 1);
            return (int)(Math.Round(raw / 10.0, MidpointRounding.AwayFromZero) * 10);
        }

        /// <summary>1레벨에서 targetLevel까지 필요한 누적 경험치.</summary>
        public static int TotalExpTo(int targetLevel)
        {
            int total = 0;
            for (int lv = 1; lv < Math.Min(targetLevel, MaxLevel); lv++) total += ExpToNext(lv);
            return total;
        }
    }

    /// <summary>
    /// 펫 관리 칸 해금 (노션 '시스템 디자인 - 펫 관리'): 처음 9칸, 1000코인(세이브의 골드)으로 1칸씩 연다.
    /// </summary>
    public static class PetSlotRules
    {
        public const int UnlockCost = 1000;
        /// <summary>최대 칸 수. 문서에 없어 3페이지(27칸)로 잡았다 (기획 확인 필요).</summary>
        public const int MaxSlots = 27;
        public const int SlotsPerPage = 9;
    }

    /// <summary>
    /// 펫 관리 화면이 쓰는 세이브 창구: 보유 펫 · 칸(IPetRoster) + 골드, 레벨 · 경험치 저장, 칸 해금.
    /// 게임 세이브용 구현은 Gacha.Integration.SaveServiceGachaStore.
    /// </summary>
    public interface IPetManageStore : IPetRoster
    {
        /// <summary>가진 코인(세이브의 골드).</summary>
        int Gold { get; }

        /// <summary>펫의 레벨과 경험치를 바꾸고 저장한다. 없거나 저장에 실패하면 그대로 두고 false.</summary>
        bool TrySetGrowth(string instanceId, int level, int exp);

        /// <summary>골드를 cost만큼 쓰고 칸을 1칸 늘린 뒤 저장한다. 실패하면 그대로 두고 false.</summary>
        bool TryUnlockSlot(int cost);
    }

    public enum LevelUpFail { None, StoreUnavailable, NotFound, MaxLevel, NotEnoughExp, SaveFailed }

    public enum UnlockFail { None, StoreUnavailable, MaxSlots, NotEnoughGold, SaveFailed }

    /// <summary>
    /// 펫 성장 · 칸 해금 규칙.
    /// - 경험치는 농장(수확 1개당 10) · 레스토랑(일 1회당 5)에서 쌓인다 → AddExp로 넣는다 (그쪽 연결은 나중에).
    /// - 경험치가 다 차면 펫 관리 화면의 레벨업 버튼으로 1레벨씩 올린다. 넘친 경험치는 다음 레벨로 이어진다.
    /// - 최대 레벨이면 경험치를 더 쌓지 않는다.
    /// </summary>
    public sealed class PetGrowthService
    {
        private readonly IPetManageStore store;
        private readonly PetReleaseService release;

        public PetGrowthService(IPetManageStore store)
        {
            this.store = store;
            release = new PetReleaseService(store);
        }

        public static bool CanLevelUp(OwnedPet pet) =>
            pet.Level < PetLevelTable.MaxLevel && pet.Exp >= PetLevelTable.ExpToNext(pet.Level);

        public LevelUpFail CheckLevelUp(string instanceId)
        {
            if (store == null || !store.IsAvailable) return LevelUpFail.StoreUnavailable;
            if (!release.TryFind(instanceId, out var pet)) return LevelUpFail.NotFound;
            if (pet.Level >= PetLevelTable.MaxLevel) return LevelUpFail.MaxLevel;
            if (!CanLevelUp(pet)) return LevelUpFail.NotEnoughExp;
            return LevelUpFail.None;
        }

        /// <summary>1레벨 올린다. 필요 경험치만큼 빼고 남은 경험치는 이어진다.</summary>
        public LevelUpFail LevelUp(string instanceId)
        {
            var fail = CheckLevelUp(instanceId);
            if (fail != LevelUpFail.None) return fail;
            release.TryFind(instanceId, out var pet);
            int newLevel = pet.Level + 1;
            int newExp = newLevel >= PetLevelTable.MaxLevel ? 0 : pet.Exp - PetLevelTable.ExpToNext(pet.Level);
            return store.TrySetGrowth(instanceId, newLevel, newExp) ? LevelUpFail.None : LevelUpFail.SaveFailed;
        }

        /// <summary>경험치를 더한다 (농장·레스토랑이 부를 입구). 최대 레벨이면 아무것도 안 하고 true.</summary>
        public bool AddExp(string instanceId, int amount)
        {
            if (amount <= 0 || store == null || !store.IsAvailable) return false;
            if (!release.TryFind(instanceId, out var pet)) return false;
            if (pet.Level >= PetLevelTable.MaxLevel) return true;
            long exp = (long)pet.Exp + amount;
            return store.TrySetGrowth(instanceId, pet.Level, (int)Math.Min(exp, int.MaxValue));
        }

        public UnlockFail CheckUnlock()
        {
            if (store == null || !store.IsAvailable) return UnlockFail.StoreUnavailable;
            if (store.PetSlots >= PetSlotRules.MaxSlots) return UnlockFail.MaxSlots;
            if (store.Gold < PetSlotRules.UnlockCost) return UnlockFail.NotEnoughGold;
            return UnlockFail.None;
        }

        /// <summary>1000코인으로 칸 1칸을 연다.</summary>
        public UnlockFail UnlockSlot()
        {
            var fail = CheckUnlock();
            if (fail != UnlockFail.None) return fail;
            return store.TryUnlockSlot(PetSlotRules.UnlockCost) ? UnlockFail.None : UnlockFail.SaveFailed;
        }
    }
}
