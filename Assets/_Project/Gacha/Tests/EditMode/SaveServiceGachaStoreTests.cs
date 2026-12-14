using System.Collections.Generic;
using Gacha.Core;
using Gacha.Integration;
using NUnit.Framework;
using ProjectA.Data.Save;
using ProjectA.Save;

namespace Gacha.Tests
{
    /// <summary>게임 세이브 연동: 진짜 SaveService + 문자열만 들고 있는 가짜 세이브 파일.</summary>
    public class SaveServiceGachaStoreTests
    {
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

        /// <summary>티켓 tickets장, 펫 칸 slots칸, 펫 없음(시작 펫 제거)인 세이브를 파일에 쓰고 불러온다.</summary>
        private static SaveService LoadedSave(FakeSaveStore file, int tickets, int slots)
        {
            var data = SaveData.CreateNew();
            data.pets.Clear();
            if (tickets > 0) data.inventory.items.Add(new ItemStack { itemId = GachaIds.TicketItemId, count = tickets });
            data.inventory.items.Add(new ItemStack { itemId = "seed_potato", count = 4 });
            file.raw = SaveSerializer.Serialize(data);
            var save = new SaveService(file);
            Assert.AreEqual(SaveLoadStatus.Loaded, save.Load());
            // 불러올 때 최소 9칸으로 맞추므로, 칸 수는 불러온 뒤 메모리에서 바꾼다.
            save.Data.player.slots.petSlots = slots;
            return save;
        }

        [Test]
        public void 커밋하면_티켓이_빠지고_펫이_파일에_남는다()
        {
            var file = new FakeSaveStore();
            var store = new SaveServiceGachaStore(LoadedSave(file, 12, 20));
            Assert.AreEqual(12, store.TicketCount);
            Assert.AreEqual(20, store.FreePetSlots);

            Assert.IsTrue(store.TryCommit(10, new List<string> { "pet_a", "pet_b", "pet_a" }));
            Assert.AreEqual(2, store.TicketCount);
            Assert.AreEqual(17, store.FreePetSlots);

            var reloaded = new SaveService(file);
            reloaded.Load();
            Assert.AreEqual(2, reloaded.GetItemCount(GachaIds.TicketItemId));
            Assert.AreEqual(4, reloaded.GetItemCount("seed_potato")); // 다른 아이템은 그대로
            Assert.AreEqual(3, reloaded.Data.pets.Count);
            Assert.AreEqual("pet_a", reloaded.Data.pets[0].petId);
            Assert.AreEqual(1, reloaded.Data.pets[0].level);
            Assert.AreEqual("", reloaded.Data.pets[0].assignment);
        }

        [Test]
        public void 같은_펫_여러마리는_instanceId가_다르다()
        {
            var save = LoadedSave(new FakeSaveStore(), 2, 9);
            var store = new SaveServiceGachaStore(save);
            Assert.IsTrue(store.TryCommit(2, new List<string> { "pet_a", "pet_a" }));
            Assert.AreNotEqual(save.Data.pets[0].instanceId, save.Data.pets[1].instanceId);
            Assert.IsFalse(string.IsNullOrEmpty(save.Data.pets[0].instanceId));
        }

        [Test]
        public void 티켓을_다_쓰면_인벤토리_칸이_지워진다()
        {
            var save = LoadedSave(new FakeSaveStore(), 1, 9);
            var store = new SaveServiceGachaStore(save);
            Assert.IsTrue(store.TryCommit(1, new List<string> { "pet_a" }));
            Assert.IsNull(save.Data.inventory.items.Find(s => s.itemId == GachaIds.TicketItemId));
        }

        [Test]
        public void 쓰기에_실패하면_티켓과_펫을_되돌린다()
        {
            var file = new FakeSaveStore();
            var save = LoadedSave(file, 1, 9);
            var store = new SaveServiceGachaStore(save);
            file.failWrite = true;

            Assert.IsFalse(store.TryCommit(1, new List<string> { "pet_a" }));
            Assert.AreEqual(1, store.TicketCount); // 0이 돼서 지워졌던 칸도 돌아온다
            Assert.AreEqual(0, save.Data.pets.Count);
            Assert.AreEqual(9, store.FreePetSlots);
        }

        [Test]
        public void 티켓이나_칸이_모자라면_아무것도_안_바꾼다()
        {
            var save = LoadedSave(new FakeSaveStore(), 3, 2);
            var store = new SaveServiceGachaStore(save);
            Assert.IsFalse(store.TryCommit(10, new List<string> { "pet_a" }));
            Assert.IsFalse(store.TryCommit(3, new List<string> { "pet_a", "pet_b", "pet_c" }));
            Assert.AreEqual(3, store.TicketCount);
            Assert.AreEqual(0, save.Data.pets.Count);
        }

        [Test]
        public void 티켓_지급과_실패시_되돌림()
        {
            var file = new FakeSaveStore();
            var save = LoadedSave(file, 0, 9);
            var store = new SaveServiceGachaStore(save);
            Assert.IsTrue(store.TryAddTickets(3));
            Assert.AreEqual(3, store.TicketCount);

            file.failWrite = true;
            Assert.IsFalse(store.TryAddTickets(3));
            Assert.AreEqual(3, store.TicketCount);
        }

        [Test]
        public void 손상된_세이브는_쓸_수_없다()
        {
            var file = new FakeSaveStore { raw = "{깨진 데이터" };
            var save = new SaveService(file);
            Assert.AreEqual(SaveLoadStatus.Corrupted, save.Load());
            var store = new SaveServiceGachaStore(save);
            Assert.IsFalse(store.IsAvailable);
            Assert.AreEqual(0, store.TicketCount);
            Assert.IsFalse(store.TryCommit(0, new List<string>()));
        }

        [Test]
        public void 새_게임에는_시작_펫_3마리가_있다()
        {
            var data = SaveData.CreateNew();
            Assert.AreEqual(3, data.pets.Count);
            CollectionAssert.AreEqual(SaveData.StarterPetIds, data.pets.ConvertAll(p => p.petId));
        }

        [Test]
        public void 새_게임은_펫_칸_9칸에_빈_칸_6칸()
        {
            var file = new FakeSaveStore { raw = SaveSerializer.Serialize(SaveData.CreateNew()) };
            var save = new SaveService(file);
            Assert.AreEqual(SaveLoadStatus.Loaded, save.Load());
            Assert.AreEqual(9, save.Data.player.slots.petSlots);
            Assert.AreEqual(6, new SaveServiceGachaStore(save).FreePetSlots);
        }

        [Test]
        public void 펫_칸이_8칸인_예전_세이브는_9칸으로_불러온다()
        {
            var data = SaveData.CreateNew();
            data.player.slots.petSlots = 8;
            var file = new FakeSaveStore { raw = SaveSerializer.Serialize(data) };
            var save = new SaveService(file);
            Assert.AreEqual(SaveLoadStatus.Loaded, save.Load());
            Assert.AreEqual(9, save.Data.player.slots.petSlots);
        }

        [Test]
        public void 펫을_돌려보내면_파일에서도_빠지고_칸이_빈다()
        {
            var file = new FakeSaveStore();
            var save = LoadedSave(file, 2, 9);
            var store = new SaveServiceGachaStore(save);
            Assert.IsTrue(store.TryCommit(2, new List<string> { "pet_a", "pet_b" }));
            string first = store.OwnedPets[0].InstanceId;
            Assert.AreEqual(7, store.FreePetSlots);

            Assert.IsTrue(store.TryRemovePet(first));
            Assert.AreEqual(8, store.FreePetSlots);
            Assert.AreEqual("pet_b", store.OwnedPets[0].PetId);

            var reloaded = new SaveService(file);
            reloaded.Load();
            Assert.AreEqual(1, reloaded.Data.pets.Count);
            Assert.AreEqual("pet_b", reloaded.Data.pets[0].petId);
        }

        [Test]
        public void 돌려보내기_저장에_실패하면_같은_자리로_되돌린다()
        {
            var file = new FakeSaveStore();
            var save = LoadedSave(file, 3, 9);
            var store = new SaveServiceGachaStore(save);
            Assert.IsTrue(store.TryCommit(3, new List<string> { "pet_a", "pet_b", "pet_c" }));
            string middle = store.OwnedPets[1].InstanceId;

            file.failWrite = true;
            Assert.IsFalse(store.TryRemovePet(middle));
            Assert.AreEqual(3, save.Data.pets.Count);
            Assert.AreEqual(middle, save.Data.pets[1].instanceId);
            Assert.IsFalse(store.TryRemovePet("없는_id"));
        }

        [Test]
        public void 보유_펫은_배치_정보와_함께_읽힌다()
        {
            var save = LoadedSave(new FakeSaveStore(), 1, 9);
            var store = new SaveServiceGachaStore(save);
            Assert.IsTrue(store.TryCommit(1, new List<string> { "pet_a" }));
            save.Data.pets[0].assignment = "kitchen";
            Assert.AreEqual(9, store.PetSlots);
            Assert.IsTrue(store.OwnedPets[0].IsWorking);
            Assert.AreEqual(ReleaseFail.Working, new PetReleaseService(store).Release(store.OwnedPets[0].InstanceId));
        }

        [Test]
        public void 레벨과_경험치가_파일에_남고_실패하면_되돌린다()
        {
            var file = new FakeSaveStore();
            var save = LoadedSave(file, 1, 9);
            var store = new SaveServiceGachaStore(save);
            Assert.IsTrue(store.TryCommit(1, new List<string> { "pet_a" }));
            string id = store.OwnedPets[0].InstanceId;

            Assert.IsTrue(store.TrySetGrowth(id, 3, 45));
            var reloaded = new SaveService(file);
            reloaded.Load();
            Assert.AreEqual(3, reloaded.Data.pets[0].level);
            Assert.AreEqual(45, reloaded.Data.pets[0].exp);

            file.failWrite = true;
            Assert.IsFalse(store.TrySetGrowth(id, 4, 0));
            Assert.AreEqual(3, store.OwnedPets[0].Level);
            Assert.AreEqual(45, store.OwnedPets[0].Exp);
        }

        [Test]
        public void 칸_해금은_골드를_쓰고_실패하면_되돌린다()
        {
            var file = new FakeSaveStore();
            var save = LoadedSave(file, 0, 9);
            save.Data.player.gold = 2500;
            var store = new SaveServiceGachaStore(save);

            Assert.IsTrue(store.TryUnlockSlot(1000));
            Assert.AreEqual(10, store.PetSlots);
            Assert.AreEqual(1500, store.Gold);

            file.failWrite = true;
            Assert.IsFalse(store.TryUnlockSlot(1000));
            Assert.AreEqual(10, store.PetSlots);
            Assert.AreEqual(1500, store.Gold);

            file.failWrite = false;
            save.Data.player.gold = 500;
            Assert.IsFalse(store.TryUnlockSlot(1000));
            Assert.AreEqual(10, store.PetSlots);
        }

        [Test]
        public void 시작_펫_넣기는_펫이_없을_때만()
        {
            var save = LoadedSave(new FakeSaveStore(), 0, 9);
            var store = new SaveServiceGachaStore(save);
            Assert.IsTrue(store.TryGrantStarterPets());
            Assert.AreEqual(3, save.Data.pets.Count);
            Assert.IsFalse(store.TryGrantStarterPets());
            Assert.AreEqual(3, save.Data.pets.Count);
        }

        [Test]
        public void 배치를_한번에_저장하고_실패하면_되돌린다()
        {
            var file = new FakeSaveStore();
            var store = new SaveServiceGachaStore(LoadedSave(file, 2, 9));
            Assert.IsTrue(store.TryCommit(2, new List<string> { "pet_a", "pet_b" }));
            string a = store.OwnedPets[0].InstanceId, b = store.OwnedPets[1].InstanceId;

            Assert.IsTrue(store.TrySetAssignments(new Dictionary<string, string> { { a, PetPlaces.Kitchen }, { b, PetPlaces.Farm } }));
            var reloaded = new SaveService(file);
            reloaded.Load();
            Assert.AreEqual("kitchen", reloaded.Data.pets[0].assignment);
            Assert.AreEqual("farm", reloaded.Data.pets[1].assignment);

            file.failWrite = true;
            Assert.IsFalse(store.TrySetAssignments(new Dictionary<string, string> { { a, "" }, { b, "" } }));
            Assert.AreEqual("kitchen", store.OwnedPets[0].Assignment);
            Assert.AreEqual("farm", store.OwnedPets[1].Assignment);
        }

        [Test]
        public void 일한_경험치를_한번에_더하고_실패하면_되돌린다()
        {
            var file = new FakeSaveStore();
            var store = new SaveServiceGachaStore(LoadedSave(file, 2, 9));
            Assert.IsTrue(store.TryCommit(2, new List<string> { "pet_a", "pet_b" }));
            string a = store.OwnedPets[0].InstanceId, b = store.OwnedPets[1].InstanceId;

            Assert.IsTrue(store.TryAddExp(new Dictionary<string, int> { { a, 30 }, { b, 5 } }));
            var reloaded = new SaveService(file);
            reloaded.Load();
            Assert.AreEqual(30, reloaded.Data.pets[0].exp);
            Assert.AreEqual(5, reloaded.Data.pets[1].exp);

            file.failWrite = true;
            Assert.IsFalse(store.TryAddExp(new Dictionary<string, int> { { a, 100 } }));
            Assert.AreEqual(30, store.OwnedPets[0].Exp);
        }
    }
}
