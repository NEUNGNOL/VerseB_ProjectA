using Farm.Data;
using Farm.Restaurant;
using NUnit.Framework;
using static Farm.Tests.TestFixtureData;

namespace Farm.Tests
{
    public class DaySessionTests
    {
        private TestFixtureData d;
        private InMemoryIngredientStock stock;

        [SetUp]
        public void SetUp()
        {
            d = new TestFixtureData();
            stock = new InMemoryIngredientStock();
            stock.Add(d.Potato, 5);
            stock.Add(d.Tomato, 5);
        }

        [TearDown] public void TearDown() => d.Dispose();

        private DaySession NewSession(params CustomerData[] customers)
        {
            var s = new DaySession(new FixedCustomerSource(customers), d.Recipes, stock, RewardRules.Default);
            s.Begin();
            return s;
        }

        [Test]
        public void 서빙하면_재고가_빠지고_다음손님으로()
        {
            var s = NewSession(d.Tom, d.Magda);
            Assert.AreEqual(d.Tom, s.CurrentCustomer);

            var status = s.Serve(Pick(Amt(d.Potato, 1)), out _);

            Assert.AreEqual(ServeStatus.Served, status);
            Assert.AreEqual(4, stock.GetCount(d.Potato));
            Assert.AreEqual(d.Magda, s.CurrentCustomer);
        }

        [Test]
        public void 재고가_모자라면_서빙안되고_재고도_그대로()
        {
            var s = NewSession(d.Tom);
            var status = s.Serve(Pick(Amt(d.Potato, 6)), out var record);

            Assert.AreEqual(ServeStatus.NotEnoughIngredients, status);
            Assert.IsNull(record);
            Assert.AreEqual(5, stock.GetCount(d.Potato));
            Assert.AreEqual(d.Tom, s.CurrentCustomer);
        }

        [Test]
        public void 마지막손님_뒤에_정산이벤트와_합계()
        {
            var s = NewSession(d.Tom, d.Magda);
            DaySummary summary = null;
            s.DayEnded += x => summary = x;

            s.Serve(Pick(Amt(d.Potato, 1)), out _); // 톰 완벽 30 + 팁 6
            s.Serve(Pick(Amt(d.Tomato, 1)), out _); // 마그다 괜찮음 30

            Assert.IsTrue(s.IsFinished);
            Assert.IsNotNull(summary);
            Assert.AreEqual(60, summary.Sales);
            Assert.AreEqual(6, summary.Tips);
            Assert.AreEqual(66, summary.Total);
            Assert.AreEqual(1, summary.CountOf(JudgeGrade.Perfect));
            Assert.AreEqual(1, summary.CountOf(JudgeGrade.Okay));
        }

        [Test]
        public void 중간에_영업종료해도_정산된다()
        {
            var s = NewSession(d.Tom, d.Magda, d.Toto);
            DaySummary summary = null;
            s.DayEnded += x => summary = x;

            s.Serve(Pick(Amt(d.Potato, 1)), out _);
            s.EndDay();

            Assert.IsTrue(s.IsFinished);
            Assert.AreEqual(1, summary.Records.Count);
        }

        [Test]
        public void 로이는_톰이_먹은_요리를_소문으로_주문()
        {
            var s = NewSession(d.Tom, d.Roy);
            s.Serve(Pick(Amt(d.Potato, 1)), out _);

            var order = s.CurrentOrder;
            Assert.AreEqual(OrderType.Rumor, order.Type);
            Assert.AreEqual(d.BakedPotato, order.TargetRecipe);
            StringAssert.Contains("톰", order.DisplayText);
            StringAssert.Contains("감자", order.DisplayText);
        }

        [Test]
        public void 로이는_소문이_없으면_좋아하는재료로_재료형주문()
        {
            var s = NewSession(d.Roy);
            Assert.AreEqual(OrderType.Ingredient, s.CurrentOrder.Type);
            Assert.AreEqual(d.Tomato, s.CurrentOrder.WantedIngredient);
        }

        [Test]
        public void 로이_소문요리를_정확히_주면_완벽_재료만맞으면_괜찮음()
        {
            var s = NewSession(d.Tom, d.Roy, d.Tom, d.Roy);
            s.Serve(Pick(Amt(d.Potato, 1)), out _);
            s.Serve(Pick(Amt(d.Potato, 1)), out var exact);
            Assert.AreEqual(JudgeGrade.Perfect, exact.Grade);

            s.Serve(Pick(Amt(d.Potato, 1)), out _);
            s.Serve(Pick(Amt(d.Potato, 2)), out var close); // 해시브라운: 감자는 들었지만 다른 요리
            Assert.AreEqual(JudgeGrade.Okay, close.Grade);
        }
    
        [Test]
        public void 완성도가_기록되고_평균이_나온다()
        {
            var s = NewSession(d.Tom, d.Magda);
            s.Serve(Pick(Amt(d.Potato, 1)), 100, out var first);
            s.Serve(Pick(Amt(d.Tomato, 1)), 70, out var second);

            Assert.AreEqual(100, first.Quality);
            Assert.AreEqual(70, second.Quality);
            Assert.AreEqual(85, s.GetSummary().AverageQuality);
        }

        [Test]
        public void 받은손님이_없으면_평균완성도는_마이너스1() =>
            Assert.AreEqual(-1, NewSession(d.Tom).GetSummary().AverageQuality);
    }
}
