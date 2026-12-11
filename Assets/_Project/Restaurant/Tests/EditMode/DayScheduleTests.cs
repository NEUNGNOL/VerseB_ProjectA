using System.Collections.Generic;
using Farm.Data;
using Farm.Restaurant;
using NUnit.Framework;
using UnityEngine;
using static Farm.Tests.TestFixtureData;

namespace Farm.Tests
{
    /// <summary>날짜별 손님 스케줄 + 주문 유형 등장 조건.</summary>
    public class DayScheduleTests
    {
        private TestFixtureData d;
        private DayScheduleData schedule;

        private static readonly OrderType[] All = (OrderType[])System.Enum.GetValues(typeof(OrderType));

        [SetUp]
        public void SetUp()
        {
            d = new TestFixtureData();
            schedule = ScriptableObject.CreateInstance<DayScheduleData>();
            schedule.EditorSetDays(new List<DayScheduleData.DayEntry>
            {
                Entry(1, 0, new[] { d.Tom, d.Mungchi }, OrderType.Ingredient, OrderType.Picture),
                Entry(3, 2, new[] { d.Roy, d.Magda, d.Toto }, OrderType.Ingredient, OrderType.Rumor)
            });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(schedule);
            d.Dispose();
        }

        private static DayScheduleData.DayEntry Entry(int day, int count, CustomerData[] order, params OrderType[] pool) =>
            new DayScheduleData.DayEntry
            {
                day = day, customerCount = count,
                npcOrder = new List<CustomerData>(order),
                orderTypePool = new List<OrderType>(pool)
            };

        private static OrderContext Ctx(int discovered = 0, int feelingAt = 3, bool nameKnown = false,
            params OrderType[] pool) =>
            new OrderContext(pool.Length > 0 ? pool : All, () => discovered, feelingAt, _ => nameKnown);

        // ---------- 스케줄 ----------

        [Test]
        public void 일차별_손님_순서대로()
        {
            CollectionAssert.AreEqual(new[] { d.Tom, d.Mungchi }, schedule.GetPlan(1).Customers);
        }

        [Test]
        public void 손님수가_0이면_목록_전체_작으면_앞에서부터()
        {
            Assert.AreEqual(2, schedule.GetPlan(1).Customers.Count);
            CollectionAssert.AreEqual(new[] { d.Roy, d.Magda }, schedule.GetPlan(3).Customers);
        }

        [Test]
        public void 손님수가_목록보다_크면_목록길이까지만()
        {
            schedule.EditorSetDays(new List<DayScheduleData.DayEntry> { Entry(1, 10, new[] { d.Tom }) });
            Assert.AreEqual(1, schedule.GetPlan(1).Customers.Count);
        }

        [Test]
        public void 정해둔_날이_없으면_이전날_마지막날_반복()
        {
            CollectionAssert.AreEqual(new[] { d.Tom, d.Mungchi }, schedule.GetPlan(2).Customers);  // 2일차 → 1일차
            CollectionAssert.AreEqual(new[] { d.Roy, d.Magda }, schedule.GetPlan(10).Customers);   // 마지막 3일차 반복
        }

        [Test]
        public void 스케줄이_비면_null()
        {
            schedule.EditorSetDays(new List<DayScheduleData.DayEntry>());
            Assert.IsNull(schedule.GetPlan(1));
        }

        [Test]
        public void 풀은_그날_설정대로()
        {
            var plan = schedule.GetPlan(3);
            CollectionAssert.AreEquivalent(new[] { OrderType.Ingredient, OrderType.Rumor }, plan.OrderTypePool);
        }

        // ---------- 주문 유형 조건 ----------

        [Test]
        public void 재료형은_항상() =>
            Assert.AreEqual(OrderType.Ingredient, OrderTypeRules.Resolve(d.Tom, Ctx(pool: OrderType.Picture)));

        [Test]
        public void 그림형은_펫이고_풀에_있을때()
        {
            Assert.AreEqual(OrderType.Picture, OrderTypeRules.Resolve(d.Mungchi, Ctx(pool: OrderType.Picture)));
            Assert.AreEqual(OrderType.Ingredient, OrderTypeRules.Resolve(d.Mungchi, Ctx(pool: OrderType.Ingredient)));
        }

        [Test]
        public void 느낌형은_발견요리수만_본다()
        {
            Assert.AreEqual(OrderType.Ingredient, OrderTypeRules.Resolve(d.Magda, Ctx(discovered: 2)));
            // 풀에 느낌형이 없어도 발견 요리 수가 되면 열린다
            Assert.AreEqual(OrderType.Feeling, OrderTypeRules.Resolve(d.Magda, Ctx(discovered: 3, pool: OrderType.Ingredient)));
        }

        [Test]
        public void 소문형은_풀에_있을때()
        {
            Assert.AreEqual(OrderType.Rumor, OrderTypeRules.Resolve(d.Roy, Ctx(pool: OrderType.Rumor)));
            Assert.AreEqual(OrderType.Ingredient, OrderTypeRules.Resolve(d.Roy, Ctx(pool: OrderType.Ingredient)));
        }

        [Test]
        public void 이름형은_풀에_있어도_이름이_안퍼지면_재료형()
        {
            var nameCustomer = ScriptableObject.CreateInstance<CustomerData>();
            nameCustomer.EditorSetup("ann", "앤", Species.Human, OrderType.Name, d.Potato, DishTag.None, "",
                null, null, null);
            try
            {
                var notKnown = OrderGenerator.Create(nameCustomer, null, d.Recipes, Ctx(nameKnown: false, pool: OrderType.Name));
                Assert.AreEqual(OrderType.Ingredient, notKnown.Type);

                var known = OrderGenerator.Create(nameCustomer, null, d.Recipes, Ctx(nameKnown: true, pool: OrderType.Name));
                Assert.AreEqual(OrderType.Name, known.Type);

                var notInPool = OrderGenerator.Create(nameCustomer, null, d.Recipes, Ctx(nameKnown: true, pool: OrderType.Ingredient));
                Assert.AreEqual(OrderType.Ingredient, notInPool.Type);
            }
            finally
            {
                Object.DestroyImmediate(nameCustomer);
            }
        }

        [Test]
        public void 세션은_스케줄_손님과_조건으로_주문을_만든다()
        {
            var stock = new InMemoryIngredientStock();
            stock.Add(d.Potato, 10);
            stock.Add(d.Tomato, 10);
            var plan = schedule.GetPlan(3); // 로이, 마그다 / 풀: 재료형, 소문형
            var s = new DaySession(new DayPlanCustomerSource(plan), d.Recipes, stock, RewardRules.Default,
                new OrderContext(plan.OrderTypePool, () => 0, 3));
            s.Begin();
            Assert.AreEqual(d.Roy, s.CurrentCustomer);
            Assert.AreEqual(OrderType.Ingredient, s.CurrentOrder.Type); // 들은 소문이 없어서 재료형
            s.Serve(Pick(Amt(d.Tomato, 2)), out _);
            Assert.AreEqual(d.Magda, s.CurrentCustomer);
            Assert.AreEqual(OrderType.Ingredient, s.CurrentOrder.Type); // 발견 요리 0개 → 느낌형 아직
        }
    }
}
