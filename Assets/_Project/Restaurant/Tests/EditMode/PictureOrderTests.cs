using Farm.Data;
using Farm.Restaurant;
using NUnit.Framework;
using UnityEngine;
using static Farm.Tests.TestFixtureData;

namespace Farm.Tests
{
    /// <summary>그림형 "[재료] + [♥]" 주문: 그 재료만 들어간 요리를 원한다.</summary>
    public class PictureOrderTests
    {
        private TestFixtureData d;
        private CustomerData pet; // 감자 + ♥, 싫어하는 것 없음

        [SetUp]
        public void SetUp()
        {
            d = new TestFixtureData();
            pet = ScriptableObject.CreateInstance<CustomerData>();
            pet.EditorSetup("pochi", "포치", Species.Pet, OrderType.Picture, d.Potato, DishTag.None, "",
                new[] { d.Potato }, null, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(pet);
            d.Dispose();
        }

        private JudgeGrade Grade(CustomerData c, params IngredientAmount[] picked)
        {
            var order = OrderGenerator.Create(c, null, d.Recipes);
            return CookingJudge.Judge(order, picked, d.Recipes, RewardRules.Default).Grade;
        }

        [Test] public void 감자만_든_감자구이는_완벽() => Assert.AreEqual(JudgeGrade.Perfect, Grade(pet, Amt(d.Potato, 1)));

        [Test] public void 감자만_든_해시브라운도_완벽() => Assert.AreEqual(JudgeGrade.Perfect, Grade(pet, Amt(d.Potato, 2)));

        [Test] public void 감자와_토마토_스튜는_괜찮음() =>
            Assert.AreEqual(JudgeGrade.Okay, Grade(pet, Amt(d.Potato, 1), Amt(d.Tomato, 1)));

        [Test] public void 감자없는_토마토수프는_실패() => Assert.AreEqual(JudgeGrade.Fail, Grade(pet, Amt(d.Tomato, 2)));

        [Test] public void 뭉치는_토마토를_싫어해서_스튜는_싫어함() =>
            Assert.AreEqual(JudgeGrade.Disliked, Grade(d.Mungchi, Amt(d.Potato, 1), Amt(d.Tomato, 1)));

        [Test] public void 특징그림이_붙은_주문은_기존규칙_토토_구운토마토_괜찮음() =>
            Assert.AreEqual(JudgeGrade.Okay, Grade(d.Toto, Amt(d.Tomato, 1)));

        [Test]
        public void 감자구이_완벽이면_요리값과_팁()
        {
            var order = OrderGenerator.Create(pet, null, d.Recipes);
            var r = CookingJudge.Judge(order, Pick(Amt(d.Potato, 1)), d.Recipes, RewardRules.Default);
            Assert.AreEqual(30, r.Price);
            Assert.AreEqual(6, r.Tip);
        }
    }
}
