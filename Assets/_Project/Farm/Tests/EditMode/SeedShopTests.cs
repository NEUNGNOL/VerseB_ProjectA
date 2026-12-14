using System.Collections.Generic;
using NUnit.Framework;
using ProjectA.Data.Save;
using UnityEditor;
using UnityEngine;

namespace ProjectA.Farm.Tests
{
    /// <summary>씨앗 Master 데이터 검사·상점 목록·페이지 계산·구매 가능 판정·씨앗 가방 집계.</summary>
    public class SeedShopTests
    {
        private const string DatabasePath = "Assets/_Project/Farm/Data/SeedDatabase.asset";
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private SeedData Seed(string id, int price = 10, int order = 0, int level = 0, bool visible = true,
            int growth = 30, int harvest = 1, string crop = "ing_x", string name = "씨앗")
        {
            var s = ScriptableObject.CreateInstance<SeedData>();
            s.EditorInitialize(id, name, "");
            s.EditorSetup(crop, price, growth, harvest, order,
                level > 1 ? SeedUnlockCondition.Level(level) : SeedUnlockCondition.Always, visible, 99);
            created.Add(s);
            return s;
        }

        private SeedDatabase Db(params SeedData[] seeds)
        {
            var db = ScriptableObject.CreateInstance<SeedDatabase>();
            db.EditorSetSeeds(new List<SeedData>(seeds));
            created.Add(db);
            return db;
        }

        private static SaveData Data(int gold, int level = 1)
        {
            var d = SaveData.CreateNew();
            d.player.gold = gold;
            d.player.masteryLevel = level;
            return d;
        }

        // ---------- 페이지 ----------
        [TestCase(0, 1)] [TestCase(1, 1)] [TestCase(12, 1)] [TestCase(13, 2)] [TestCase(24, 2)] [TestCase(25, 3)]
        public void PageCount_FromItemCount(int items, int pages) => Assert.AreEqual(pages, SeedShopRules.PageCount(items, 12));

        [Test]
        public void ClampPage_MovesToValidPageWhenItemsShrink()
        {
            Assert.AreEqual(0, SeedShopRules.ClampPage(2, 10, 12));
            Assert.AreEqual(1, SeedShopRules.ClampPage(5, 20, 12));
            Assert.AreEqual(0, SeedShopRules.ClampPage(-1, 20, 12));
            Assert.AreEqual(0, SeedShopRules.ClampPage(3, 0, 12));
        }

        // ---------- 상점 목록 ----------
        [Test]
        public void ShopSeeds_HiddenExcluded_SortedByDisplayOrder()
        {
            var db = Db(Seed("seed_c", order: 30), Seed("seed_a", order: 10), Seed("seed_h", order: 5, visible: false), Seed("seed_b", order: 10));
            var shop = db.GetShopSeeds();
            CollectionAssert.AreEqual(new[] { "seed_a", "seed_b", "seed_c" }, shop.ConvertAll(s => s.Id));
            Assert.AreEqual(4, db.GetAllSorted().Count, "숨긴 씨앗도 전체 목록(씨앗 가방용)에는 남는다");
            Assert.IsNotNull(db.Find("seed_h"));
            Assert.IsNull(db.Find("seed_removed"));
        }

        [Test]
        public void ShopSeeds_EmptyDatabase_NoError()
        {
            var db = Db();
            Assert.AreEqual(0, db.GetShopSeeds().Count);
            Assert.AreEqual(0, db.Validate().Count);
        }

        // ---------- 데이터 검사 ----------
        [Test]
        public void Validate_FindsDuplicateIdsAndInvalidValues()
        {
            var db = Db(Seed("seed_a"), Seed("seed_a"), Seed("", name: ""), Seed("seed_bad", price: -1, crop: ""), null);
            var errors = db.Validate();
            Assert.IsTrue(errors.Exists(e => e.Contains("ID 중복")), string.Join("\n", errors));
            Assert.IsTrue(errors.Exists(e => e.Contains("고유 ID가 비어")));
            Assert.IsTrue(errors.Exists(e => e.Contains("이름이 비어")));
            Assert.IsTrue(errors.Exists(e => e.Contains("가격")));
            Assert.IsTrue(errors.Exists(e => e.Contains("작물 ID")));
            Assert.IsTrue(errors.Exists(e => e.Contains("칸이 비어")));
        }

        [Test]
        public void ProjectDatabase_PassesValidation()
        {
            var db = AssetDatabase.LoadAssetAtPath<SeedDatabase>(DatabasePath);
            Assert.IsNotNull(db, "씨앗 데이터 에셋이 없습니다: " + DatabasePath);
            var errors = db.Validate();
            Assert.AreEqual(0, errors.Count, string.Join("\n", errors));
            Assert.Greater(db.GetShopSeeds().Count, 12, "페이지 이동 확인용으로 12개보다 많아야 한다");
        }

        // ---------- 구매 가능 판정 ----------
        [Test]
        public void Check_AllReasons()
        {
            var seed = Seed("seed_a", price: 20);
            Assert.AreEqual(SeedBuyBlock.None, SeedShopRules.Check(seed, Data(100), 5));
            Assert.AreEqual(SeedBuyBlock.NotEnoughGold, SeedShopRules.Check(seed, Data(99), 5));
            Assert.AreEqual(SeedBuyBlock.Invalid, SeedShopRules.Check(seed, Data(100), 0));
            Assert.AreEqual(SeedBuyBlock.Invalid, SeedShopRules.Check(seed, Data(100), 100));
            Assert.AreEqual(SeedBuyBlock.Invalid, SeedShopRules.Check(null, Data(100), 1));
            Assert.AreEqual(SeedBuyBlock.Hidden, SeedShopRules.Check(Seed("seed_h", visible: false), Data(100), 1));
            var locked = Seed("seed_l", price: 10, level: 3);
            Assert.AreEqual(SeedBuyBlock.Locked, SeedShopRules.Check(locked, Data(100, level: 2), 1));
            Assert.AreEqual(SeedBuyBlock.None, SeedShopRules.Check(locked, Data(100, level: 3), 1));
        }

        [Test]
        public void MaxAffordable_LimitedByGoldAndPurchaseLimit()
        {
            var seed = Seed("seed_a", price: 20);
            Assert.AreEqual(1, SeedShopRules.MaxAffordable(seed, 0));
            Assert.AreEqual(4, SeedShopRules.MaxAffordable(seed, 99));
            Assert.AreEqual(99, SeedShopRules.MaxAffordable(seed, int.MaxValue / 2));
            Assert.AreEqual(99, SeedShopRules.MaxAffordable(Seed("seed_free", price: 0), 0));
            Assert.AreEqual(1, SeedShopRules.ClampQuantity(seed, -5));
            Assert.AreEqual(99, SeedShopRules.ClampQuantity(seed, 500));
        }

        // ---------- 씨앗 가방 (Save 데이터는 ID로만 참조) ----------
        [Test]
        public void Inventory_KeepsHiddenAndRemovedSeeds_IgnoresOtherItems()
        {
            var db = Db(Seed("seed_b", order: 20), Seed("seed_a", order: 10), Seed("seed_h", order: 30, visible: false));
            var d = Data(0);
            d.inventory.items.Add(new ItemStack { itemId = "seed_b", count = 2 });
            d.inventory.items.Add(new ItemStack { itemId = "seed_h", count = 1 });
            d.inventory.items.Add(new ItemStack { itemId = "seed_removed", count = 4 });
            d.inventory.items.Add(new ItemStack { itemId = "ing_tomato", count = 9 });
            d.inventory.items.Add(new ItemStack { itemId = "seed_a", count = 0 });

            var list = SeedInventory.Collect(d, db);
            CollectionAssert.AreEqual(new[] { "seed_b", "seed_h", "seed_removed" }, list.ConvertAll(x => x.id));
            Assert.IsNull(list[2].seed, "데이터에서 지운 씨앗은 seed=null 로 남는다");
            Assert.AreEqual(7, SeedInventory.CountSeeds(d, db, out int kinds));
            Assert.AreEqual(3, kinds);
        }

        // ---------- 씨앗 창고 (상점 구매와 같은 Save 데이터 공유) ----------
        [Test]
        public void Warehouse_ShowsPurchasedSeedsWithSummedCount()
        {
            var db = Db(Seed("seed_potato", price: 10, order: 10), Seed("seed_carrot", order: 20));
            var s = SeedPurchaseTests.NewService(1000, out _);
            Assert.AreEqual(0, SeedInventory.Collect(s.Data, db).Count, "산 게 없으면 비어 있다 (기본 지급 없음)");

            s.Purchase("seed_potato", 10, 5);
            var list = SeedInventory.Collect(s.Data, db);
            Assert.AreEqual(1, list.Count, "산 씨앗만 표시");
            Assert.AreEqual(5, list[0].count);

            s.Purchase("seed_potato", 10, 3);
            Assert.AreEqual(8, SeedInventory.Collect(s.Data, db)[0].count, "같은 씨앗은 수량 합산");
            Assert.AreEqual(8, SeedInventory.GetCount(s.Data, "seed_potato"));
        }

        [Test]
        public void Inventory_GetCount_SumsDuplicateStacks()
        {
            var d = Data(0);
            d.inventory.items.Add(new ItemStack { itemId = "seed_a", count = 2 });
            d.inventory.items.Add(new ItemStack { itemId = "seed_a", count = 3 });
            d.inventory.items.Add(new ItemStack { itemId = "seed_a", count = -1 });
            Assert.AreEqual(5, SeedInventory.GetCount(d, "seed_a"));
            Assert.AreEqual(1, SeedInventory.Collect(d, Db(Seed("seed_a"))).Count);
        }

        [Test]
        public void ElementIconSet_FindsEntryByElement()
        {
            var set = ScriptableObject.CreateInstance<ElementIconSet>();
            created.Add(set);
            set.EditorSet(new List<ElementIconSet.Entry> { new ElementIconSet.Entry { element = CropElement.Earth, displayName = "흙" } });
            Assert.AreEqual("흙", set.Get(CropElement.Earth).displayName);
            Assert.IsNull(set.Get(CropElement.Fire));
            Assert.AreEqual(CropElement.None, Seed("seed_new").CropElement, "새 씨앗의 기본 속성은 None");
        }

        [Test]
        public void ProjectSeeds_AllHaveElementIcon()
        {
            var db = AssetDatabase.LoadAssetAtPath<SeedDatabase>(DatabasePath);
            var set = AssetDatabase.LoadAssetAtPath<ElementIconSet>("Assets/_Project/Farm/Data/ElementIconSet.asset");
            Assert.IsNotNull(set, "ElementIconSet 에셋");
            foreach (var seed in db.GetAllSorted())
                if (seed.CropElement != CropElement.None)
                    Assert.IsNotNull(set.Get(seed.CropElement), seed.Id + " 속성 아이콘 없음");
        }
    }
}
