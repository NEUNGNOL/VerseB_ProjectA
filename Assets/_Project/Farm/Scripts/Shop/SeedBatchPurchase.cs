using System.Collections.Generic;
using ProjectA.Data.Save;
using ProjectA.Save;

namespace ProjectA.Farm
{
    public enum BatchPurchaseResult { Success, Empty, Invalid, Hidden, Locked, NotEnoughGold, SaveFailed }

    /// <summary>장바구니 검사 결과.</summary>
    public struct CartCheck
    {
        public BatchPurchaseResult block;
        /// <summary>문제가 된 씨앗 (block이 Invalid/Hidden/Locked일 때)</summary>
        public string seedId;
        public long total;
        public int gold;
        public long Shortage => total > gold ? total - gold : 0;
        public bool CanBuy => block == BatchPurchaseResult.Success;
    }

    /// <summary>이번 구매로 받은 씨앗 한 종류 (획득 팝업용, 누적 보유 수량이 아님).</summary>
    public readonly struct PurchasedSeed
    {
        public readonly SeedData seed;
        public readonly int quantity;
        public PurchasedSeed(SeedData seed, int quantity) { this.seed = seed; this.quantity = quantity; }
    }

    /// <summary>
    /// 장바구니 일괄 구매. 골드 차감과 씨앗 지급을 한 번의 저장으로 처리한다.
    /// 1) 모든 씨앗 검사(판매·해금·수량) 2) 전체 가격 3) 골드 확인 4) 골드 차감 + 씨앗 추가 5) 저장.
    /// 저장에 실패하면 골드와 씨앗을 모두 구매 전으로 되돌린다 (골드만 빠지거나 일부만 들어가는 일 없음).
    /// 씨앗 상점과 씨앗 창고가 같은 Save 데이터(inventory.items)를 쓴다.
    /// </summary>
    public static class SeedBatchPurchase
    {
        /// <summary>장바구니 전체를 검사한다 (UI 버튼 상태와 구매 직전 재검증에 같이 쓴다).</summary>
        public static CartCheck Check(PurchaseCart cart, SeedDatabase database, SaveData data)
        {
            var r = new CartCheck { block = BatchPurchaseResult.Success, gold = data != null ? data.player.gold : 0 };
            if (cart == null || cart.IsEmpty) { r.block = BatchPurchaseResult.Empty; return r; }
            foreach (var line in cart.Lines)
            {
                var seed = database != null ? database.Find(line.seedId) : null;
                var block = CheckLine(seed, line.quantity, data);
                if (block != BatchPurchaseResult.Success)
                {
                    r.block = block;
                    r.seedId = line.seedId;
                    return r;
                }
                r.total += (long)seed.Price * line.quantity;
            }
            if (r.total > r.gold) r.block = BatchPurchaseResult.NotEnoughGold;
            return r;
        }

        /// <summary>씨앗 한 줄 검사 (골드 제외).</summary>
        public static BatchPurchaseResult CheckLine(SeedData seed, int quantity, SaveData data)
        {
            if (seed == null || data == null) return BatchPurchaseResult.Invalid;
            if (!seed.IsVisible) return BatchPurchaseResult.Hidden;
            if (!SeedShopRules.IsUnlocked(seed, data)) return BatchPurchaseResult.Locked;
            if (quantity < 1 || quantity > seed.MaxPerPurchase) return BatchPurchaseResult.Invalid;
            return BatchPurchaseResult.Success;
        }

        /// <summary>장바구니 전체 가격 (데이터에 없는 씨앗은 0).</summary>
        public static long Total(PurchaseCart cart, SeedDatabase database)
        {
            long total = 0;
            if (cart == null || database == null) return 0;
            foreach (var line in cart.Lines)
            {
                var seed = database.Find(line.seedId);
                if (seed != null) total += (long)seed.Price * line.quantity;
            }
            return total;
        }

        /// <summary>
        /// MAX 버튼 수량: 다른 씨앗의 구매 예정 금액을 뺀 남은 골드로 살 수 있는 최대 수량.
        /// 1회 구매 제한(Max Per Purchase)을 넘지 않고, 최소 1이다.
        /// </summary>
        public static int MaxQuantity(PurchaseCart cart, SeedDatabase database, string seedId, int gold)
        {
            var seed = database != null ? database.Find(seedId) : null;
            if (seed == null) return 1;
            if (seed.Price <= 0) return seed.MaxPerPurchase;
            long others = Total(cart, database) - (long)seed.Price * cart.GetQuantity(seedId);
            long left = gold - others;
            if (left < seed.Price) return 1;
            long n = left / seed.Price;
            return (int)System.Math.Min(System.Math.Max(1, n), seed.MaxPerPurchase);
        }

        /// <summary>
        /// 일괄 구매. 성공하면 purchased에 이번에 받은 씨앗(종류별 수량)을 담는다.
        /// 검사에 실패하거나 저장에 실패하면 Save 데이터는 그대로다.
        /// 주의: SaveService의 DataChanged 이벤트는 울리지 않으므로, 화면은 호출한 쪽에서 갱신한다.
        /// </summary>
        public static BatchPurchaseResult Execute(SaveService save, PurchaseCart cart, SeedDatabase database, List<PurchasedSeed> purchased)
        {
            purchased?.Clear();
            if (save == null || save.Data == null) return BatchPurchaseResult.Invalid;
            var check = Check(cart, database, save.Data);
            if (!check.CanBuy) return check.block;
            if (save.IsWriteBlocked) return BatchPurchaseResult.SaveFailed;

            var data = save.Data;
            var items = data.inventory.items;
            int goldBefore = data.player.gold;
            var touched = new List<(ItemStack stack, bool created, int countBefore)>();
            var result = new List<PurchasedSeed>();

            data.player.gold = (int)(goldBefore - check.total);
            foreach (var line in cart.Lines)
            {
                var seed = database.Find(line.seedId);
                var stack = items.Find(s => s != null && s.itemId == line.seedId);
                bool created = stack == null;
                if (created)
                {
                    stack = new ItemStack { itemId = line.seedId, count = 0 };
                    items.Add(stack);
                }
                touched.Add((stack, created, stack.count));
                stack.count = (int)System.Math.Min((long)stack.count + line.quantity, int.MaxValue);
                result.Add(new PurchasedSeed(seed, line.quantity));
            }

            if (!save.Save())
            {
                // 하나라도 실패하면 전부 되돌린다.
                data.player.gold = goldBefore;
                for (int i = touched.Count - 1; i >= 0; i--)
                {
                    var t = touched[i];
                    if (t.created) items.Remove(t.stack);
                    else t.stack.count = t.countBefore;
                }
                return BatchPurchaseResult.SaveFailed;
            }
            purchased?.AddRange(result);
            return BatchPurchaseResult.Success;
        }
    }
}
