using System.Collections.Generic;
using Farm.Integration;
using Farm.Restaurant;
using NUnit.Framework;
using ProjectA.Data.Save;
using ProjectA.Save;
using static Farm.Tests.TestFixtureData;

namespace Farm.Tests
{
    /// <summary>창고 연동: InventoryWarehouse(가짜 저장소) + SaveServiceInventoryStore(가짜 세이브 파일).</summary>
    public class WarehouseTests
    {
        /// <summary>아이템 ID별 개수를 메모리에 두는 가짜 저장소. failSave를 켜면 저장 실패를 흉내 낸다.</summary>
        private class FakeStore : IInventoryStore
        {
            public readonly Dictionary<string, int> Items = new Dictionary<string, int>();
            public bool failSave;
            public int saveCount;

            public bool IsAvailable => true;

            public int GetCount(string itemId) => Items.TryGetValue(itemId, out var n) ? n : 0;

            public bool TryApply(IReadOnlyDictionary<string, int> deltas)
            {
                foreach (var d in deltas) if (GetCount(d.Key) + d.Value < 0) return false;
                if (failSave) return false;
                foreach (var d in deltas) Items[d.Key] = GetCount(d.Key) + d.Value;
                saveCount++;
                return true;
            }
        }

        /// <summary>문자열만 들고 있는 가짜 세이브 파일. failWrite를 켜면 쓰기 실패.</summary>
        private class FakeSaveStore : ISaveStore
        {
            public string raw;
            public bool failWrite;

            public bool HasData() => raw != null;

            public bool TryRead(out string r, out string error)
            {
                r = raw;
                error = null;
                return raw != null;
            }

            public bool TryWrite(string r, out string error)
            {
                error = failWrite ? "쓰기 실패 (테스트)" : null;
                if (!failWrite) raw = r;
                return !failWrite;
            }

            public bool TryBackup(string r, out string error)
            {
                error = null;
                return true;
            }

            public void Delete() => raw = null;
        }

        private TestFixtureData d;
        private FakeStore store;
        private InventoryWarehouse warehouse;

        [SetUp]
        public void SetUp()
        {
            d = new TestFixtureData();
            store = new FakeStore();
            store.Items["ing_potato"] = 7;
            store.Items["ing_tomato"] = 3;
            warehouse = new InventoryWarehouse(store);
        }

        [TearDown] public void TearDown() => d.Dispose();

        // ---------- InventoryWarehouse ----------

        [Test]
        public void 아이템ID가_비어있으면_ing_붙인_id로_찾는다()
        {
            Assert.AreEqual("ing_potato", d.Potato.InventoryItemId);
            Assert.AreEqual(7, warehouse.GetCount(d.Potato));
            Assert.AreEqual(3, warehouse.GetCount(d.Tomato));
        }

        [Test]
        public void 쓰면_창고에서_실제로_빠진다()
        {
            Assert.IsTrue(warehouse.TryConsume(Pick(Amt(d.Potato, 2), Amt(d.Tomato, 1))));
            Assert.AreEqual(5, store.Items["ing_potato"]);
            Assert.AreEqual(2, store.Items["ing_tomato"]);
            Assert.AreEqual(1, store.saveCount); // 여러 재료도 저장은 한 번
        }

        [Test]
        public void 하나라도_모자라면_아무것도_안뺀다()
        {
            Assert.IsFalse(warehouse.TryConsume(Pick(Amt(d.Potato, 1), Amt(d.Tomato, 4))));
            Assert.AreEqual(7, store.Items["ing_potato"]);
            Assert.AreEqual(3, store.Items["ing_tomato"]);
        }

        [Test]
        public void 저장에_실패하면_개수가_그대로()
        {
            store.failSave = true;
            Assert.IsFalse(warehouse.TryConsume(Pick(Amt(d.Potato, 1))));
            Assert.AreEqual(7, warehouse.GetCount(d.Potato));
        }

        [Test]
        public void 바뀔때마다_Changed_이벤트()
        {
            int n = 0;
            warehouse.Changed += () => n++;
            warehouse.TryConsume(Pick(Amt(d.Potato, 1)));
            warehouse.Add(d.Potato, 1);
            warehouse.TryConsume(Pick(Amt(d.Potato, 100))); // 실패는 이벤트 없음
            Assert.AreEqual(2, n);
        }

        [Test]
        public void 트레이에_남은_재료는_영업끝에_창고로_돌아온다()
        {
            var trays = new KitchenTrays(warehouse, new[] { d.Potato, d.Tomato }, 5);
            trays.RefillAll();
            Assert.AreEqual(2, warehouse.GetCount(d.Potato)); // 5개 트레이로
            Assert.AreEqual(0, warehouse.GetCount(d.Tomato)); // 3개 전부 트레이로

            trays.TryConsume(Pick(Amt(d.Potato, 1))); // 조리에 1개 사용
            Assert.AreEqual(7, trays.ReturnAll());    // 감자 4 + 토마토 3
            Assert.AreEqual(6, warehouse.GetCount(d.Potato));
            Assert.AreEqual(3, warehouse.GetCount(d.Tomato));
            Assert.AreEqual(0, trays.GetCount(d.Potato));
        }

        [Test]
        public void 돌려놓기에_실패하면_트레이에_남겨둔다()
        {
            var trays = new KitchenTrays(warehouse, new[] { d.Potato }, 5);
            trays.RefillAll();
            store.failSave = true;
            Assert.AreEqual(0, trays.ReturnAll());
            Assert.AreEqual(5, trays.GetCount(d.Potato));
        }

        // ---------- SaveServiceInventoryStore (게임 세이브) ----------

        private static SaveService LoadedSave(FakeSaveStore file, params (string id, int count)[] items)
        {
            var data = SaveData.CreateNew();
            foreach (var (id, count) in items) data.inventory.items.Add(new ItemStack { itemId = id, count = count });
            file.raw = SaveSerializer.Serialize(data);
            var save = new SaveService(file);
            Assert.AreEqual(SaveLoadStatus.Loaded, save.Load());
            return save;
        }

        [Test]
        public void 게임세이브_빼고_저장하고_0이면_칸을_지운다()
        {
            var file = new FakeSaveStore();
            var save = LoadedSave(file, ("ing_potato", 2), ("seed_potato", 4));
            var w = new InventoryWarehouse(new SaveServiceInventoryStore(save));

            Assert.IsTrue(w.TryConsume(Pick(Amt(d.Potato, 2))));
            Assert.AreEqual(0, save.GetItemCount("ing_potato"));
            Assert.IsNull(save.Data.inventory.items.Find(s => s.itemId == "ing_potato"));
            Assert.AreEqual(4, save.GetItemCount("seed_potato")); // 다른 아이템은 그대로

            // 파일에도 저장됐는지: 다시 불러와서 확인
            var reloaded = new SaveService(file);
            reloaded.Load();
            Assert.AreEqual(0, reloaded.GetItemCount("ing_potato"));
            Assert.AreEqual(4, reloaded.GetItemCount("seed_potato"));
        }

        [Test]
        public void 게임세이브_없는_재료를_넣으면_칸이_생긴다()
        {
            var save = LoadedSave(new FakeSaveStore());
            var w = new InventoryWarehouse(new SaveServiceInventoryStore(save));
            Assert.IsTrue(w.Add(d.Tomato, 3));
            Assert.AreEqual(3, save.GetItemCount("ing_tomato"));
        }

        [Test]
        public void 게임세이브_쓰기에_실패하면_되돌린다()
        {
            var file = new FakeSaveStore();
            var save = LoadedSave(file, ("ing_potato", 2), ("ing_tomato", 1));
            var w = new InventoryWarehouse(new SaveServiceInventoryStore(save));
            file.failWrite = true;

            Assert.IsFalse(w.TryConsume(Pick(Amt(d.Potato, 2), Amt(d.Tomato, 1))));
            Assert.AreEqual(2, save.GetItemCount("ing_potato")); // 지워졌던 칸도 돌아온다
            Assert.AreEqual(1, save.GetItemCount("ing_tomato"));
            Assert.AreEqual(2, save.Data.inventory.items.Count);

            Assert.IsFalse(w.Add(d.Potato, 5));
            Assert.AreEqual(2, save.GetItemCount("ing_potato"));
            Assert.AreEqual(2, save.Data.inventory.items.Count); // 새 칸이 남지 않는다
        }

        [Test]
        public void 게임세이브_모자라면_실패()
        {
            var save = LoadedSave(new FakeSaveStore(), ("ing_potato", 1));
            var w = new InventoryWarehouse(new SaveServiceInventoryStore(save));
            Assert.IsFalse(w.TryConsume(Pick(Amt(d.Potato, 2))));
            Assert.AreEqual(1, save.GetItemCount("ing_potato"));
        }
    }
}
