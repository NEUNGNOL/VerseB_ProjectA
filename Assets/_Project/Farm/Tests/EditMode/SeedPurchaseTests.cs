using NUnit.Framework;
using ProjectA.Save;

namespace ProjectA.Farm.Tests
{
    /// <summary>SaveService.Purchase: 골드 차감·인벤토리 저장·부족 시 차단·저장 실패 시 되돌리기.</summary>
    public class SeedPurchaseTests
    {
        internal sealed class MemoryStore : ISaveStore
        {
            public string Raw;
            public bool FailWrite;
            public int Writes;
            public bool HasData() => Raw != null;
            public bool TryRead(out string raw, out string error) { raw = Raw; error = null; return true; }
            public bool TryWrite(string raw, out string error)
            {
                if (FailWrite) { error = "쓰기 실패(테스트)"; return false; }
                Raw = raw; Writes++; error = null; return true;
            }
            public bool TryBackup(string raw, out string error) { error = null; return true; }
            public void Delete() => Raw = null;
        }

        internal static SaveService NewService(int gold, out MemoryStore store)
        {
            store = new MemoryStore();
            var service = new SaveService(store);
            service.Load();
            service.Data.player.gold = gold;
            return service;
        }

        [Test]
        public void Purchase_DeductsGoldAndAddsSeeds()
        {
            var s = NewService(1000, out var store);
            Assert.AreEqual(PurchaseResult.Success, s.Purchase("seed_corn", 20, 15));
            Assert.AreEqual(700, s.Data.player.gold);
            Assert.AreEqual(15, s.GetItemCount("seed_corn"));
            Assert.AreEqual(1, store.Writes);
        }

        [Test]
        public void Purchase_SameSeedTwice_Stacks()
        {
            var s = NewService(1000, out _);
            s.Purchase("seed_corn", 20, 5);
            s.Purchase("seed_corn", 20, 7);
            Assert.AreEqual(12, s.GetItemCount("seed_corn"));
            Assert.AreEqual(1, s.Data.inventory.items.Count);
        }

        [Test]
        public void Purchase_NotEnoughGold_ChangesNothing()
        {
            var s = NewService(100, out var store);
            Assert.AreEqual(PurchaseResult.NotEnoughGold, s.Purchase("seed_tomato", 80, 2));
            Assert.AreEqual(100, s.Data.player.gold);
            Assert.AreEqual(0, s.GetItemCount("seed_tomato"));
            Assert.AreEqual(0, store.Writes);
        }

        [Test]
        public void Purchase_ExactGold_Succeeds()
        {
            var s = NewService(160, out _);
            Assert.AreEqual(PurchaseResult.Success, s.Purchase("seed_tomato", 80, 2));
            Assert.AreEqual(0, s.Data.player.gold);
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void Purchase_InvalidQuantity_Rejected(int quantity)
        {
            var s = NewService(1000, out _);
            Assert.AreEqual(PurchaseResult.InvalidRequest, s.Purchase("seed_corn", 20, quantity));
            Assert.AreEqual(1000, s.Data.player.gold);
        }

        [Test]
        public void Purchase_SaveFails_RollsBack()
        {
            var s = NewService(1000, out var store);
            s.Purchase("seed_corn", 20, 5);
            store.FailWrite = true;
            Assert.AreEqual(PurchaseResult.SaveFailed, s.Purchase("seed_corn", 20, 5));
            Assert.AreEqual(PurchaseResult.SaveFailed, s.Purchase("seed_potato", 40, 1));
            Assert.AreEqual(900, s.Data.player.gold);
            Assert.AreEqual(5, s.GetItemCount("seed_corn"));
            Assert.AreEqual(0, s.GetItemCount("seed_potato"));
        }

        [Test]
        public void Purchase_IsSavedAndReloaded()
        {
            var s = NewService(500, out var store);
            s.Purchase("seed_carrot", 30, 3);
            var reloaded = new SaveService(store);
            Assert.AreEqual(SaveLoadStatus.Loaded, reloaded.Load());
            Assert.AreEqual(410, reloaded.Data.player.gold);
            Assert.AreEqual(3, reloaded.GetItemCount("seed_carrot"));
        }
    }
}
