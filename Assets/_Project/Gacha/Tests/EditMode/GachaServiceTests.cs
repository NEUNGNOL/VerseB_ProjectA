using Gacha.Core;
using NUnit.Framework;

namespace Gacha.Tests
{
    /// <summary>가챠 진행: 티켓·칸 확인 순서, 차감, 저장 실패 시 되돌림 (가짜 저장소).</summary>
    public class GachaServiceTests
    {
        private GachaTestData data;
        private FakeGachaStore store;

        [SetUp]
        public void SetUp()
        {
            data = new GachaTestData();
            store = new FakeGachaStore();
        }

        [TearDown] public void TearDown() => data.Destroy();

        private GachaService Service() => new GachaService(data.Database, store, new SystemRandomSource(1));

        [Test]
        public void 티켓이_없으면_막고_아무것도_안_바뀐다()
        {
            store.tickets = 0;
            var result = Service().Draw(1);
            Assert.AreEqual(DrawFail.NotEnoughTickets, result.Fail);
            Assert.AreEqual(0, store.pets.Count);
            Assert.AreEqual(0, store.commitCount);
        }

        [Test]
        public void 빈칸이_9칸이면_10회는_막고_1회는_된다()
        {
            store.tickets = 10;
            store.slots = 9;
            var service = Service();

            Assert.AreEqual(DrawFail.NotEnoughSlots, service.Draw(10).Fail);
            Assert.AreEqual(10, store.tickets);

            var single = service.Draw(1);
            Assert.IsTrue(single.Success);
            Assert.AreEqual(9, store.tickets);
            Assert.AreEqual(1, store.pets.Count);
        }

        [Test]
        public void 성공하면_티켓을_빼고_펫을_넣는다()
        {
            store.tickets = 12;
            store.slots = 20;
            var result = Service().Draw(10);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(10, result.Pets.Count);
            Assert.AreEqual(2, store.tickets);
            Assert.AreEqual(10, store.pets.Count);
            for (int i = 0; i < 10; i++) Assert.AreEqual(result.Pets[i].Id, store.pets[i]);
        }

        [Test]
        public void 저장에_실패하면_티켓과_펫은_그대로()
        {
            store.tickets = 5;
            store.failSave = true;
            var result = Service().Draw(1);

            Assert.AreEqual(DrawFail.SaveFailed, result.Fail);
            Assert.AreEqual(0, result.Pets.Count);
            Assert.AreEqual(5, store.tickets);
            Assert.AreEqual(0, store.pets.Count);
        }

        [Test]
        public void 티켓과_칸이_둘다_부족하면_티켓_부족을_먼저_알린다()
        {
            store.tickets = 3;
            store.slots = 2;
            Assert.AreEqual(DrawFail.NotEnoughTickets, Service().Check(10));
        }

        [Test]
        public void 일회_십회_말고는_막는다()
        {
            store.tickets = 100;
            store.slots = 100;
            Assert.AreEqual(DrawFail.InvalidCount, Service().Check(5));
            Assert.AreEqual(DrawFail.InvalidCount, Service().Check(0));
        }

        [Test]
        public void 세이브가_없으면_막는다()
        {
            store.available = false;
            store.tickets = 10;
            Assert.AreEqual(DrawFail.StoreUnavailable, Service().Draw(1).Fail);
        }

        [Test]
        public void 데이터가_잘못되면_막는다()
        {
            var bad = new GachaTestData(mythicCount: 0);
            try
            {
                store.tickets = 10;
                var service = new GachaService(bad.Database, store, new SystemRandomSource(1));
                Assert.AreEqual(DrawFail.InvalidData, service.Draw(1).Fail);
                Assert.AreEqual(10, store.tickets);
            }
            finally { bad.Destroy(); }
        }
    }
}
