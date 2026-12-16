using System.Collections.Generic;
using System.Linq;
using Gacha.Core;
using NUnit.Framework;
using ProjectA.Data.Master;
using ProjectA.Data.Save;
using ProjectA.Save;
using UnityEngine;

namespace ProjectA.Farm.Tests
{
    /// <summary>M4 농장: 페이지·밭 해금·펫 배치(밭 1칸당 1마리)·재배·전체 일괄 수령·저장 되돌리기.</summary>
    public class FarmPageSystemTests
    {
        private sealed class MemoryFarmStore : IFarmSaveStore
        {
            public string Raw;
            public string Read() => Raw;
            public void Stage(string raw) => Raw = raw;
        }

        private long now = 1_000_000;
        private SeedPurchaseTests.MemoryStore mainStore;
        private MemoryFarmStore farmStore;
        private SaveService save;
        private FarmDatabase db;
        private SeedDatabase seeds;
        private FarmPlacementService placement;
        private FarmProductionService production;
        private FarmUnlockService unlock;
        private GameObject host;

        private static SeedData Seed(string id, string crop, int minutes, int yield, CropElement el)
        {
            var s = ScriptableObject.CreateInstance<SeedData>();
            s.EditorInitialize(id, id);
            s.EditorSetup(crop, 10, minutes, yield, 0, SeedUnlockCondition.Always);
            s.EditorSetElement(el);
            return s;
        }

        private static FarmPetProfile Pet(string id, CropElement el, int skill = 0, PetWorkType pref = PetWorkType.None, params string[] specialty)
        {
            var p = ScriptableObject.CreateInstance<FarmPetProfile>();
            p.EditorSetup(id, id, el, "테스트", Rarity.Common, skill, specialty.ToList(), pref, PetWorkType.None, null);
            return p;
        }

        private static FarmPageData Page(string id, int order, int start, int count, int unlockedCount, int cost)
        {
            var fields = new List<FieldDefinition>();
            for (int i = 0; i < count; i++)
                fields.Add(new FieldDefinition
                {
                    fieldId = $"field_{start + i:00}", displayName = $"밭 {start + i}", cell = new Vector2Int(i % 3 * 3, i / 3 * 3),
                    initiallyUnlocked = i < unlockedCount, unlockCost = cost,
                });
            var p = ScriptableObject.CreateInstance<FarmPageData>();
            p.EditorSetup(id, id, order, fields);
            return p;
        }

        [SetUp]
        public void SetUp()
        {
            save = SeedPurchaseTests.NewService(1000, out mainStore);
            farmStore = new MemoryFarmStore();
            seeds = ScriptableObject.CreateInstance<SeedDatabase>();
            seeds.EditorSetSeeds(new List<SeedData>
            {
                Seed("seed_potato", "ing_potato", 30, 3, CropElement.Earth),
                Seed("seed_wheat", "ing_wheat", 20, 4, CropElement.Wind),
            });
            db = ScriptableObject.CreateInstance<FarmDatabase>();
            db.EditorSetup(new List<FarmPageData> { Page("page_02", 2, 10, 9, 0, 500), Page("page_01", 1, 1, 9, 3, 100) },
                new List<FarmPetProfile> { Pet("pet_mochi", CropElement.Earth), Pet("pet_a", CropElement.Fire), Pet("pet_b", CropElement.Wind),
                    Pet("pet_c", CropElement.Water), Pet("pet_d", CropElement.Earth), Pet("pet_e", CropElement.Wind) },
                "pet_mochi");
            host = new GameObject("FarmSystemsTest");
            placement = host.AddComponent<FarmPlacementService>();
            production = host.AddComponent<FarmProductionService>();
            unlock = host.AddComponent<FarmUnlockService>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(host);

        private FarmContext NewContext() => new FarmContext(save, farmStore, db, seeds, () => now);

        private PetState Grant(FarmContext ctx, string petId)
        {
            PetState p = null;
            ctx.Commit(() => { p = ctx.GrantPet(petId); return true; });
            return p;
        }

        [Test]
        public void Database_PagesSortedAndFieldIdsUnique()
        {
            Assert.IsEmpty(db.Validate());
            Assert.AreEqual("page_01", db.GetPagesSorted()[0].PageId);
            Assert.AreEqual(18, db.AllFields().Count());
            var dup = Page("page_03", 3, 1, 1, 0, 1);
            db.EditorSetup(new List<FarmPageData> { db.Pages[0], db.Pages[1], dup }, db.Pets.ToList(), "pet_mochi");
            Assert.IsTrue(db.Validate().Any(e => e.Contains("field_01")));
        }

        [Test]
        public void ProjectDatabaseAsset_IsValid()
        {
            // 실제 농장 데이터 (페이지 2개, 밭 9개씩, 밭 ID 고유, 튜토리얼 펫 존재)
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<FarmDatabase>("Assets/_Project/Farm/Data/Farm/FarmDatabase.asset");
            Assert.IsNotNull(asset);
            Assert.IsEmpty(asset.Validate());
            Assert.AreEqual(2, asset.GetPagesSorted().Count);
            Assert.IsTrue(asset.GetPagesSorted().All(pg => pg.Fields.Count == 9));
            Assert.IsNotNull(asset.GetPet(asset.TutorialPetId));
        }

        [Test]
        public void FirstVisit_PlacesOnlyMochiOnce()
        {
            var ctx = NewContext();
            Assert.IsTrue(placement.EnsureFirstVisit(ctx));
            Assert.IsFalse(placement.EnsureFirstVisit(ctx));
            Assert.AreEqual(1, ctx.OwnedPets.Count());
            var mochi = ctx.OwnedPets.First();
            Assert.AreEqual("pet_mochi", mochi.petId);
            Assert.AreEqual("field_01", ctx.Farm.FindByPet(mochi.instanceId).fieldId);
            Assert.AreEqual(1, ctx.PlacedPetCount);
        }

        [Test]
        public void Capacity_IsUnlockedFieldCount_NoGlobalThreeLimit()
        {
            var ctx = NewContext();
            Assert.AreEqual(3, ctx.UnlockedFieldCount);
            save.Data.player.gold = 100000;
            foreach (var id in new[] { "field_04", "field_05", "field_10" })
                Assert.AreEqual(FieldUnlockResult.Success, unlock.TryUnlock(ctx, id));
            Assert.AreEqual(6, ctx.UnlockedFieldCount);
            var ids = new[] { "field_01", "field_02", "field_03", "field_04", "field_05", "field_10" };
            var pets = new[] { "pet_mochi", "pet_a", "pet_b", "pet_c", "pet_d", "pet_e" }.Select(p => Grant(ctx, p)).ToList();
            for (int i = 0; i < ids.Length; i++)
                Assert.AreEqual(PlacementResult.Success, placement.PlacePet(ctx, pets[i].instanceId, ids[i], false), ids[i]);
            Assert.AreEqual(6, ctx.PlacedPetCount, "3마리 제한 없이 해금된 밭 수만큼 배치");
            var extra = Grant(ctx, "pet_a");
            Assert.AreEqual(0, FarmPlacementService.FreeFieldCount(ctx));
            Assert.AreEqual(PlacementResult.Locked, placement.PlacePet(ctx, extra.instanceId, "field_06", false));
        }

        [Test]
        public void OnePetPerField_ReplaceAndMove_NoDuplicates()
        {
            var ctx = NewContext();
            var a = Grant(ctx, "pet_a");
            var b = Grant(ctx, "pet_b");
            Assert.AreEqual(PlacementResult.Success, placement.PlacePet(ctx, a.instanceId, "field_01", false));
            Assert.AreEqual(PlacementResult.Occupied, placement.PlacePet(ctx, b.instanceId, "field_01", false));
            Assert.AreEqual(PlacementResult.Success, placement.PlacePet(ctx, b.instanceId, "field_01", true));
            Assert.AreEqual(b.instanceId, ctx.Field("field_01").petInstanceId);
            Assert.AreEqual("", a.assignment, "교체된 펫은 대기");
            // 같은 펫을 다른 밭(다른 페이지 포함)에 놓으면 이동
            save.Data.player.gold = 10000;
            unlock.TryUnlock(ctx, "field_10");
            Assert.AreEqual(PlacementResult.Success, placement.PlacePet(ctx, b.instanceId, "field_10", false));
            Assert.IsFalse(ctx.Field("field_01").HasPet);
            Assert.AreEqual(1, ctx.Farm.fields.Count(f => f.petInstanceId == b.instanceId));
        }

        [Test]
        public void LockedField_RejectsPetAndSeed_RestaurantPetRejected()
        {
            var ctx = NewContext();
            var a = Grant(ctx, "pet_a");
            ctx.Commit(() => { ctx.AddItem("seed_potato", 2); return true; });
            Assert.AreEqual(PlacementResult.Locked, placement.PlacePet(ctx, a.instanceId, "field_10", false));
            Assert.AreEqual(PlacementResult.Locked, placement.PlaceSeed(ctx, "field_10", "seed_potato"));
            Assert.AreEqual(2, ctx.ItemCount("seed_potato"));
            a.assignment = "kitchen";
            Assert.AreEqual(PlacementResult.AssignedElsewhere, placement.PlacePet(ctx, a.instanceId, "field_01", false));
        }

        [Test]
        public void Unlock_DeductsGold_ChecksGoldAndCondition_Persists()
        {
            var ctx = NewContext();
            save.Data.player.gold = 499;
            Assert.AreEqual(FieldUnlockResult.NotEnoughGold, unlock.TryUnlock(ctx, "field_10"));
            Assert.IsFalse(ctx.IsUnlocked("field_10"));
            save.Data.player.gold = 600;
            Assert.AreEqual(FieldUnlockResult.Success, unlock.TryUnlock(ctx, "field_10"));
            Assert.AreEqual(100, save.Data.player.gold);
            Assert.AreEqual(FieldUnlockResult.AlreadyUnlocked, unlock.TryUnlock(ctx, "field_10"));
            // 다시 불러와도 해금 유지 (씬 전환·저장 복원)
            var save2 = new SaveService(mainStore);
            save2.Load();
            var ctx2 = new FarmContext(save2, farmStore, db, seeds, () => now);
            Assert.IsTrue(ctx2.IsUnlocked("field_10"));
            Assert.AreEqual(100, save2.Data.player.gold);
        }

        [Test]
        public void UnlockCondition_RequiresOtherField()
        {
            var f = db.Pages.First(p => p.PageId == "page_02").Fields[1];
            f.unlockCondition = new FieldUnlockCondition { rule = FieldUnlockRule.FieldUnlocked, requiredFieldId = "field_10" };
            var ctx = NewContext();
            save.Data.player.gold = 5000;
            Assert.AreEqual(FieldUnlockResult.ConditionNotMet, unlock.TryUnlock(ctx, "field_11"));
            unlock.TryUnlock(ctx, "field_10");
            Assert.AreEqual(FieldUnlockResult.Success, unlock.TryUnlock(ctx, "field_11"));
        }

        [Test]
        public void Growth_ContinuesByTime_AndRemovingPetReturnsSeed()
        {
            var ctx = NewContext();
            var a = Grant(ctx, "pet_a");
            ctx.Commit(() => { ctx.AddItem("seed_potato", 1); return true; });
            Assert.AreEqual(PlacementResult.Success, placement.PlaceSeed(ctx, "field_02", "seed_potato"));
            Assert.AreEqual(FieldState.Reserved, ctx.Field("field_02").state, "펫이 없으면 씨앗 예약");
            Assert.AreEqual(0, ctx.ItemCount("seed_potato"));
            placement.PlacePet(ctx, a.instanceId, "field_02", false);
            Assert.AreEqual(FieldState.Growing, ctx.Field("field_02").state);
            now += 10 * 60;
            Assert.AreEqual(FieldState.Growing, FarmProductionService.EffectiveState(ctx, ctx.Field("field_02")));
            placement.RemovePet(ctx, a.instanceId);
            Assert.AreEqual(FieldState.Empty, ctx.Field("field_02").state);
            Assert.AreEqual(1, ctx.ItemCount("seed_potato"), "재배 취소 시 씨앗 반환");
        }

        private static FarmPetInfo GachaPet(PetElement el, PetWork[] goodAt, PetWork likes, PetWork dislikes)
        {
            var d = ScriptableObject.CreateInstance<GachaPetData>();
            d.Setup("pet_t", "테스트", PetGrade.Normal, new[] { el }, goodAt, likes, dislikes);
            return FarmPetInfo.Create("pet_t", d, null);
        }

        [Test]
        public void Efficiency_SumsPercents_ThenAppliesOnce()
        {
            var b = new FarmBalance();
            var potato = seeds.Find("seed_potato");   // 30분, 대지, 감자 농사
            potato.EditorSetFarmWork(PetWork.PotatoFarming);

            // 특기 15 + 속성 10 + 좋아함 10 = 35% → ×0.65
            var best = GachaPet(PetElement.Earth, new[] { PetWork.PotatoFarming }, PetWork.PotatoFarming, PetWork.None);
            var e1 = FarmEfficiency.Compute(b, best, 1, potato);
            Assert.AreEqual(0.65f, e1.timeMultiplier, 0.0001f);
            Assert.AreEqual(30 * 60 * 65 / 100, e1.durationSeconds);
            Assert.AreEqual(3, e1.yieldAmount, "특기 작물 수확량 보너스 없음 (노션 3-3)");
            Assert.AreEqual(35, e1.TotalPercent);

            // 보정 없음 → ×1
            var none = GachaPet(PetElement.Fire, new PetWork[0], PetWork.None, PetWork.None);
            var e2 = FarmEfficiency.Compute(b, none, 1, potato);
            Assert.AreEqual(1f, e2.timeMultiplier, 0.0001f);
            Assert.AreEqual(30 * 60, e2.durationSeconds);

            // 싫어함만 −20% → ×1.2 (최대)
            var hate = GachaPet(PetElement.Fire, new PetWork[0], PetWork.None, PetWork.PotatoFarming);
            Assert.AreEqual(1.2f, FarmEfficiency.Compute(b, hate, 1, potato).timeMultiplier, 0.0001f);

            // 빛 속성은 작물 속성과 일치하지 않음
            var light = GachaPet(PetElement.Light, new PetWork[0], PetWork.None, PetWork.None);
            Assert.AreEqual(1f, FarmEfficiency.Compute(b, light, 1, potato).timeMultiplier, 0.0001f);
        }

        [TestCase(1, 15)]
        [TestCase(9, 15)]
        [TestCase(10, 20)]
        [TestCase(20, 25)]
        [TestCase(30, 30)]
        public void Efficiency_SpecialtyGrowsEveryTenLevels(int level, int expected)
        {
            Assert.AreEqual(expected, FarmEfficiency.SpecialtyPercent(new FarmBalance(), level));
        }

        [Test]
        public void Efficiency_ClampedBetweenHalfAndOnePointTwo()
        {
            var b = new FarmBalance();
            Assert.AreEqual(0.5f, FarmEfficiency.Multiplier(b, 70), 0.0001f);
            Assert.AreEqual(1.2f, FarmEfficiency.Multiplier(b, -50), 0.0001f);
            Assert.AreEqual(0.8f, FarmEfficiency.Multiplier(b, 20), 0.0001f);
        }

        [Test]
        public void StartGrowth_SavesMultiplier_LevelUpAppliesFromNextGrowth()
        {
            var ctx = NewContext();
            var b = Grant(ctx, "pet_b");    // 바람 → 밀(바람)과 속성 일치 10%
            ctx.Commit(() => { ctx.AddItem("seed_wheat", 1); return true; });
            placement.PlacePet(ctx, b.instanceId, "field_01", false);
            placement.PlaceSeed(ctx, "field_01", "seed_wheat");
            var f = ctx.Field("field_01");
            Assert.AreEqual(0.9f, f.timeMultiplier, 0.0001f);
            Assert.AreEqual(20 * 60 * 9 / 10, f.durationSeconds);
            long before = f.durationSeconds;
            ctx.Commit(() => { b.level = 30; return true; });
            Assert.AreEqual(before, ctx.Field("field_01").durationSeconds, "재배 중 레벨업은 이번 재배 시간에 반영하지 않음");
        }

        [Test]
        public void SavedMultiplier_OldSaveFallsBackToDuration()
        {
            var wheat = seeds.Find("seed_wheat");    // 20분
            var old = new FieldSave { durationSeconds = 20 * 60 * 3 / 4 };
            Assert.AreEqual(0.75f, FarmEfficiency.SavedMultiplier(old, wheat), 0.0001f);
            Assert.AreEqual(0.9f, FarmEfficiency.SavedMultiplier(new FieldSave { timeMultiplier = 0.9f }, wheat), 0.0001f);
        }

        [Test]
        public void CollectAll_AllPages_AutoReplant_StopsOnlyFieldWithoutSeed()
        {
            var ctx = NewContext();
            save.Data.player.gold = 10000;
            unlock.TryUnlock(ctx, "field_10");
            var a = Grant(ctx, "pet_a");
            var b = Grant(ctx, "pet_b");
            ctx.Commit(() => { ctx.AddItem("seed_potato", 2); ctx.AddItem("seed_wheat", 1); return true; });
            placement.PlacePet(ctx, a.instanceId, "field_01", false);   // 1페이지
            placement.PlacePet(ctx, b.instanceId, "field_10", false);   // 2페이지
            placement.PlaceSeed(ctx, "field_01", "seed_potato");
            placement.PlaceSeed(ctx, "field_10", "seed_wheat");
            now += 3 * 3600;
            var preview = FarmProductionService.GetCollectable(ctx);
            Assert.AreEqual(2, preview.Count, "두 페이지 수확물이 미리보기에 합산");
            var r = production.CollectAll(ctx);
            Assert.IsTrue(r.saved);
            Assert.AreEqual(3, ctx.ItemCount("ing_potato"));
            Assert.AreEqual(4, ctx.ItemCount("ing_wheat"));
            CollectionAssert.AreEquivalent(new[] { "field_01" }, r.replantedFieldIds);
            CollectionAssert.AreEquivalent(new[] { "field_10" }, r.autoStoppedFieldIds);
            Assert.AreEqual(0, ctx.ItemCount("seed_potato"), "자동 재배로 씨앗 1개 사용");
            Assert.AreEqual(FieldState.Growing, ctx.Field("field_01").state);
            Assert.AreEqual(FieldState.Empty, ctx.Field("field_10").state);
            Assert.IsTrue(ctx.Field("field_10").autoStopped);
            Assert.AreEqual(30, a.exp, "수확 1개당 경험치 10 (감자 3개)");
            Assert.AreEqual(40, b.exp, "밀 4개");
            Assert.AreEqual(2, r.petExp.Count);
            // 두 번 눌러도 다시 지급되지 않음
            var again = production.CollectAll(ctx);
            Assert.AreEqual(0, again.FieldCount);
            Assert.AreEqual(3, ctx.ItemCount("ing_potato"));
            Assert.AreEqual(30, a.exp);
        }

        [Test]
        public void SaveFailure_RollsBackBothSaves()
        {
            var ctx = NewContext();
            var a = Grant(ctx, "pet_a");
            ctx.Commit(() => { ctx.AddItem("seed_potato", 1); return true; });
            placement.PlacePet(ctx, a.instanceId, "field_01", false);
            placement.PlaceSeed(ctx, "field_01", "seed_potato");
            now += 3600;
            string farmBefore = farmStore.Raw;
            mainStore.FailWrite = true;
            var r = production.CollectAll(ctx);
            Assert.IsFalse(r.saved);
            Assert.AreEqual(0, ctx.ItemCount("ing_potato"));
            Assert.AreEqual(0, ctx.GetPet(a.instanceId).exp, "저장 실패 시 경험치도 되돌림");
            Assert.AreEqual(0, r.petExp.Count);
            Assert.IsTrue(FarmProductionService.IsReady(ctx, ctx.Field("field_01")), "밭 상태도 되돌림");
            Assert.AreEqual(farmBefore, farmStore.Raw);
            mainStore.FailWrite = false;
            Assert.IsTrue(production.CollectAll(ctx).saved);
            Assert.AreEqual(3, ctx.ItemCount("ing_potato"));
        }
    }
}
