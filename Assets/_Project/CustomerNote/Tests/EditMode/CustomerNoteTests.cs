using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Farm.Data;
using NUnit.Framework;
using ProjectA.Knowledge;
using ProjectA.Save;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectA.CustomerNotes.Tests
{
    public class CustomerNoteTests
    {
        private class MemoryStore : ISaveStore
        {
            public bool HasData() => false;
            public bool TryRead(out string raw, out string error) { raw = error = null; return false; }
            public bool TryWrite(string raw, out string error) { error = null; return true; }
            public bool TryBackup(string raw, out string error) { error = null; return true; }
            public void Delete() { }
        }

        private readonly List<Object> temp = new List<Object>();
        private CustomerNoteSettings settings;
        private FeatureUnlockService features;
        private KnowledgeProgressService progress;

        [SetUp]
        public void SetUp()
        {
            // 실제 에셋을 바꾸지 않도록 복사본으로 검사한다
            settings = Temp(Object.Instantiate(AssetDatabase.LoadAssetAtPath<CustomerNoteSettings>(
                "Assets/_Project/CustomerNote/Data/CustomerNoteSettings.asset")));
            var save = new SaveService(new MemoryStore());
            save.Load();
            save.AddGold(1000000);
            var adapter = new KnowledgeSaveAdapter(save);
            features = new FeatureUnlockService(settings.knowledgeDatabase, adapter);
            progress = new KnowledgeProgressService(settings.knowledgeDatabase, adapter, features);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in temp) Object.DestroyImmediate(o);
            temp.Clear();
        }

        private T Temp<T>(T o) where T : Object { temp.Add(o); return o; }

        private CustomerData Customer(string id, string name, Species species)
        {
            var c = Temp(ScriptableObject.CreateInstance<CustomerData>());
            c.EditorSetup(id, name, species, OrderType.Ingredient, null, DishTag.None, "", null, null, null);
            return c;
        }

        private CustomerNote Note(CustomerData c) => CustomerNote.Create(settings, features, c);

        private void Unlock(string race, int stages)
        {
            for (int i = 1; i <= stages; i++) progress.TryUnlock($"know_{race}_{i}");
        }

        [TestCase(0, false, NoteSectionState.Locked, NoteSectionState.Locked)]
        [TestCase(1, true, NoteSectionState.Locked, NoteSectionState.Locked)]
        [TestCase(2, true, NoteSectionState.Listed, NoteSectionState.Locked)]
        [TestCase(3, true, NoteSectionState.Listed, NoteSectionState.Listed)]
        [TestCase(5, true, NoteSectionState.Listed, NoteSectionState.Listed)]
        public void 해금_단계만큼만_보인다(int stages, bool race, NoteSectionState preferred, NoteSectionState disliked)
        {
            Unlock("pet", stages);
            var note = Note(Customer("mungchi", "뭉치", Species.Pet));
            Assert.AreEqual(race, note.RaceUnlocked);
            Assert.AreEqual(race ? "펫 · 뭉치" : "???", note.GuestText);
            Assert.AreEqual(preferred, note.Preferred.State);
            Assert.AreEqual(disliked, note.Disliked.State);
        }

        [Test]
        public void 다른_종족의_해금은_영향을_주지_않는다()
        {
            Unlock("pet", 5);
            Assert.IsFalse(Note(Customer("tom", "톰", Species.Human)).RaceUnlocked);
        }

        [Test]
        public void 모든_종족을_손님_연결로_보여_줄_수_있다()
        {
            foreach (var race in settings.knowledgeDatabase.Races)
            {
                settings.customerLinks = new List<CustomerNoteSettings.CustomerLink>
                    { new CustomerNoteSettings.CustomerLink { customerId = "guest", raceId = race.Id } };
                Unlock(race.Id.Replace("race_", ""), 3);
                var note = Note(Customer("guest", "손님", Species.Human));
                Assert.AreEqual(race.Id, note.RaceId);
                StringAssert.StartsWith(race.DisplayName, note.GuestText);
                CollectionAssert.AreEqual(race.PreferredIngredientIds, note.Preferred.Items.Select(x => x.ingredientId));
                CollectionAssert.AreEqual(race.DislikedIngredientIds, note.Disliked.Items.Select(x => x.ingredientId));
            }
        }

        [Test]
        public void 재료가_없으면_없음이고_여러_개면_모두_나온다()
        {
            Unlock("human", 3);
            var race = Temp(Object.Instantiate(settings.knowledgeDatabase.FindRace("race_human")));
            var so = new SerializedObject(race);
            so.FindProperty("dislikedIngredientIds").arraySize = 0;
            var liked = so.FindProperty("preferredIngredientIds");
            liked.arraySize = 2;
            liked.GetArrayElementAtIndex(0).stringValue = "ing_tomato";
            liked.GetArrayElementAtIndex(1).stringValue = "ing_potato";
            so.ApplyModifiedPropertiesWithoutUndo();
            var db = Temp(Object.Instantiate(settings.knowledgeDatabase));
            so = new SerializedObject(db);
            so.FindProperty("races").GetArrayElementAtIndex(0).objectReferenceValue = race;
            so.ApplyModifiedPropertiesWithoutUndo();
            settings.knowledgeDatabase = db;

            var note = Note(Customer("tom", "톰", Species.Human));
            Assert.AreEqual(NoteSectionState.Empty, note.Disliked.State);
            Assert.AreEqual("없음", note.Disliked.Message);
            CollectionAssert.AreEqual(new[] { "토마토를 좋아해요", "감자를 좋아해요" }, note.Preferred.Items.Select(x => x.text));
        }

        [Test]
        public void 종족을_모르는_손님도_멈추지_않는다()
        {
            settings.speciesLinks.Clear();
            LogAssert.Expect(LogType.Warning, new Regex("종족을 찾을 수 없어요"));
            var note = Note(Customer("tom", "톰", Species.Human));
            Assert.IsNull(note.RaceId);
            Assert.AreEqual("???", note.GuestText);
            Assert.AreEqual(NoteSectionState.Locked, note.Preferred.State);
        }

        [TestCase("토마토", "토마토를 좋아해요")]
        [TestCase("당근", "당근을 좋아해요")]
        [TestCase("Corn", "Corn를 좋아해요")]
        public void 조사가_받침에_맞는다(string name, string expected) =>
            Assert.AreEqual(expected, CustomerNote.FillLine("{ingredient}{을/를} 좋아해요", name));

        [Test]
        public void 실제_설정_데이터에_문제가_없다() => CollectionAssert.IsEmpty(settings.Validate());
    }
}
