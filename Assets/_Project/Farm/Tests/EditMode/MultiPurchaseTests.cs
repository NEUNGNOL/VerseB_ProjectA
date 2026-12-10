using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace ProjectA.Farm.Tests
{
    /// <summary>장바구니(구매 예정 목록) · 일괄 구매 · MAX 수량 · 획득 목록 합산.</summary>
    public class MultiPurchaseTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private SeedData Seed(string id, int price, int level = 0, bool visible = true, int maxPerPurchase = 99)
        {
            var s = ScriptableObject.CreateInstance<SeedData>();
            s.EditorInitialize(id, id, "");
            s.EditorSetup("ing_x", price, 30, 1, 0,
                level > 1 ? SeedUnlockCondition.Level(level) : SeedUnlockCondition.Always, visible, maxPerPurchase);
            created.Add(s);
            return s;
        }

        private SeedDatabase Db()
        {
            var db = ScriptableObject.CreateInstance<SeedDatabase>();
            db.EditorSetSeeds(new List<SeedData>
            {
                Seed("seed_potato", 10), Seed("seed_corn", 20), Seed("seed_tomato", 50),
                Seed("seed_gold", 100, level: 5), Seed("seed_hidden", 10, visible: false), Seed("seed_limit", 5, maxPerPurchase: 3),
            });
            created.Add(db);
            return db;
        }

        // ---------- 장바구니 ----------
        [Test]
        public void Cart_ToggleAddsWithQuantityOne_AndRemovesOnSecondClick()
        {
            var cart = new PurchaseCart();
            Assert.IsTrue(cart.Toggle("seed_potato"));
            Assert.AreEqual(1, cart.GetQuantity("seed_potato"));
            Assert.IsTrue(cart.Toggle("seed_corn"));
            Assert.AreEqual(2, cart.Count, "다른 씨앗을 골라도 기존 선택 유지");
            Assert.IsFalse(cart.Toggle("seed_potato"));
            Assert.IsFalse(cart.Contains("seed_potato"));
            Assert.IsTrue(cart.Contains("seed_corn"));
        }

        [Test]
        public void Cart_NoLimitOnKinds_AndQuantityAtLeastOne()
        {
            var cart = new PurchaseCart();
            for (int i = 0; i < 40; i++) cart.Add("seed_" + i);
            Assert.AreEqual(40, cart.Count);
            cart.SetQuantity("seed_3", 0);
            Assert.AreEqual(1, cart.GetQuantity("seed_3"));
            cart.SetQuantity("seed_3", 7);
            Assert.AreEqual(7, cart.GetQuantity("seed_3"));
        }

        [Test]
        public void Cart_ChangedFiresOnEveryEdit()
        {
            var cart = new PurchaseCart();
            int n = 0;
            cart.Changed += () => n++;
            cart.Add("a"); cart.Add("a"); cart.SetQuantity("a", 3); cart.SetQuantity("a", 3); cart.Remove("a"); cart.Clear();
            Assert.AreEqual(3, n, "추가·수량 변경·삭제만 (중복·변화 없음 제외)");
        }

        // ---------- 검사·전체 가격 ----------
        [Test]
        public void Check_TotalIsSumOfPriceTimesQuantity()
        {
            var db = Db();
            var cart = new PurchaseCart();
            cart.Add("seed_potato", 3); cart.Add("seed_corn", 2); cart.Add("seed_tomato", 1);
            var s = SeedPurchaseTests.NewService(1000, out _);
            var check = SeedBatchPurchase.Check(cart, db, s.Data);
            Assert.AreEqual(10 * 3 + 20 * 2 + 50, check.total);
            Assert.IsTrue(check.CanBuy);
            Assert.AreEqual(check.total, SeedBatchPurchase.Total(cart, db));
        }

        [Test]
        public void Check_BlocksEmpty_NotEnoughGold_Locked_Hidden_OverLimit()
        {
            var db = Db();
            var s = SeedPurchaseTests.NewService(100, out _);
            var cart = new PurchaseCart();
            Assert.AreEqual(BatchPurchaseResult.Empty, SeedBatchPurchase.Check(cart, db, s.Data).block);

            cart.Add("seed_tomato", 3);
            var shortCheck = SeedBatchPurchase.Check(cart, db, s.Data);
            Assert.AreEqual(BatchPurchaseResult.NotEnoughGold, shortCheck.block);
            Assert.AreEqual(50, shortCheck.Shortage);

            cart.Clear(); cart.Add("seed_gold");
            Assert.AreEqual(BatchPurchaseResult.Locked, SeedBatchPurchase.Check(cart, db, s.Data).block);
            cart.Clear(); cart.Add("seed_hidden");
            Assert.AreEqual(BatchPurchaseResult.Hidden, SeedBatchPurchase.Check(cart, db, s.Data).block);
            cart.Clear(); cart.Add("seed_limit", 4);
            Assert.AreEqual(BatchPurchaseResult.Invalid, SeedBatchPurchase.Check(cart, db, s.Data).block);
            cart.Clear(); cart.Add("seed_unknown");
            Assert.AreEqual(BatchPurchaseResult.Invalid, SeedBatchPurchase.Check(cart, db, s.Data).block);
        }

        [Test]
        public void MaxQuantity_CountsOtherSelectedSeeds()
        {
            var db = Db();
            var cart = new PurchaseCart();
            cart.Add("seed_potato", 1); cart.Add("seed_corn", 10); // 다른 씨앗 예정 금액 200
            Assert.AreEqual(30, SeedBatchPurchase.MaxQuantity(cart, db, "seed_potato", 500), "(500 - 200) / 10");
            Assert.AreEqual(3, SeedBatchPurchase.MaxQuantity(cart, db, "seed_limit", 10000), "1회 구매 제한");
            Assert.AreEqual(1, SeedBatchPurchase.MaxQuantity(cart, db, "seed_potato", 150), "남는 골드가 없어도 최소 1");
        }

        // ---------- 일괄 구매 ----------
        [Test]
        public void Execute_DeductsTotalOnce_AddsAllSeeds_SavesOnce()
        {
            var db = Db();
            var s = SeedPurchaseTests.NewService(1000, out var store);
            s.Purchase("seed_potato", 0, 10); // 기존 보유 10
            int writes = store.Writes;
            var cart = new PurchaseCart();
            cart.Add("seed_potato", 5); cart.Add("seed_corn", 2); cart.Add("seed_tomato", 1);
            var got = new List<PurchasedSeed>();
            Assert.AreEqual(BatchPurchaseResult.Success, SeedBatchPurchase.Execute(s, cart, db, got));
            Assert.AreEqual(1000 - (50 + 40 + 50), s.Data.player.gold);
            Assert.AreEqual(15, s.GetItemCount("seed_potato"), "누적 보유");
            Assert.AreEqual(2, s.GetItemCount("seed_corn"));
            Assert.AreEqual(1, s.GetItemCount("seed_tomato"));
            Assert.AreEqual(writes + 1, store.Writes, "저장은 한 번");
            Assert.AreEqual(3, got.Count);
            Assert.AreEqual(5, got.Find(p => p.seed.Id == "seed_potato").quantity, "획득 수량은 이번 구매분");
        }

        [Test]
        public void Execute_NotEnoughGold_ChangesNothing()
        {
            var db = Db();
            var s = SeedPurchaseTests.NewService(99, out var store); // 필요 100 G
            var cart = new PurchaseCart();
            cart.Add("seed_potato", 5); cart.Add("seed_tomato", 1);
            var got = new List<PurchasedSeed>();
            Assert.AreEqual(BatchPurchaseResult.NotEnoughGold, SeedBatchPurchase.Execute(s, cart, db, got));
            Assert.AreEqual(99, s.Data.player.gold);
            Assert.AreEqual(0, s.GetItemCount("seed_potato"));
            Assert.AreEqual(0, store.Writes);
            Assert.AreEqual(0, got.Count);
        }

        [Test]
        public void Execute_OneLockedSeed_BuysNothing()
        {
            var db = Db();
            var s = SeedPurchaseTests.NewService(10000, out _);
            var cart = new PurchaseCart();
            cart.Add("seed_potato", 1); cart.Add("seed_gold", 1);
            Assert.AreEqual(BatchPurchaseResult.Locked, SeedBatchPurchase.Execute(s, cart, db, null));
            Assert.AreEqual(10000, s.Data.player.gold, "일부만 사지 않는다");
            Assert.AreEqual(0, s.GetItemCount("seed_potato"));
        }

        [Test]
        public void Execute_SaveFails_RollsBackGoldAndAllSeeds()
        {
            var db = Db();
            var s = SeedPurchaseTests.NewService(1000, out var store);
            s.Purchase("seed_corn", 0, 4);
            store.FailWrite = true;
            var cart = new PurchaseCart();
            cart.Add("seed_potato", 5); cart.Add("seed_corn", 2);
            var got = new List<PurchasedSeed>();
            Assert.AreEqual(BatchPurchaseResult.SaveFailed, SeedBatchPurchase.Execute(s, cart, db, got));
            Assert.AreEqual(1000, s.Data.player.gold);
            Assert.AreEqual(0, s.GetItemCount("seed_potato"));
            Assert.AreEqual(4, s.GetItemCount("seed_corn"));
            Assert.IsNull(s.Data.inventory.items.Find(i => i.itemId == "seed_potato"), "새로 만든 칸도 지운다");
            Assert.AreEqual(0, got.Count);
            Assert.AreEqual(2, cart.Count, "실패하면 장바구니는 그대로");
        }

        [Test]
        public void Execute_BoughtSeedsShowInWarehouse()
        {
            var db = Db();
            var s = SeedPurchaseTests.NewService(1000, out _);
            var cart = new PurchaseCart();
            cart.Add("seed_potato", 5); cart.Add("seed_corn", 3);
            SeedBatchPurchase.Execute(s, cart, db, null);
            var owned = SeedInventory.Collect(s.Data, db);
            Assert.AreEqual(5, owned.Find(o => o.id == "seed_potato").count);
            Assert.AreEqual(3, owned.Find(o => o.id == "seed_corn").count);
        }

        // ---------- 획득 목록 ----------
        [Test]
        public void Acquisition_MergesSameIdIntoOneEntry()
        {
            var merged = AcquisitionPopup.Merge(new[]
            {
                new AcquisitionPopup.Entry("seed_potato", "감자", null, 5),
                new AcquisitionPopup.Entry("seed_corn", "옥수수", null, 2),
                new AcquisitionPopup.Entry("seed_potato", "감자", null, 3),
                new AcquisitionPopup.Entry("seed_zero", "없음", null, 0),
            });
            Assert.AreEqual(2, merged.Count);
            Assert.AreEqual("seed_potato", merged[0].id);
            Assert.AreEqual(8, merged[0].quantity);
        }
    }
}
