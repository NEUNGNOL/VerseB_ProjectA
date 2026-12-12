using System.Collections.Generic;
using Gacha.Core;
using NUnit.Framework;

namespace Gacha.Tests
{
    /// <summary>펫 레벨 · 경험치 표(노션 메인 시스템 3-5)와 레벨업 · 칸 해금 규칙.</summary>
    public class PetGrowthTests
    {
        private sealed class FakeManageStore : IPetManageStore
        {
            public bool available = true;
            public bool failSave;
            public int slots = 9;
            public int gold;
            public readonly List<OwnedPet> pets = new List<OwnedPet>();

            public bool IsAvailable => available;
            public int PetSlots => slots;
            public int Gold => gold;
            public IReadOnlyList<OwnedPet> OwnedPets => new List<OwnedPet>(pets);

            public bool TryRemovePet(string instanceId) => !failSave && pets.RemoveAll(p => p.InstanceId == instanceId) > 0;

            public bool TrySetGrowth(string instanceId, int level, int exp)
            {
                if (failSave) return false;
                int i = pets.FindIndex(p => p.InstanceId == instanceId);
                if (i < 0) return false;
                var p = pets[i];
                pets[i] = new OwnedPet(p.InstanceId, p.PetId, level, p.Assignment, exp);
                return true;
            }

            public bool TryUnlockSlot(int cost)
            {
                if (failSave || gold < cost) return false;
                gold -= cost;
                slots++;
                return true;
            }
        }

        [Test]
        public void 필요_경험치는_문서_표와_같다()
        {
            int[] expected =
            {
                100, 110, 120, 130, 150, 160, 180, 190, 210, 240,
                260, 290, 310, 350, 380, 420, 460, 510, 560, 610,
                670, 740, 810, 900, 980, 1080, 1190, 1310, 1440,
            };
            for (int level = 1; level < PetLevelTable.MaxLevel; level++)
                Assert.AreEqual(expected[level - 1], PetLevelTable.ExpToNext(level), $"{level} → {level + 1}");
            Assert.AreEqual(0, PetLevelTable.ExpToNext(30));
        }

        [Test]
        public void 누적_경험치_10_20_30레벨()
        {
            Assert.AreEqual(1350, PetLevelTable.TotalExpTo(10));
            Assert.AreEqual(5130, PetLevelTable.TotalExpTo(20));
            Assert.AreEqual(14860, PetLevelTable.TotalExpTo(30));
        }

        [Test]
        public void 경험치가_다_차야_레벨업하고_남은_경험치는_이어진다()
        {
            var store = new FakeManageStore();
            store.pets.Add(new OwnedPet("a", "pet_a", 1, "", 99));
            var growth = new PetGrowthService(store);

            Assert.AreEqual(LevelUpFail.NotEnoughExp, growth.LevelUp("a"));
            Assert.IsTrue(growth.AddExp("a", 31)); // 130
            Assert.AreEqual(LevelUpFail.None, growth.LevelUp("a"));
            Assert.AreEqual(2, store.pets[0].Level);
            Assert.AreEqual(30, store.pets[0].Exp);
        }

        [Test]
        public void 최대_레벨이면_레벨업도_경험치도_없다()
        {
            var store = new FakeManageStore();
            store.pets.Add(new OwnedPet("a", "pet_a", 29, "", 1440));
            var growth = new PetGrowthService(store);

            Assert.AreEqual(LevelUpFail.None, growth.LevelUp("a"));
            Assert.AreEqual(30, store.pets[0].Level);
            Assert.AreEqual(0, store.pets[0].Exp);
            Assert.AreEqual(LevelUpFail.MaxLevel, growth.LevelUp("a"));
            Assert.IsTrue(growth.AddExp("a", 50));
            Assert.AreEqual(0, store.pets[0].Exp);
        }

        [Test]
        public void 레벨업_저장_실패와_없는_펫()
        {
            var store = new FakeManageStore();
            store.pets.Add(new OwnedPet("a", "pet_a", 1, "", 100));
            store.failSave = true;
            var growth = new PetGrowthService(store);
            Assert.AreEqual(LevelUpFail.SaveFailed, growth.LevelUp("a"));
            Assert.AreEqual(1, store.pets[0].Level);
            Assert.AreEqual(LevelUpFail.NotFound, growth.LevelUp("zz"));
        }

        [Test]
        public void 칸_해금은_1000코인에_1칸()
        {
            var store = new FakeManageStore { gold = 1500 };
            var growth = new PetGrowthService(store);

            Assert.AreEqual(UnlockFail.None, growth.UnlockSlot());
            Assert.AreEqual(10, store.slots);
            Assert.AreEqual(500, store.gold);
            Assert.AreEqual(UnlockFail.NotEnoughGold, growth.UnlockSlot());
            Assert.AreEqual(10, store.slots);
        }

        [Test]
        public void 최대_칸이면_더_못_연다()
        {
            var store = new FakeManageStore { gold = 5000, slots = PetSlotRules.MaxSlots };
            Assert.AreEqual(UnlockFail.MaxSlots, new PetGrowthService(store).UnlockSlot());
            Assert.AreEqual(5000, store.gold);
        }
    }
}
