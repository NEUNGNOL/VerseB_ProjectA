using Farm.Data;
using Farm.Restaurant;
using NUnit.Framework;
using static Farm.Tests.TestFixtureData;

namespace Farm.Tests
{
    public class CookingJudgeTests
    {
        private TestFixtureData d;
        private RewardRules rules;

        [SetUp] public void SetUp() { d = new TestFixtureData(); rules = RewardRules.Default; }
        [TearDown] public void TearDown() => d.Dispose();

        private JudgeResult Judge(CustomerData c, params IngredientAmount[] picked)
        {
            var order = OrderGenerator.Create(c, null, d.Recipes);
            return CookingJudge.Judge(order, picked, d.Recipes, rules);
        }

        // --- 레시피 매칭 ---

        [Test] public void 감자1개는_감자구이() =>
            Assert.AreEqual(d.BakedPotato, CookingJudge.FindRecipe(Pick(Amt(d.Potato, 1)), d.Recipes));

        [Test] public void 감자2개는_해시브라운() =>
            Assert.AreEqual(d.HashBrown, CookingJudge.FindRecipe(Pick(Amt(d.Potato, 2)), d.Recipes));

        [Test] public void 감자1개씩_두번_담아도_해시브라운() =>
            Assert.AreEqual(d.HashBrown, CookingJudge.FindRecipe(Pick(Amt(d.Potato, 1), Amt(d.Potato, 1)), d.Recipes));

        [Test] public void 순서가_달라도_스튜() =>
            Assert.AreEqual(d.Stew, CookingJudge.FindRecipe(Pick(Amt(d.Tomato, 1), Amt(d.Potato, 1)), d.Recipes));

        [Test] public void 없는_조합은_null() =>
            Assert.IsNull(CookingJudge.FindRecipe(Pick(Amt(d.Potato, 3)), d.Recipes));

        // --- 판정 ---

        [Test] public void 톰_감자구이_완벽_팁포함()
        {
            var r = Judge(d.Tom, Amt(d.Potato, 1));
            Assert.AreEqual(JudgeGrade.Perfect, r.Grade);
            Assert.AreEqual(30, r.Price);
            Assert.AreEqual(6, r.Tip);
        }

        [Test] public void 톰_구운토마토_실패_소액()
        {
            var r = Judge(d.Tom, Amt(d.Tomato, 1));
            Assert.AreEqual(JudgeGrade.Fail, r.Grade);
            Assert.AreEqual(3, r.Total);
        }

        [Test] public void 마그다_토마토수프_완벽() =>
            Assert.AreEqual(JudgeGrade.Perfect, Judge(d.Magda, Amt(d.Tomato, 2)).Grade);

        [Test] public void 마그다_구운토마토_괜찮음_빨갛지만_따뜻하지않음()
        {
            var r = Judge(d.Magda, Amt(d.Tomato, 1));
            Assert.AreEqual(JudgeGrade.Okay, r.Grade);
            Assert.AreEqual(30, r.Total);
        }

        [Test] public void 마그다_감자구이_실패() =>
            Assert.AreEqual(JudgeGrade.Fail, Judge(d.Magda, Amt(d.Potato, 1)).Grade);

        [Test] public void 뭉치_토마토든_스튜는_싫어함_보상0()
        {
            var r = Judge(d.Mungchi, Amt(d.Potato, 1), Amt(d.Tomato, 1));
            Assert.AreEqual(JudgeGrade.Disliked, r.Grade);
            Assert.AreEqual(0, r.Total);
        }

        [Test] public void 뭉치_해시브라운_완벽() =>
            Assert.AreEqual(JudgeGrade.Perfect, Judge(d.Mungchi, Amt(d.Potato, 2)).Grade);

        [Test] public void 토토_감자단독요리는_싫어함() =>
            Assert.AreEqual(JudgeGrade.Disliked, Judge(d.Toto, Amt(d.Potato, 1)).Grade);

        [Test] public void 토토_토마토수프_완벽() =>
            Assert.AreEqual(JudgeGrade.Perfect, Judge(d.Toto, Amt(d.Tomato, 2)).Grade);

        [Test] public void 토토_구운토마토_괜찮음() =>
            Assert.AreEqual(JudgeGrade.Okay, Judge(d.Toto, Amt(d.Tomato, 1)).Grade);

        [Test] public void 레시피없는_조합은_실패_최소금액()
        {
            var r = Judge(d.Tom, Amt(d.Potato, 3));
            Assert.AreEqual(JudgeGrade.Fail, r.Grade);
            Assert.IsNull(r.Recipe);
            Assert.AreEqual(rules.failMinimum, r.Total);
        }
    }
}
