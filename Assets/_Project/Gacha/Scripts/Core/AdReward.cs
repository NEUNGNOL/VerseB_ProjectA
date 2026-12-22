using System;

namespace Gacha.Core
{
    /// <summary>보상형 광고를 보여 준 결과. 광고 쪽(SDK · 브리지)이 돌려준다.</summary>
    public enum AdShowResult
    {
        /// <summary>끝까지 봤다. 이때만 보상을 준다.</summary>
        Completed,
        /// <summary>중간에 닫았다.</summary>
        Skipped,
        /// <summary>지금 볼 수 있는 광고가 없다 (연동 전 · 광고 없음 · 이미 다른 광고 중).</summary>
        NotReady,
        /// <summary>오류 · 시간 초과.</summary>
        Failed,
    }

    /// <summary>광고 보상을 못 받는 이유.</summary>
    public enum AdClaimFail
    {
        None,
        InvalidData,        // GachaDatabase의 보상 · 하루 횟수가 0 이하
        StoreUnavailable,   // 세이브가 없거나 손상됨
        DailyLimitReached,  // 오늘 횟수를 다 씀
        SaveFailed,
    }

    /// <summary>하루 횟수 계산 (세이브 · 화면과 상관없는 순수 규칙).</summary>
    public static class AdRewardRules
    {
        /// <summary>가챠 티켓 광고의 세이브 키 (SaveData.adRewards[].placementId).</summary>
        public const string GachaTicketPlacement = "gacha_ticket";

        /// <summary>날짜를 yyyyMMdd 정수로. 기기 현지 날짜를 넣는다 (자정에 초기화).</summary>
        public static int DayKey(DateTime localNow) => localNow.Year * 10000 + localNow.Month * 100 + localNow.Day;

        /// <summary>
        /// 저장된 (날짜, 횟수)를 오늘 기준 횟수로 바꾼다.
        /// - 같은 날: 저장된 횟수
        /// - 지난 날: 0 (새 날)
        /// - 저장된 날짜가 오늘보다 뒤 (기기 시계를 되돌림): 초기화하지 않고 저장된 횟수를 쓴다
        /// </summary>
        public static int CountToday(int storedDay, int storedCount, int today)
        {
            int count = Math.Max(0, storedCount);
            if (storedDay < today) return 0;
            return count;
        }

        /// <summary>저장할 날짜: 시계를 되돌려도 더 늦은 날짜를 남긴다.</summary>
        public static int NextStoredDay(int storedDay, int today) => Math.Max(storedDay, today);

        public static int Remaining(int countToday, int dailyLimit) => Math.Max(0, dailyLimit - Math.Max(0, countToday));
    }

    /// <summary>광고 보상이 세이브와 통하는 창구. 게임 세이브용 구현은 Gacha.Integration.SaveServiceGachaStore.</summary>
    public interface IAdRewardStore
    {
        bool IsAvailable { get; }

        /// <summary>오늘(today, yyyyMMdd) 이미 받은 횟수.</summary>
        int AdRewardsToday(string placementId, int today);

        /// <summary>
        /// 티켓 지급 + 오늘 횟수 +1 + 저장을 한 번에 한다.
        /// 이미 dailyLimit번 받았거나 저장에 실패하면 아무것도 바꾸지 않고 false.
        /// </summary>
        bool TryClaimAdReward(string placementId, int today, int tickets, int dailyLimit);
    }

    /// <summary>
    /// 광고 보고 티켓 받기 (값: GachaDatabase.AdTicketReward · AdDailyLimit).
    /// 광고를 띄우기 전에 Check, 광고를 끝까지 본 뒤에만 Claim.
    /// </summary>
    public sealed class AdRewardService
    {
        private readonly GachaDatabase database;
        private readonly IAdRewardStore store;
        private readonly Func<DateTime> now;
        private readonly string placementId;

        public AdRewardService(GachaDatabase database, IAdRewardStore store, Func<DateTime> now = null,
            string placementId = AdRewardRules.GachaTicketPlacement)
        {
            this.database = database;
            this.store = store;
            this.now = now ?? (() => DateTime.Now);
            this.placementId = placementId;
        }

        public int Reward => database != null ? database.AdTicketReward : 0;
        public int DailyLimit => database != null ? database.AdDailyLimit : 0;
        private int Today => AdRewardRules.DayKey(now());

        /// <summary>오늘 남은 횟수.</summary>
        public int Remaining
        {
            get
            {
                if (store == null || !store.IsAvailable || DailyLimit <= 0) return 0;
                return AdRewardRules.Remaining(store.AdRewardsToday(placementId, Today), DailyLimit);
            }
        }

        /// <summary>광고를 띄워도 되는지 확인만 한다 (아무것도 바꾸지 않음).</summary>
        public AdClaimFail Check()
        {
            if (Reward <= 0 || DailyLimit <= 0) return AdClaimFail.InvalidData;
            if (store == null || !store.IsAvailable) return AdClaimFail.StoreUnavailable;
            if (Remaining <= 0) return AdClaimFail.DailyLimitReached;
            return AdClaimFail.None;
        }

        /// <summary>광고를 끝까지 본 뒤에 부른다. 실패하면 티켓 · 횟수는 그대로다 (다시 불러도 안전).</summary>
        public AdClaimFail Claim()
        {
            var fail = Check();
            if (fail != AdClaimFail.None) return fail;
            return store.TryClaimAdReward(placementId, Today, Reward, DailyLimit) ? AdClaimFail.None : AdClaimFail.SaveFailed;
        }
    }
}
