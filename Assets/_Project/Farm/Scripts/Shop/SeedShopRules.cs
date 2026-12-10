using ProjectA.Data.Save;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>구매할 수 없는 이유. None이면 구매 가능.</summary>
    public enum SeedBuyBlock { None, Invalid, Hidden, Locked, NotEnoughGold }

    /// <summary>
    /// 씨앗 상점 규칙 (UI 없이 테스트할 수 있는 순수 계산).
    /// 화면 표시와 실제 구매 직전 재검증이 모두 이 규칙을 쓴다.
    /// </summary>
    public static class SeedShopRules
    {
        public const int MinQuantity = 1;

        /// <summary>전체 페이지 수. 상품이 0개여도 1페이지(빈 목록)로 본다.</summary>
        public static int PageCount(int itemCount, int perPage)
        {
            if (perPage <= 0) return 1;
            return Mathf.Max(1, (itemCount + perPage - 1) / perPage);
        }

        /// <summary>상품 수가 바뀌어 현재 페이지가 없어졌으면 유효한 페이지로 옮긴다.</summary>
        public static int ClampPage(int page, int itemCount, int perPage) =>
            Mathf.Clamp(page, 0, PageCount(itemCount, perPage) - 1);

        public static bool IsUnlocked(SeedData seed, SaveData data) => seed != null && seed.UnlockCondition.IsMet(data);

        /// <summary>골드와 1회 구매 제한 안에서 살 수 있는 최대 수량 (최소 1 — 버튼 표시용).</summary>
        public static int MaxAffordable(SeedData seed, int gold)
        {
            if (seed == null) return MinQuantity;
            int byGold = seed.Price > 0 ? gold / seed.Price : seed.MaxPerPurchase;
            return Mathf.Clamp(byGold, MinQuantity, seed.MaxPerPurchase);
        }

        /// <summary>수량을 유효 범위(1 ~ 1회 최대)로 맞춘다.</summary>
        public static int ClampQuantity(SeedData seed, int quantity) =>
            seed == null ? MinQuantity : Mathf.Clamp(quantity, MinQuantity, seed.MaxPerPurchase);

        /// <summary>이 씨앗을 이 수량만큼 지금 살 수 있는지. 실제 구매 직전에도 다시 호출한다.</summary>
        public static SeedBuyBlock Check(SeedData seed, SaveData data, int quantity)
        {
            if (seed == null || data == null || string.IsNullOrEmpty(seed.Id)) return SeedBuyBlock.Invalid;
            if (quantity < MinQuantity || quantity > seed.MaxPerPurchase || seed.Price < 0) return SeedBuyBlock.Invalid;
            if (!seed.IsVisible) return SeedBuyBlock.Hidden;
            if (!IsUnlocked(seed, data)) return SeedBuyBlock.Locked;
            if ((long)seed.Price * quantity > data.player.gold) return SeedBuyBlock.NotEnoughGold;
            return SeedBuyBlock.None;
        }
    }
}
