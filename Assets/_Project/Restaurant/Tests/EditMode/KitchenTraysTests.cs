using Farm.Restaurant;
using NUnit.Framework;
using static Farm.Tests.TestFixtureData;

namespace Farm.Tests
{
    public class KitchenTraysTests
    {
        private TestFixtureData d;
        private InMemoryIngredientStock warehouse;
        private KitchenTrays trays;

        [SetUp]
        public void SetUp()
        {
            d = new TestFixtureData();
            warehouse = new InMemoryIngredientStock();
            warehouse.Add(d.Potato, 7);
            warehouse.Add(d.Tomato, 3);
            trays = new KitchenTrays(warehouse, new[] { d.Potato, d.Tomato }, 5);
        }

        [TearDown] public void TearDown() => d.Dispose();

        [Test]
        public void FailedRefill_LeavesStockForManualTap_AndAwardsNoWork()
        {
            trays.SetPet(0, true, 0);
            int work = 0;
            trays.PetRefilled += _ => work++;
            Assert.IsTrue(trays.TryConsume(Pick(Amt(d.Potato, 5))));
            trays.AutoRefill();
            Assert.AreEqual(0, trays.GetCount(d.Potato));
            Assert.AreEqual(2, warehouse.GetCount(d.Potato));
            Assert.AreEqual(2, trays.Refill(0));
            Assert.AreEqual(0, work);
        }

        [Test]
        public void 채우면_창고에서_용량만큼_옮긴다()
        {
            trays.RefillAll();
            Assert.AreEqual(5, trays.GetCount(d.Potato));
            Assert.AreEqual(2, warehouse.GetCount(d.Potato));
            Assert.AreEqual(3, trays.GetCount(d.Tomato)); // 창고에 3개뿐
            Assert.AreEqual(0, warehouse.GetCount(d.Tomato));
        }

        [Test]
        public void 펫없는_트레이는_비어도_자동보충_안됨()
        {
            trays.RefillAll();
            trays.TryConsume(Pick(Amt(d.Potato, 5)));
            Assert.AreEqual(0, trays.GetCount(d.Potato));
            Assert.AreEqual(2, warehouse.GetCount(d.Potato));
        }

        [Test]
        public void 펫있는_트레이는_비면_자동보충()
        {
            trays.SetPet(0, true);
            trays.RefillAll();
            trays.TryConsume(Pick(Amt(d.Potato, 5)));
            Assert.AreEqual(2, trays.GetCount(d.Potato)); // 창고 남은 2개
            Assert.AreEqual(0, warehouse.GetCount(d.Potato));
        }

        [Test]
        public void 펫이_자동으로_채우면_알림이_온다_펫_경험치용()
        {
            trays.SetPet(0, true);
            trays.RefillAll();
            int refilled = 0, index = -1;
            trays.PetRefilled += i => { refilled++; index = i; };

            trays.TryConsume(Pick(Amt(d.Potato, 5)));
            Assert.AreEqual(1, refilled);
            Assert.AreEqual(0, index);

            trays.TryConsume(Pick(Amt(d.Potato, 2))); // 창고가 비어 채울 것이 없음 → 알림 없음
            Assert.AreEqual(1, refilled);
        }

        [Test]
        public void 창고까지_비면_펫도_못채운다()
        {
            trays.SetPet(1, true);
            trays.RefillAll();
            trays.TryConsume(Pick(Amt(d.Tomato, 3)));
            Assert.AreEqual(0, trays.GetCount(d.Tomato));
        }

        [Test]
        public void 트레이에_모자라면_아무것도_안뺀다()
        {
            trays.RefillAll();
            Assert.IsFalse(trays.TryConsume(Pick(Amt(d.Tomato, 4))));
            Assert.AreEqual(3, trays.GetCount(d.Tomato));
        }

        [Test]
        public void 직접_채우기는_빈만큼만()
        {
            trays.RefillAll();
            trays.TryConsume(Pick(Amt(d.Potato, 2)));
            Assert.AreEqual(2, trays.Refill(0));
            Assert.AreEqual(5, trays.GetCount(d.Potato));
            Assert.AreEqual(0, warehouse.GetCount(d.Potato));
        }

        [Test]
        public void 세션은_트레이에서_재료를_뺀다()
        {
            trays.RefillAll();
            var s = new DaySession(new FixedCustomerSource(new[] { d.Tom }), d.Recipes, trays, RewardRules.Default);
            s.Begin();
            Assert.AreEqual(ServeStatus.Served, s.Serve(Pick(Amt(d.Potato, 1)), out _));
            Assert.AreEqual(4, trays.GetCount(d.Potato));
            Assert.AreEqual(2, warehouse.GetCount(d.Potato));
        }
    }
}
