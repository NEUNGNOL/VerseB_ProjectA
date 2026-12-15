using System.Collections.Generic;
using Farm.Data;
using Farm.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace Farm.Tests
{
    /// <summary>손님 구성 · 주문 랜덤 (고정 시드로 확인).</summary>
    public class RandomOrderTests
    {
        private TestFixtureData d;
        private DayScheduleData schedule;
        private CustomerData picky; // 사람, 선호: 감자·토마토, 싫어함: 토마토

        private static readonly OrderType[] All = (OrderType[])System.Enum.GetValues(typeof(OrderType));

        [SetUp]
        public void SetUp()
        {
            d = new TestFixtureData();
            schedule = ScriptableObject.CreateInstance<DayScheduleData>();
            schedule.EditorSetDays(new List<DayScheduleData.DayEntry>
            {
                new DayScheduleData.DayEntry
                {
                    day = 1, customerCount = 3,
                    npcOrder = new List<CustomerData> { d.Tom, d.Roy, d.Magda, d.Mungchi, d.Toto },
                    orderTypePool = new List<OrderType> { OrderType.Ingredient, OrderType.Picture }
                }
            });
            picky = ScriptableObject.CreateInstance<CustomerData>();
            picky.EditorSetup("picky", "까다", Species.Human, OrderType.Ingredient, null, DishTag.None, "",
                new[] { d.Potato, d.Tomato }, new[] { d.Tomato }, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(schedule);
            Object.DestroyImmediate(picky);
            d.Dispose();
        }

        private OrderContext Ctx(System.Random rng, int discovered = 0, params OrderType[] pool) =>
            new OrderContext(pool.Length > 0 ? pool : All, () => discovered, 3, _ => false, rng);

        [Test]
        public void 후보중_손님수만큼_중복없이_뽑는다()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var c = schedule.GetPlan(1, new System.Random(seed)).Customers;
                Assert.AreEqual(3, c.Count);
                CollectionAssert.AllItemsAreUnique(c);
            }
        }

        [Test]
        public void 같은_시드면_같은_구성()
        {
            CollectionAssert.AreEqual(schedule.GetPlan(1, new System.Random(7)).Customers,
                schedule.GetPlan(1, new System.Random(7)).Customers);
        }

        [Test]
        public void 시드가_다르면_구성이_달라질수있다()
        {
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 30; seed++)
            {
                var names = new List<string>();
                foreach (var c in schedule.GetPlan(1, new System.Random(seed)).Customers) names.Add(c.Id);
                seen.Add(string.Join(",", names));
            }
            Assert.Greater(seen.Count, 5);
        }

        [Test]
        public void 반복되는_날은_SourceDay로_알려준다()
        {
            Assert.AreEqual(1, schedule.GetPlan(5, new System.Random(1)).SourceDay);
        }

        [Test]
        public void 펫은_항상_그림형()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var o = OrderGenerator.Create(d.Mungchi, null, d.Recipes, Ctx(new System.Random(seed), 10));
                Assert.AreEqual(OrderType.Picture, o.Type);
            }
        }

        [Test]
        public void 사람은_풀과_조건안에서만_유형이_나온다()
        {
            var types = new HashSet<OrderType>();
            for (int seed = 0; seed < 50; seed++)
            {
                var ctx = Ctx(new System.Random(seed), 0, OrderType.Ingredient, OrderType.Picture, OrderType.Name);
                types.Add(OrderGenerator.Create(d.Roy, null, d.Recipes, ctx).Type);
            }
            // 발견 요리 0개 → 느낌형 없음, 소문 없음, 이름 안 퍼짐 → 재료형만
            CollectionAssert.AreEquivalent(new[] { OrderType.Ingredient }, types);
        }

        [Test]
        public void 느낌형이_열리면_사람손님도_느낌형이_나온다()
        {
            var types = new HashSet<OrderType>();
            for (int seed = 0; seed < 50; seed++)
            {
                var o = OrderGenerator.Create(d.Tom, null, d.Recipes, Ctx(new System.Random(seed), 3, OrderType.Ingredient));
                types.Add(o.Type);
                if (o.Type == OrderType.Feeling)
                {
                    Assert.AreNotEqual(DishTag.None, o.WantedTags);
                    Assert.IsFalse(string.IsNullOrEmpty(o.DisplayText));
                }
            }
            CollectionAssert.AreEquivalent(new[] { OrderType.Ingredient, OrderType.Feeling }, types);
        }

        [Test]
        public void 원하는_재료는_선호중_랜덤이고_싫어하는_재료는_안나온다()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var o = OrderGenerator.Create(picky, null, d.Recipes, Ctx(new System.Random(seed), 0, OrderType.Ingredient));
                Assert.AreEqual(d.Potato, o.WantedIngredient);
            }
        }

        [Test]
        public void 선호_재료가_여럿이면_원하는_재료가_달라진다()
        {
            var seen = new HashSet<IngredientData>();
            picky.EditorSetup("picky", "까다", Species.Human, OrderType.Ingredient, null, DishTag.None, "",
                new[] { d.Potato, d.Tomato }, null, null);
            for (int seed = 0; seed < 30; seed++)
                seen.Add(OrderGenerator.Create(picky, null, d.Recipes, Ctx(new System.Random(seed), 0, OrderType.Ingredient)).WantedIngredient);
            Assert.AreEqual(2, seen.Count);
        }

        [Test]
        public void 금기_재료도_제외한다()
        {
            picky.EditorSetup("picky", "까다", Species.Human, OrderType.Ingredient, null, DishTag.None, "",
                new[] { d.Potato, d.Tomato }, null, null);
            for (int seed = 0; seed < 30; seed++)
            {
                var ctx = new OrderContext(new[] { OrderType.Ingredient }, () => 0, 3, _ => false,
                    new System.Random(seed), (c, ing) => ing == d.Potato);
                Assert.AreEqual(d.Tomato, OrderGenerator.Create(picky, null, d.Recipes, ctx).WantedIngredient);
            }
        }

        [Test]
        public void 재료를_직접_적은_대사는_다른_재료면_기본대사()
        {
            // 톰 대사 "감자 하나 넣은 걸로 부탁하네!" (fixture), 토마토가 뽑히면 기본 대사
            var tom = ScriptableObject.CreateInstance<CustomerData>();
            tom.EditorSetup("tom2", "톰", Species.Human, OrderType.Ingredient, d.Potato, DishTag.None,
                "감자 하나 넣은 걸로 부탁하네!", new[] { d.Tomato }, null, null);
            try
            {
                for (int seed = 0; seed < 30; seed++)
                {
                    var o = OrderGenerator.Create(tom, null, d.Recipes, Ctx(new System.Random(seed), 0, OrderType.Ingredient));
                    if (o.WantedIngredient == d.Tomato) StringAssert.Contains("토마토", o.DisplayText);
                    else StringAssert.Contains("감자 하나", o.DisplayText);
                }
            }
            finally { Object.DestroyImmediate(tom); }
        }
    }
}
