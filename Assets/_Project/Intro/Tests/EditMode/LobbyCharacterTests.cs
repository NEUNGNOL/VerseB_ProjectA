using System.Collections.Generic;
using NUnit.Framework;
using ProjectA.Lobby;
using ProjectA.Save;
using UnityEngine;

namespace ProjectA.Tests
{
    /// <summary>로비 캐릭터 선택·저장·기본값 대체. 실제 저장 데이터는 건드리지 않는다.</summary>
    public class LobbyCharacterTests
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

        private class TestProvider : CharacterCollectionProvider
        {
            public List<string> owned = new List<string> { "a", "b", "c" };
            public string defaultId = "b";
            public override IReadOnlyList<string> OwnedCharacterIds => owned;
            protected override string DefaultCharacterId => defaultId;
        }

        private MemoryStore store;
        private SaveService save;
        private TestProvider provider;

        [SetUp]
        public void SetUp()
        {
            store = new MemoryStore();
            save = new SaveService(store);
            save.Load();
            provider = new GameObject("TestProvider").AddComponent<TestProvider>();
            provider.Initialize(save);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(provider.gameObject);

        [Test]
        public void 고른_적이_없으면_기본_캐릭터() => Assert.AreEqual("b", provider.LobbyCharacterId);

        [Test]
        public void 선택하면_저장되고_다시_불러와도_유지()
        {
            string notified = null;
            provider.LobbyCharacterChanged += id => notified = id;
            Assert.IsTrue(provider.SelectLobbyCharacter("c"));
            Assert.AreEqual("c", notified);

            var reloaded = new SaveService(store);
            reloaded.Load();
            provider.Initialize(reloaded);
            Assert.AreEqual("c", provider.LobbyCharacterId);
        }

        [Test]
        public void 보유하지_않은_캐릭터는_선택할_수_없음()
        {
            Assert.IsFalse(provider.SelectLobbyCharacter("x"));
            Assert.IsFalse(provider.SelectLobbyCharacter(null));
            Assert.AreEqual("b", provider.LobbyCharacterId);
        }

        [Test]
        public void 저장된_캐릭터가_목록에_없으면_대체하고_돌아오면_복귀()
        {
            provider.SelectLobbyCharacter("c");
            provider.owned.Remove("c");
            Assert.AreEqual("b", provider.LobbyCharacterId);
            provider.owned.Remove("b");
            Assert.AreEqual("a", provider.LobbyCharacterId);
            provider.owned.Add("c");
            Assert.AreEqual("c", provider.LobbyCharacterId);
        }

        [Test]
        public void 보유_목록이_비면_null()
        {
            provider.owned.Clear();
            Assert.IsNull(provider.LobbyCharacterId);
        }

        [Test]
        public void 저장에_실패하면_기존_캐릭터_유지()
        {
            provider.SelectLobbyCharacter("a");
            store.failWrite = true;
            Assert.IsFalse(provider.SelectLobbyCharacter("c"));
            Assert.AreEqual("a", provider.LobbyCharacterId);
        }

        [Test]
        public void 선택해도_플레이어_정보는_그대로()
        {
            string before = JsonUtility.ToJson(save.Data.player);
            provider.SelectLobbyCharacter("c");
            Assert.AreEqual(before, JsonUtility.ToJson(save.Data.player));
        }

        [Test]
        public void 새_필드가_없는_이전_저장도_불러옴()
        {
            string payload = "{\"saveVersion\":1,\"prologueCompleted\":true,\"player\":{\"nickname\":\"하루\",\"gold\":321}}";
            // 이전 버전이 쓴 봉투를 그대로 재현
            string raw = JsonUtility.ToJson(new Envelope { format = 1, checksum = SaveSerializer.Checksum(payload), payload = payload });
            Assert.IsTrue(SaveSerializer.TryDeserialize(raw, out var data, out string error), error);
            Assert.AreEqual(321, data.player.gold);
            Assert.AreEqual("", data.lobbyCharacterId);
            Assert.IsNotNull(data.ownedCharacterIds);
        }

        [System.Serializable]
        private class Envelope { public int format; public string checksum; public string payload; }
    }
}
