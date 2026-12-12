using System.Collections.Generic;

namespace Gacha.Core
{
    /// <summary>뽑기를 못 한 이유.</summary>
    public enum DrawFail
    {
        None,
        InvalidCount,      // 1회·10회가 아님
        StoreUnavailable,  // 세이브가 없거나 손상됨
        InvalidData,       // 확률·펫 데이터 오류
        NotEnoughTickets,
        NotEnoughSlots,
        SaveFailed,
    }

    /// <summary>뽑기 결과. 성공하면 뽑힌 순서대로 펫 1개 또는 10개.</summary>
    public sealed class DrawResult
    {
        private static readonly IReadOnlyList<GachaPetData> Empty = new List<GachaPetData>();

        public DrawFail Fail { get; }
        public IReadOnlyList<GachaPetData> Pets { get; }
        public bool Success => Fail == DrawFail.None;

        private DrawResult(DrawFail fail, IReadOnlyList<GachaPetData> pets)
        {
            Fail = fail;
            Pets = pets ?? Empty;
        }

        public static DrawResult Failed(DrawFail fail) => new DrawResult(fail, null);
        public static DrawResult Succeeded(IReadOnlyList<GachaPetData> pets) => new DrawResult(DrawFail.None, pets);
    }

    /// <summary>
    /// 가챠 진행 (노션 '시스템 디자인 - 가챠' 1. 시스템 플로우):
    /// 티켓 확인 → 펫 관리 빈 칸 확인 → 등급·펫 결정 → 티켓 차감 + 펫 저장(한 번에).
    /// 천장(보장)은 기획 미정이라 없다. 넣게 되면 Draw 안에서 drawer 결과를 고치면 된다.
    /// </summary>
    public sealed class GachaService
    {
        public const int SingleCount = 1;
        public const int MultiCount = 10;
        public const int TicketPerDraw = 1;

        private readonly GachaDrawer drawer;
        private readonly IGachaStore store;
        private readonly IRandomSource rng;

        public GachaService(GachaDatabase database, IGachaStore store, IRandomSource rng)
        {
            drawer = new GachaDrawer(database);
            this.store = store;
            this.rng = rng ?? new SystemRandomSource();
        }

        public static int TicketCost(int count) => count * TicketPerDraw;

        /// <summary>
        /// 뽑기 전에 확인만 한다 (아무것도 바꾸지 않음).
        /// 티켓과 칸이 둘 다 모자라면 문서 순서대로 티켓 부족을 먼저 알린다.
        /// </summary>
        public DrawFail Check(int count)
        {
            if (count != SingleCount && count != MultiCount) return DrawFail.InvalidCount;
            if (store == null || !store.IsAvailable) return DrawFail.StoreUnavailable;
            if (drawer.DataError != null) return DrawFail.InvalidData;
            if (store.TicketCount < TicketCost(count)) return DrawFail.NotEnoughTickets;
            if (store.FreePetSlots < count) return DrawFail.NotEnoughSlots;
            return DrawFail.None;
        }

        /// <summary>뽑고 저장한다. 실패하면 티켓·펫은 그대로다.</summary>
        public DrawResult Draw(int count)
        {
            var fail = Check(count);
            if (fail != DrawFail.None) return DrawResult.Failed(fail);

            var pets = drawer.Draw(count, rng);
            var ids = new List<string>(pets.Count);
            foreach (var p in pets) ids.Add(p.Id);

            if (!store.TryCommit(TicketCost(count), ids)) return DrawResult.Failed(DrawFail.SaveFailed);
            return DrawResult.Succeeded(pets);
        }

        /// <summary>데이터 오류 이유 (없으면 null). 화면·에디터 경고용.</summary>
        public string DataError => drawer.DataError;
    }
}
