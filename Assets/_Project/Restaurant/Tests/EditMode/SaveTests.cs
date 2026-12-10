using System.IO;
using Farm.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Farm.Tests
{
    public class SaveTests
    {
        private string tempPath;

        [SetUp]
        public void SetUp()
        {
            tempPath = Path.Combine(Path.GetTempPath(), $"farm_save_test_{System.Guid.NewGuid():N}.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }

        private static SaveData Sample()
        {
            var d = new SaveData { day = 3, gold = 1240, lastSavedAt = "2026-12-07T14:00:00Z" };
            d.discoveredRecipeIds.Add("baked_potato");
            d.discoveredRecipeIds.Add("tomato_soup");
            d.petPlacements.Add(new PetPlacement(0, "포포"));
            d.petPlacements.Add(new PetPlacement(3, "화롱"));
            return d;
        }

        [Test]
        public void JSON으로_저장했다_불러오면_같다()
        {
            var back = SaveSerializer.FromJson(SaveSerializer.ToJson(Sample()));
            Assert.AreEqual(3, back.day);
            Assert.AreEqual(1240, back.gold);
            CollectionAssert.AreEqual(new[] { "baked_potato", "tomato_soup" }, back.discoveredRecipeIds);
            Assert.AreEqual(2, back.petPlacements.Count);
            Assert.AreEqual("화롱", back.petPlacements[1].petName);
            Assert.AreEqual(3, back.petPlacements[1].slotIndex);
            Assert.AreEqual(SaveSerializer.CurrentVersion, back.schemaVersion);
        }

        [Test]
        public void 빈문자열은_저장없음()
        {
            Assert.IsNull(SaveSerializer.FromJson(""));
            Assert.IsNull(SaveSerializer.FromJson(null));
        }

        [Test]
        public void 깨진_JSON은_저장없음()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[Save\]"));
            Assert.IsNull(SaveSerializer.FromJson("{ 이건 json 아님"));
        }

        [Test]
        public void 빠진_필드는_기본값으로_채운다()
        {
            var back = SaveSerializer.FromJson("{\"schemaVersion\":1,\"gold\":50}");
            Assert.AreEqual(1, back.day);
            Assert.AreEqual(50, back.gold);
            Assert.IsNotNull(back.discoveredRecipeIds);
            Assert.IsNotNull(back.petPlacements);
        }

        [Test]
        public void 로컬파일_저장_불러오기()
        {
            var service = new LocalFileSaveService(tempPath);
            bool saved = false;
            service.Save(Sample(), ok => saved = ok);
            Assert.IsTrue(saved);
            Assert.IsTrue(File.Exists(tempPath));

            SaveData loaded = null;
            service.Load(d => loaded = d);
            Assert.IsNotNull(loaded);
            Assert.AreEqual(3, loaded.day);
        }

        [Test]
        public void 로컬파일이_없으면_null()
        {
            var service = new LocalFileSaveService(tempPath);
            SaveData loaded = Sample();
            service.Load(d => loaded = d);
            Assert.IsNull(loaded);
        }

        [Test]
        public void 덮어쓰기_저장()
        {
            var service = new LocalFileSaveService(tempPath);
            service.Save(Sample(), _ => { });
            var next = Sample();
            next.day = 4;
            service.Save(next, _ => { });
            SaveData loaded = null;
            service.Load(d => loaded = d);
            Assert.AreEqual(4, loaded.day);
        }
    }
}
