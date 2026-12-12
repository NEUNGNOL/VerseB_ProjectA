using System.Collections.Generic;
using Gacha.Core;
using NUnit.Framework;

namespace Gacha.Tests
{
    /// <summary>일한 경험치(노션 메인 시스템 3-4, 3-5)와 배치 맞추기 규칙.</summary>
    public class PetWorkTests
    {
        private sealed class FakeWorkStore : IPetWorkStore
        {
            public bool failSave;
            public int saves;
            public readonly List<OwnedPet> pets = new List<OwnedPet>();

            public bool IsAvailable => true;
            public int PetSlots => 9;
            public IReadOnlyList<OwnedPet> OwnedPets => new List<OwnedPet>(pets);
            public bool TryRemovePet(string instanceId) => false;

            public bool TrySetAssignments(IReadOnlyDictionary<string, string> changes)
            {
                if (failSave) return false;
                saves++;
                for (int i = 0; i < pets.Count; i++)
                {
                    var p = pets[i];
                    if (changes.TryGetValue(p.InstanceId, out var place))
                        pets[i] = new OwnedPet(p.InstanceId, p.PetId, p.Level, place, p.Exp);
                }
                return true;
            }

            public bool TryAddExp(IReadOnlyDictionary<string, int> amounts)
            {
                if (failSave) return false;
                saves++;
                for (int i = 0; i < pets.Count; i++)
                {
                    var p = pets[i];
                    if (amounts.TryGetValue(p.InstanceId, out var add))
                        pets[i] = new OwnedPet(p.InstanceId, p.PetId, p.Level, p.Assignment, p.Exp + add);
                }
                return true;
            }

            public OwnedPet Get(string id) => pets.Find(p => p.InstanceId == id);
        }

        [Test]
        public void 레스토랑_일_1회는_5_좋아하면_6_싫어하면_4()
        {
            Assert.AreEqual(5, PetWorkExp.PerTask(PetWorkExp.PerRestaurantTask, PetWork.Cooking, PetWork.None, PetWork.None));
            Assert.AreEqual(6, PetWorkExp.PerTask(PetWorkExp.PerRestaurantTask, PetWork.Cooking, PetWork.Cooking, PetWork.Refilling));
            Assert.AreEqual(4, PetWorkExp.PerTask(PetWorkExp.PerRestaurantTask, PetWork.Refilling, PetWork.Cooking, PetWork.Refilling));
            Assert.AreEqual(12, PetWorkExp.PerTask(PetWorkExp.PerFarmHarvest, PetWork.PotatoFarming, PetWork.PotatoFarming, PetWork.None));
        }

        [Test]
        public void 여러_번_한_일은_횟수만큼_곱한다()
        {
            Assert.AreEqual(600, PetWorkExp.For(PetWorkExp.PerRestaurantTask, PetWork.Cooking, 120, PetWork.None, PetWork.None)); // 문서: 하루 약 120회 ≈ 600
            Assert.AreEqual(0, PetWorkExp.For(PetWorkExp.PerRestaurantTask, PetWork.Cooking, 0, PetWork.None, PetWork.None));
        }

        [Test]
        public void 주방_배치를_맞추면_새로_넣고_빠진_펫은_해제하고_농장_펫은_그대로()
        {
            var store = new FakeWorkStore();
            store.pets.Add(new OwnedPet("a", "pet_a", 1, ""));
            store.pets.Add(new OwnedPet("b", "pet_b", 1, PetPlaces.Kitchen));
            store.pets.Add(new OwnedPet("c", "pet_c", 1, PetPlaces.Farm));
            var service = new PetWorkService(store);

            Assert.IsTrue(service.SyncPlace(PetPlaces.Kitchen, new[] { "a", "c" }));
            Assert.AreEqual(PetPlaces.Kitchen, store.Get("a").Assignment);
            Assert.AreEqual("", store.Get("b").Assignment);
            Assert.AreEqual(PetPlaces.Farm, store.Get("c").Assignment);
            Assert.AreEqual(1, store.saves);

            Assert.IsTrue(service.SyncPlace(PetPlaces.Kitchen, new[] { "a" })); // 바뀐 것 없음 → 저장 안 함
            Assert.AreEqual(1, store.saves);
        }

        [Test]
        public void 배치_저장에_실패하면_false()
        {
            var store = new FakeWorkStore { failSave = true };
            store.pets.Add(new OwnedPet("a", "pet_a", 1, ""));
            Assert.IsFalse(new PetWorkService(store).SyncPlace(PetPlaces.Kitchen, new[] { "a" }));
            Assert.AreEqual("", store.Get("a").Assignment);
        }

        [Test]
        public void 경험치는_최대_레벨과_없는_펫을_건너뛴다()
        {
            var store = new FakeWorkStore();
            store.pets.Add(new OwnedPet("a", "pet_a", 3, PetPlaces.Kitchen, 10));
            store.pets.Add(new OwnedPet("max", "pet_m", PetLevelTable.MaxLevel, PetPlaces.Kitchen));
            var service = new PetWorkService(store);

            Assert.IsTrue(service.AddExp(new Dictionary<string, int> { { "a", 25 }, { "max", 25 }, { "gone", 25 } }));
            Assert.AreEqual(35, store.Get("a").Exp);
            Assert.AreEqual(0, store.Get("max").Exp);

            Assert.IsTrue(service.AddExp(new Dictionary<string, int> { { "max", 25 } })); // 더할 것 없음 → 저장 안 함
            Assert.AreEqual(1, store.saves);
        }
    }
}
