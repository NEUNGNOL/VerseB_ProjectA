using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectA.Data.Master;
using ProjectA.Farm;
using ProjectA.Lobby;
using ProjectA.Save;
using UnityEditor;
using UnityEngine;

namespace ProjectA.Knowledge.Tests
{
    /// <summary>지식 해금·보상·연동 규칙. 메모리 저장소만 써서 실제 저장 데이터는 건드리지 않는다.</summary>
    public class KnowledgeFactoryTests
    {
        private class MemoryStore : ISaveStore
        {
            public string raw;
            public bool failWrite;
            public bool HasData() => raw != null;
            public bool TryRead(out string r, out string error) { r = raw; error = null; return true; }
            public bool TryWrite(string r, out string error)
            {
                error = failWrite ? "쓰기 실패" : null;
                if (!failWrite) raw = r;
                return !failWrite;
            }
            public bool TryBackup(string r, out string error) { error = null; return true; }
            public void Delete() => raw = null;
        }

        private KnowledgeFactoryDatabase db;
        private MemoryStore store;
        private SaveService save;
        private FeatureUnlockService features;
        private KnowledgeProgressService progress;
        private KnowledgeRewardService rewards;

        [SetUp]
        public void SetUp()
        {
            db = AssetDatabase.LoadAssetAtPath<KnowledgeFactoryDatabase>(
                "Assets/_Project/KnowledgeFactory/Data/KnowledgeFactoryDatabase.asset");
            store = new MemoryStore();
            Open();
            save.AddGold(100000);
        }

        private void Open()
        {
            save = new SaveService(store);
            save.Load();
            var adapter = new KnowledgeSaveAdapter(save);
            features = new FeatureUnlockService(db, adapter);
            progress = new KnowledgeProgressService(db, adapter, features);
            rewards = new KnowledgeRewardService(db, adapter);
        }

        private static string Id(string race, int stage) => $"know_{race}_{stage}";
        private int Gold => save.Data.player.gold;
        private KnowledgeSlotState State(string id) => progress.GetState(db.FindStage(id));

        private void UnlockTo(string race, int stage)
        {
            for (int i = 1; i <= stage; i++) Assert.AreEqual(UnlockResult.Success, progress.TryUnlock(Id(race, i)));
        }

        [Test]
        public void 데이터는_종족_5개에_단계_5개씩이고_오류가_없다()
        {
            var master = AssetDatabase.LoadAssetAtPath<MasterDatabase>("Assets/_Project/Intro/Data/Master/MasterDatabase.asset");
            CollectionAssert.IsEmpty(db.Validate(master));
            Assert.AreEqual(5, db.Races.Count);
            foreach (var race in db.Races)
                CollectionAssert.AreEqual(new[] { 1000, 2000, 3000, 4000, 5000 }, race.Stages.Select(s => s.UnlockCoinCost));
        }

        [Test]
        public void 처음에는_1단계만_해금할_수_있다()
        {
            Assert.AreEqual(KnowledgeSlotState.Available, State(Id("elf", 1)));
            Assert.AreEqual(KnowledgeSlotState.Locked, State(Id("elf", 2)));
            int before = Gold;
            Assert.AreEqual(UnlockResult.PreviousStageLocked, progress.TryUnlock(Id("elf", 2)));
            Assert.AreEqual(before, Gold);
        }

        [Test]
        public void 해금하면_코인이_정확히_한_번만_줄고_다른_종족은_그대로다()
        {
            int before = Gold;
            Assert.AreEqual(UnlockResult.Success, progress.TryUnlock(Id("human", 1)));
            Assert.AreEqual(UnlockResult.AlreadyUnlocked, progress.TryUnlock(Id("human", 1)));
            Assert.AreEqual(before - 1000, Gold);
            Assert.AreEqual(KnowledgeSlotState.UnlockedClaimed, State(Id("human", 1)), "보상 없는 단계는 바로 완료");
            Assert.AreEqual(KnowledgeSlotState.Available, State(Id("human", 2)));
            Assert.AreEqual(KnowledgeSlotState.Locked, State(Id("pet", 2)));
        }

        [Test]
        public void 코인이_모자라면_해금되지_않는다()
        {
            save.AddGold(999 - Gold);
            Assert.AreEqual(UnlockResult.NotEnoughCoins, progress.TryUnlock(Id("human", 1)));
            Assert.AreEqual(999, Gold);
            save.AddGold(1);
            Assert.AreEqual(UnlockResult.Success, progress.TryUnlock(Id("human", 1)));
            Assert.AreEqual(0, Gold);
        }

        [Test]
        public void 저장에_실패하면_코인과_해금이_모두_되돌아간다()
        {
            UnlockTo("human", 4);
            int before = Gold;
            store.failWrite = true;
            Assert.AreEqual(UnlockResult.SaveFailed, progress.TryUnlock(Id("human", 5)));
            Assert.AreEqual(before, Gold);
            Assert.AreEqual(KnowledgeSlotState.Available, State(Id("human", 5)));
            CollectionAssert.IsEmpty(save.Data.ownedCharacterIds);
        }

        [Test]
        public void 보상은_공통_인벤토리에_한_번만_들어간다()
        {
            Assert.AreEqual(ClaimResult.NotUnlocked, rewards.TryClaim(Id("human", 2)));
            UnlockTo("human", 2);
            Assert.AreEqual(ClaimResult.NoReward, rewards.TryClaim(Id("human", 1)));
            Assert.AreEqual(0, save.GetItemCount("seed_tomato"), "해금만으로는 지급되지 않는다");
            Assert.AreEqual(KnowledgeSlotState.UnlockedUnclaimed, State(Id("human", 2)));

            Assert.AreEqual(ClaimResult.Success, rewards.TryClaim(Id("human", 2)));
            Assert.AreEqual(ClaimResult.AlreadyClaimed, rewards.TryClaim(Id("human", 2)));
            Assert.AreEqual(10, SeedInventory.Collect(save.Data, db.Seeds).Single(s => s.id == "seed_tomato").count);
            Assert.AreEqual(1, save.GetItemCount("ticket_gacha"));
            Assert.AreEqual(1, save.GetItemCount("illust_human_2"));
            Assert.AreEqual(KnowledgeSlotState.UnlockedClaimed, State(Id("human", 2)));
        }

        [Test]
        public void 보상은_이미_가진_씨앗에_더해진다()
        {
            save.Purchase("seed_tomato", 0, 3);
            UnlockTo("human", 2);
            rewards.TryClaim(Id("human", 2));
            Assert.AreEqual(13, save.GetItemCount("seed_tomato"));
            Assert.AreEqual(1, save.Data.inventory.items.Count(i => i.itemId == "seed_tomato"));
        }

        [Test]
        public void 보상_저장에_실패하면_아무것도_지급되지_않고_다시_받을_수_있다()
        {
            UnlockTo("human", 2);
            store.failWrite = true;
            Assert.AreEqual(ClaimResult.SaveFailed, rewards.TryClaim(Id("human", 2)));
            CollectionAssert.IsEmpty(save.Data.inventory.items);
            store.failWrite = false;
            Assert.AreEqual(ClaimResult.Success, rewards.TryClaim(Id("human", 2)));
        }

        [Test]
        public void 다시_불러와도_해금과_수령_상태가_유지된다()
        {
            UnlockTo("demon", 3);
            rewards.TryClaim(Id("demon", 2));
            int gold = Gold;
            Open();
            Assert.AreEqual(gold, Gold);
            Assert.AreEqual(KnowledgeSlotState.UnlockedClaimed, State(Id("demon", 2)));
            Assert.AreEqual(KnowledgeSlotState.UnlockedUnclaimed, State(Id("demon", 3)));
            Assert.AreEqual(KnowledgeSlotState.Available, State(Id("demon", 4)));
        }

        [Test]
        public void 레스토랑은_1단계와_3단계에서_정보를_볼_수_있다()
        {
            IRaceKnowledgeQuery query = features;
            var changed = new List<string>();
            query.KnowledgeChanged += changed.Add;
            Assert.IsFalse(query.CanShowRaceInfo("race_elf"));
            UnlockTo("elf", 2);
            Assert.IsTrue(query.CanShowRaceInfo("race_elf"));
            Assert.IsFalse(query.CanShowRaceInfo("race_human"));
            Assert.IsFalse(query.CanShowDislikedIngredients("race_elf"));
            CollectionAssert.IsEmpty(query.GetDislikedIngredientIds("race_elf"));
            progress.TryUnlock(Id("elf", 3));
            Assert.IsTrue(query.CanShowDislikedIngredients("race_elf"));
            CollectionAssert.AreEqual(new[] { "ing_pepper" }, query.GetDislikedIngredientIds("race_elf"));
            Assert.IsTrue(query.IsStageUnlocked("race_elf", 3));
            CollectionAssert.AreEqual(new[] { "race_elf", "race_elf", "race_elf" }, changed);
            Assert.IsTrue(new FeatureUnlockService(db, save).CanShowRaceInfo("race_elf"), "다른 씬에서 새로 만들어도 같은 답");
        }

        [Test]
        public void 다섯째_단계를_해금하면_로비_캐릭터가_한_번만_추가된다()
        {
            var go = new GameObject("Provider");
            var mock = ScriptableObject.CreateInstance<MockCharacterCollection>();
            try
            {
                var so = new SerializedObject(mock);
                var ids = so.FindProperty("ownedCharacterIds");
                ids.arraySize = 2;
                ids.GetArrayElementAtIndex(0).stringValue = "char_a";
                ids.GetArrayElementAtIndex(1).stringValue = "char_b";
                so.FindProperty("defaultCharacterId").stringValue = "char_a";
                so.ApplyModifiedPropertiesWithoutUndo();
                var provider = go.AddComponent<KnowledgeCharacterProvider>();
                var ps = new SerializedObject(provider);
                ps.FindProperty("baseCollection").objectReferenceValue = mock;
                ps.ApplyModifiedPropertiesWithoutUndo();
                provider.Initialize(save);

                string reward = db.FindRace("race_human").LobbyCharacterIds[0];
                UnlockTo("human", 4);
                Assert.IsFalse(provider.SelectLobbyCharacter(reward), "5단계 전에는 고를 수 없다");
                progress.TryUnlock(Id("human", 5));
                CollectionAssert.AreEqual(new[] { "char_a", "char_b", reward }, provider.OwnedCharacterIds);
                Assert.AreEqual("char_a", provider.LobbyCharacterId, "직접 고르기 전에는 기존 대표 유지");
                Assert.IsTrue(provider.SelectLobbyCharacter(reward));
                save.Data.ownedCharacterIds.Add("char_a");
                Assert.AreEqual(3, provider.OwnedCharacterIds.Count, "중복 등록되지 않는다");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(mock);
            }
        }
    }
}
