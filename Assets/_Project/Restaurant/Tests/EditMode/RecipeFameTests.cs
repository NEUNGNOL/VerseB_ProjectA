using System.Collections.Generic;
using Farm.Data;
using Farm.Restaurant;
using Farm.Save;
using NUnit.Framework;

namespace Farm.Tests
{
    /// <summary>마을 인지도(판매 수·이름 퍼짐)와 어제까지 이어지는 소문.</summary>
    public class RecipeFameTests
    {
        private TestFixtureData d;

        private static readonly OrderType[] All = (OrderType[])System.Enum.GetValues(typeof(OrderType));

        [SetUp]
        public void SetUp() => d = new TestFixtureData();

        [TearDown]
        public void TearDown() => d.Dispose();

        private static ServiceRecord Rec(CustomerData c, RecipeData r, JudgeGrade g) =>
            new ServiceRecord(c, new Order(c, OrderType.Ingredient, null, DishTag.None, null, ""),
                new JudgeResult(g, r, r != null ? r.Price : 0, 0));

        private static OrderContext Ctx(RecipeFameTracker fame = null, IReadOnlyList<HeardDish> yesterday = null,
            System.Random rng = null, params OrderType[] pool) =>
            new OrderContext(pool.Length > 0 ? pool : All, () => 0, 99,
                fame != null ? fame.IsNameKnown : (System.Func<RecipeData, bool>)(_ => false), rng,
                yesterdayDishes: yesterday);

        // ---------- 판매 수 · 이름 퍼짐 ----------

        [Test]
        public void 완벽_괜찮음만_판매로_센다()
        {
            var fame = new RecipeFameTracker(new InMemoryRecipeFameStore(), 3);
            var result = fame.RecordDay(new[]
            {
                Rec(d.Tom, d.HashBrown, JudgeGrade.Perfect),
                Rec(d.Roy, d.HashBrown, JudgeGrade.Okay),
                Rec(d.Magda, d.HashBrown, JudgeGrade.Fail),
                Rec(d.Magda, d.HashBrown, JudgeGrade.Disliked),
                Rec(d.Tom, null, JudgeGrade.Fail),
            });
            Assert.IsTrue(result.Saved);
            Assert.AreEqual(2, fame.GetSales(d.HashBrown));
            Assert.IsFalse(fame.IsNameKnown(d.HashBrown));
            CollectionAssert.IsEmpty(result.NewlyKnown);
        }

        [Test]
        public void 기준_판매수에_닿으면_이름이_퍼진다_누적()
        {
            var fame = new RecipeFameTracker(new InMemoryRecipeFameStore(), 3);
            fame.RecordDay(new[] { Rec(d.Tom, d.HashBrown, JudgeGrade.Perfect), Rec(d.Roy, d.HashBrown, JudgeGrade.Okay) });
            Assert.IsFalse(fame.IsNameKnown(d.HashBrown));

            var day2 = fame.RecordDay(new[] { Rec(d.Tom, d.HashBrown, JudgeGrade.Perfect), Rec(d.Tom, d.Stew, JudgeGrade.Perfect) });
            Assert.IsTrue(fame.IsNameKnown(d.HashBrown));
            Assert.IsFalse(fame.IsNameKnown(d.Stew));
            CollectionAssert.AreEqual(new[] { d.HashBrown }, day2.NewlyKnown);

            // 이미 퍼진 요리는 다시 '새로 퍼짐'에 들어가지 않는다.
            var day3 = fame.RecordDay(new[] { Rec(d.Tom, d.HashBrown, JudgeGrade.Perfect) });
            CollectionAssert.IsEmpty(day3.NewlyKnown);
            Assert.AreEqual(4, fame.GetSales(d.HashBrown));
        }

        [Test]
        public void 저장소를_못쓰면_저장실패로_알린다()
        {
            var fame = new RecipeFameTracker(new BrokenStore(), 3);
            var result = fame.RecordDay(new[] { Rec(d.Tom, d.HashBrown, JudgeGrade.Perfect) });
            Assert.IsFalse(result.Saved);
            Assert.AreEqual(0, fame.GetSales(d.HashBrown));
        }

        [Test]
        public void 기준은_최소_1()
        {
            Assert.AreEqual(1, new RecipeFameTracker(new InMemoryRecipeFameStore(), 0).NameKnownSales);
        }

        private class BrokenStore : IRecipeFameStore
        {
            public bool IsAvailable => false;
            public int GetSales(string recipeId) => 0;
            public bool TryAddSales(IReadOnlyDictionary<string, int> sales) => false;
        }

        // ---------- 이름형 ----------

        [Test]
        public void 이름형은_이름이_퍼진_요리만_주문한다()
        {
            var fame = new RecipeFameTracker(new InMemoryRecipeFameStore(), 3);
            var ann = Ann();
            try
            {
                // 아직 아무 요리도 안 퍼짐 → 재료형
                Assert.AreEqual(OrderType.Ingredient,
                    OrderGenerator.Create(ann, null, d.Recipes, Ctx(fame, pool: OrderType.Name)).Type);

                fame.RecordDay(new[]
                {
                    Rec(d.Tom, d.HashBrown, JudgeGrade.Perfect), Rec(d.Tom, d.HashBrown, JudgeGrade.Perfect),
                    Rec(d.Tom, d.HashBrown, JudgeGrade.Perfect),
                });
                for (int seed = 0; seed < 20; seed++)
                {
                    var o = OrderGenerator.Create(ann, null, d.Recipes, Ctx(fame, rng: new System.Random(seed), pool: OrderType.Name));
                    if (o.Type != OrderType.Name) continue;
                    Assert.AreEqual(d.HashBrown, o.TargetRecipe);
                    Assert.AreEqual("해시브라운 주세요!", o.DisplayText);
                }
                var fixedOrder = OrderGenerator.Create(ann, null, d.Recipes, Ctx(fame, pool: OrderType.Name));
                Assert.AreEqual(OrderType.Name, fixedOrder.Type);
                Assert.AreEqual(d.HashBrown, fixedOrder.TargetRecipe);
            }
            finally { UnityEngine.Object.DestroyImmediate(ann); }
        }

        [Test]
        public void 이름형_원하는재료가_없는_퍼진요리면_요리의_재료로_판정한다()
        {
            var fame = new RecipeFameTracker(new InMemoryRecipeFameStore(), 1);
            fame.RecordDay(new[] { Rec(d.Tom, d.TomatoSoup, JudgeGrade.Perfect) });
            var ann = Ann(); // 감자를 원하지만 퍼진 요리는 토마토 수프뿐
            try
            {
                var o = OrderGenerator.Create(ann, null, d.Recipes, Ctx(fame, pool: OrderType.Name));
                Assert.AreEqual(OrderType.Name, o.Type);
                Assert.AreEqual(d.TomatoSoup, o.TargetRecipe);
                Assert.AreEqual(d.Tomato, o.WantedIngredient);
                Assert.AreEqual(JudgeGrade.Perfect, CookingJudge.GradeAgainstOrder(o, d.TomatoSoup));
                Assert.AreEqual(JudgeGrade.Okay, CookingJudge.GradeAgainstOrder(o, d.GrilledTomato));
                Assert.AreEqual(JudgeGrade.Fail, CookingJudge.GradeAgainstOrder(o, d.HashBrown));
            }
            finally { UnityEngine.Object.DestroyImmediate(ann); }
        }

        [Test]
        public void 이름형은_싫어하는_재료가_든_요리를_고르지_않는다()
        {
            var fame = new RecipeFameTracker(new InMemoryRecipeFameStore(), 1);
            fame.RecordDay(new[] { Rec(d.Tom, d.Stew, JudgeGrade.Perfect) }); // 스튜 = 감자 + 토마토
            var noTomato = UnityEngine.ScriptableObject.CreateInstance<CustomerData>();
            noTomato.EditorSetup("nt", "토마토싫어", Species.Human, OrderType.Name, d.Potato, DishTag.None, "",
                new[] { d.Potato }, new[] { d.Tomato }, null);
            try
            {
                var o = OrderGenerator.Create(noTomato, null, d.Recipes, Ctx(fame, pool: OrderType.Name));
                Assert.AreEqual(OrderType.Ingredient, o.Type);
            }
            finally { UnityEngine.Object.DestroyImmediate(noTomato); }
        }

        private CustomerData Ann()
        {
            var ann = UnityEngine.ScriptableObject.CreateInstance<CustomerData>();
            ann.EditorSetup("ann", "앤", Species.Human, OrderType.Name, d.Potato, DishTag.None, "",
                new[] { d.Potato }, null, null);
            return ann;
        }

        // ---------- 소문형: 어제까지 ----------

        [Test]
        public void 소문은_완벽_괜찮음만_다음날로_넘어간다()
        {
            var list = RumorBoard.FromRecords(new[]
            {
                Rec(d.Tom, d.HashBrown, JudgeGrade.Perfect),
                Rec(d.Magda, d.TomatoSoup, JudgeGrade.Okay),
                Rec(d.Tom, d.Stew, JudgeGrade.Fail),
                Rec(d.Tom, null, JudgeGrade.Fail),
            });
            Assert.AreEqual(2, list.Count);
            Assert.AreEqual("톰", list[0].CustomerName);
            Assert.AreEqual(d.HashBrown, list[0].Recipe);
            Assert.AreEqual("magda", list[1].CustomerId);
        }

        [Test]
        public void 오늘_소문이_없어도_어제_소문으로_소문형이_나온다()
        {
            var yesterday = new List<HeardDish> { new HeardDish("tom", "톰", d.HashBrown) };
            // 로이: 소문형 손님. 오늘 기록 없음.
            var o = OrderGenerator.Create(d.Roy, null, d.Recipes, Ctx(yesterday: yesterday, pool: OrderType.Rumor));
            Assert.AreEqual(OrderType.Rumor, o.Type);
            Assert.AreEqual(d.HashBrown, o.TargetRecipe);
            StringAssert.Contains("톰 님이 먹었다는", o.DisplayText);

            // 소문이 하나도 없으면 재료형
            var none = OrderGenerator.Create(d.Roy, null, d.Recipes, Ctx(pool: OrderType.Rumor));
            Assert.AreEqual(OrderType.Ingredient, none.Type);
        }

        [Test]
        public void 오늘_소문이_어제_소문보다_먼저()
        {
            var yesterday = new List<HeardDish> { new HeardDish("tom", "톰", d.HashBrown) };
            var today = new List<ServiceRecord> { Rec(d.Magda, d.BakedPotato, JudgeGrade.Perfect) };
            var heard = RumorBoard.Find(d.Roy, d.Potato, today, yesterday);
            Assert.AreEqual(d.BakedPotato, heard.Recipe);
            Assert.AreEqual("마그다", heard.CustomerName);
        }

        [Test]
        public void 자기가_먹은_요리는_소문이_아니다()
        {
            var yesterday = new List<HeardDish> { new HeardDish("roy", "로이", d.HashBrown) };
            var today = new List<ServiceRecord> { Rec(d.Roy, d.BakedPotato, JudgeGrade.Perfect) };
            Assert.IsNull(RumorBoard.Find(d.Roy, null, today, yesterday));
        }

        [Test]
        public void 어제_소문도_원하는_재료가_든_요리만()
        {
            var yesterday = new List<HeardDish> { new HeardDish("tom", "톰", d.HashBrown) }; // 감자 요리
            Assert.IsNull(RumorBoard.Find(d.Roy, d.Tomato, null, yesterday));
            Assert.IsNotNull(RumorBoard.Find(d.Roy, d.Potato, null, yesterday));
        }

        [Test]
        public void 랜덤_주문에서도_어제_소문이_후보가_된다()
        {
            // 로이는 토마토를 좋아한다 → 토마토 요리 소문
            var yesterday = new List<HeardDish> { new HeardDish("tom", "톰", d.TomatoSoup) };
            bool sawRumor = false;
            for (int seed = 0; seed < 40 && !sawRumor; seed++)
            {
                var o = OrderGenerator.Create(d.Roy, null, d.Recipes,
                    Ctx(yesterday: yesterday, rng: new System.Random(seed), pool: OrderType.Rumor));
                if (o.Type == OrderType.Rumor) sawRumor = true;
            }
            Assert.IsTrue(sawRumor);
        }

        // ---------- 레스토랑 세이브 v2 ----------

        [Test]
        public void 세이브_v1은_어제소문_빈목록으로_v2가_된다()
        {
            var back = SaveSerializer.FromJson("{\"schemaVersion\":1,\"day\":3,\"gold\":10}");
            Assert.AreEqual(2, back.schemaVersion);
            Assert.AreEqual(3, back.day);
            Assert.IsNotNull(back.yesterdayDishes);
            Assert.AreEqual(0, back.yesterdayDishes.Count);
        }

        [Test]
        public void 세이브_어제소문_왕복()
        {
            var data = new SaveData { day = 2 };
            data.yesterdayDishes.Add(new RumorEntry("hash_brown", "tom", "톰"));
            var back = SaveSerializer.FromJson(SaveSerializer.ToJson(data));
            Assert.AreEqual(1, back.yesterdayDishes.Count);
            Assert.AreEqual("hash_brown", back.yesterdayDishes[0].recipeId);
            Assert.AreEqual("톰", back.yesterdayDishes[0].customerName);
        }
    }
}
