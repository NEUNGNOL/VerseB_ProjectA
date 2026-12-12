using System.Collections.Generic;
using Gacha.Core;
using NUnit.Framework;

namespace Gacha.Tests
{
    /// <summary>숲으로 돌려보내기 규칙 (PetReleaseService + 메모리 가짜 칸).</summary>
    public class PetReleaseTests
    {
        private sealed class FakePetRoster : IPetRoster
        {
            public bool available = true;
            public bool failSave;
            public int slots = 9;
            public readonly List<OwnedPet> pets = new List<OwnedPet>();

            public bool IsAvailable => available;
            public int PetSlots => slots;
            public IReadOnlyList<OwnedPet> OwnedPets => new List<OwnedPet>(pets);

            public bool TryRemovePet(string instanceId)
            {
                if (failSave) return false;
                return pets.RemoveAll(p => p.InstanceId == instanceId) > 0;
            }
        }

        private static FakePetRoster Roster()
        {
            var roster = new FakePetRoster();
            roster.pets.Add(new OwnedPet("a1", "pet_a", 1, ""));
            roster.pets.Add(new OwnedPet("a2", "pet_a", 1, ""));
            roster.pets.Add(new OwnedPet("b1", "pet_b", 3, "farm"));
            return roster;
        }

        [Test]
        public void 대기_중인_펫을_돌려보내면_그_한_마리만_빠진다()
        {
            var roster = Roster();
            Assert.AreEqual(ReleaseFail.None, new PetReleaseService(roster).Release("a2"));
            Assert.AreEqual(2, roster.pets.Count);
            Assert.AreEqual("a1", roster.pets[0].InstanceId); // 같은 종류의 다른 펫은 남는다
            Assert.AreEqual("b1", roster.pets[1].InstanceId);
        }

        [Test]
        public void 일하는_펫은_돌려보낼_수_없다()
        {
            var roster = Roster();
            Assert.AreEqual(ReleaseFail.Working, new PetReleaseService(roster).Release("b1"));
            Assert.AreEqual(3, roster.pets.Count);
        }

        [Test]
        public void 없는_펫과_빈_id는_NotFound()
        {
            var service = new PetReleaseService(Roster());
            Assert.AreEqual(ReleaseFail.NotFound, service.Release("zz"));
            Assert.AreEqual(ReleaseFail.NotFound, service.Release(null));
        }

        [Test]
        public void 저장에_실패하면_SaveFailed_펫은_그대로()
        {
            var roster = Roster();
            roster.failSave = true;
            Assert.AreEqual(ReleaseFail.SaveFailed, new PetReleaseService(roster).Release("a1"));
            Assert.AreEqual(3, roster.pets.Count);
        }

        [Test]
        public void 세이브를_못_쓰면_StoreUnavailable()
        {
            var roster = Roster();
            roster.available = false;
            Assert.AreEqual(ReleaseFail.StoreUnavailable, new PetReleaseService(roster).Check("a1"));
            Assert.AreEqual(ReleaseFail.StoreUnavailable, new PetReleaseService(null).Check("a1"));
        }

        [Test]
        public void 조사는_받침에_따라_바뀐다()
        {
            Assert.AreEqual("을", PetText.Josa("몽실", "을", "를"));
            Assert.AreEqual("를", PetText.Josa("포포", "을", "를"));
            Assert.AreEqual("이", PetText.Josa("화롱", "이", "가"));
            Assert.AreEqual("가", PetText.Josa("pet_x", "이", "가")); // 한글이 아니면 받침 없음으로
        }
    }
}
