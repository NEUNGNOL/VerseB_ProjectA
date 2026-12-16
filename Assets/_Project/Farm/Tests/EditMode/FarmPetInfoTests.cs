using System.Collections.Generic;
using Gacha.Core;
using NUnit.Framework;
using ProjectA.Data.Master;
using UnityEngine;

namespace ProjectA.Farm.Tests
{
    /// <summary>농장이 가챠 펫 데이터(펫 관리와 같은 기준)를 읽는지 확인한다.</summary>
    public class FarmPetInfoTests
    {
        private static GachaPetData Gacha(string id, string name, PetGrade grade, PetElement[] el, PetWork[] good, PetWork likes, PetWork dislikes)
        {
            var d = ScriptableObject.CreateInstance<GachaPetData>();
            d.Setup(id, name, grade, el, good, likes, dislikes);
            return d;
        }

        private static FarmPetProfile Profile(string id, string name, CropElement el)
        {
            var p = ScriptableObject.CreateInstance<FarmPetProfile>();
            p.EditorSetup(id, name, el, "테스트", Rarity.Common, 3, new List<string> { "seed_potato" }, PetWorkType.Farming, PetWorkType.Cooking, null);
            return p;
        }

        [Test]
        public void Create_ReadsGachaData_EvenWhenFarmProfileDiffers()
        {
            var g = Gacha("pet_mole", "쑤", PetGrade.Rare, new[] { PetElement.Earth, PetElement.Water },
                new[] { PetWork.CarrotFarming }, PetWork.PotatoFarming, PetWork.Refilling);
            var info = FarmPetInfo.Create("pet_mole", g, Profile("pet_mole", "두더지", CropElement.Fire));

            Assert.AreEqual("쑤", info.DisplayName);
            Assert.AreEqual(PetGrade.Rare, info.Grade);
            Assert.IsTrue(info.HasElement(CropElement.Earth));
            Assert.IsTrue(info.HasElement(CropElement.Water), "복합 속성은 둘 다 맞는 것으로 본다");
            Assert.IsFalse(info.HasElement(CropElement.Fire), "농장 프로필 속성은 쓰지 않는다");
            Assert.IsTrue(info.IsGoodAt(PetWork.CarrotFarming));
            Assert.AreEqual(PetWork.PotatoFarming, info.Likes);
            Assert.AreEqual(PetWork.Refilling, info.Dislikes);
        }

        [Test]
        public void LightElement_NeverMatchesCropElement()
        {
            var g = Gacha("pet_ppyo", "뾰", PetGrade.Normal, new[] { PetElement.Light }, new[] { PetWork.TomatoFarming },
                PetWork.HoneyAppleFarming, PetWork.PotatoFarming);
            var info = FarmPetInfo.Create("pet_ppyo", g, null);

            Assert.AreEqual(CropElement.None, FarmPetInfo.ToCropElement(PetElement.Light));
            foreach (CropElement e in System.Enum.GetValues(typeof(CropElement))) Assert.IsFalse(info.HasElement(e));
            Assert.IsTrue(info.HasElement(PetElement.Light));
        }

        [Test]
        public void Create_FallsBackToFarmProfile_WhenNotInGachaData()
        {
            var info = FarmPetInfo.Create("pet_pyro", null, Profile("pet_pyro", "파이로", CropElement.Fire));

            Assert.AreEqual("파이로", info.DisplayName);
            Assert.AreEqual(PetGrade.Normal, info.Grade);
            Assert.IsTrue(info.HasElement(CropElement.Fire));
            Assert.AreEqual(0, info.GoodAt.Count);
            Assert.IsNull(FarmPetInfo.Create("pet_none", null, null));
        }

        [Test]
        public void FarmDatabase_GetPetInfo_UsesLinkedGachaDatabase()
        {
            var g = Gacha("pet_hwarong", "화롱", PetGrade.Normal, new[] { PetElement.Fire }, new[] { PetWork.Cooking },
                PetWork.TomatoFarming, PetWork.MushroomFarming);
            var gachaDb = ScriptableObject.CreateInstance<GachaDatabase>();
            gachaDb.Setup(new List<GachaPetData> { g });
            var db = ScriptableObject.CreateInstance<FarmDatabase>();
            db.EditorSetup(new List<FarmPageData>(), new List<FarmPetProfile>(), "pet_hwarong");
            db.EditorSetGachaPets(gachaDb);

            Assert.AreEqual("화롱", db.GetPetInfo("pet_hwarong").DisplayName);
            Assert.IsNull(db.GetPetInfo("pet_unknown"));
        }

        [Test]
        public void SeedDatabase_FindByWork_MapsCropWorkToSeed()
        {
            var potato = ScriptableObject.CreateInstance<SeedData>();
            potato.EditorInitialize("seed_potato", "감자 씨앗");
            potato.EditorSetup("ing_potato", 10, 30, 3, 0, SeedUnlockCondition.Always);
            potato.EditorSetFarmWork(PetWork.PotatoFarming);
            var db = ScriptableObject.CreateInstance<SeedDatabase>();
            db.EditorSetSeeds(new List<SeedData> { potato });

            Assert.AreSame(potato, db.FindByWork(PetWork.PotatoFarming));
            Assert.IsNull(db.FindByWork(PetWork.Cooking));
            Assert.IsNull(db.FindByWork(PetWork.None));
        }

        [Test]
        public void ProjectSeedDatabase_HasSeedForEveryFarmingWork()
        {
            // 노션 메인 시스템 2-1 · 5-5: 작물 농사 8종마다 씨앗이 하나씩 있다
            var db = UnityEditor.AssetDatabase.LoadAssetAtPath<SeedDatabase>("Assets/_Project/Farm/Data/SeedDatabase.asset");
            Assert.IsNotNull(db);
            var works = new[] { PetWork.PotatoFarming, PetWork.CarrotFarming, PetWork.WheatFarming, PetWork.TomatoFarming,
                PetWork.MushroomFarming, PetWork.CabbageFarming, PetWork.HoneyAppleFarming, PetWork.FireChiliFarming };
            foreach (var w in works) Assert.IsNotNull(db.FindByWork(w), w.ToString());
            Assert.AreEqual("seed_pepper", db.FindByWork(PetWork.FireChiliFarming).Id);
        }

        private static Sprite TestSprite()
        {
            var tex = new Texture2D(4, 4);
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        }

        [Test]
        public void FarmSprite_PrefersGachaIcon_ThenProfileFarmSprite()
        {
            var gachaIcon = TestSprite();
            var placeholder = TestSprite();
            var g = Gacha("pet_mole", "쑤", PetGrade.Normal, new[] { PetElement.Earth }, new PetWork[0], PetWork.None, PetWork.None);
            g.SetIcon(gachaIcon);
            var profile = ScriptableObject.CreateInstance<FarmPetProfile>();
            profile.EditorSetup("pet_mole", "새싹 두더지", CropElement.Earth, "두더지", Rarity.Common, 1, new List<string>(),
                PetWorkType.Farming, PetWorkType.Cooking, placeholder);

            Assert.AreSame(gachaIcon, FarmPetInfo.Create("pet_mole", g, profile).FarmSprite, "가챠 그림이 있으면 임시 밭 그림보다 먼저");

            var noIcon = Gacha("pet_mole", "쑤", PetGrade.Normal, new[] { PetElement.Earth }, new PetWork[0], PetWork.None, PetWork.None);
            Assert.AreSame(placeholder, FarmPetInfo.Create("pet_mole", noIcon, profile).FarmSprite, "가챠 그림이 없으면 농장 프로필 밭 그림");
            Assert.AreSame(placeholder, FarmPetInfo.Create("pet_old", null, profile).FarmSprite, "가챠 데이터가 없는 펫도 농장 프로필 밭 그림");
        }
    }
}
