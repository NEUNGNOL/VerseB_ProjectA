using System.Collections.Generic;
using Gacha.Core;
using NUnit.Framework;

namespace Gacha.Tests
{
    /// <summary>확률 계산: 등급 경계값, 등급 안 펫 선택, 큰 수 시뮬레이션, 데이터 검사.</summary>
    public class GachaDrawerTests
    {
        private GachaTestData data;

        [SetUp] public void SetUp() => data = new GachaTestData();
        [TearDown] public void TearDown() => data.Destroy();

        [TestCase(0, PetGrade.Normal)]
        [TestCase(7999, PetGrade.Normal)]
        [TestCase(8000, PetGrade.Rare)]
        [TestCase(9699, PetGrade.Rare)]
        [TestCase(9700, PetGrade.Mythic)]
        [TestCase(9999, PetGrade.Mythic)]
        public void 등급_경계값(int roll, PetGrade expected)
        {
            var drawer = new GachaDrawer(data.Database);
            Assert.AreEqual(expected, drawer.GradeForRoll(roll));
        }

        [Test]
        public void 등급을_먼저_정하고_그_등급_안에서_펫을_고른다()
        {
            var drawer = new GachaDrawer(data.Database);
            // 첫 번째 값 = 등급(희귀), 두 번째 값 = 희귀 목록의 3번째
            var pet = drawer.DrawOne(new FixedRandom(8500, 2));
            Assert.AreSame(data.Rares[2], pet);

            pet = drawer.DrawOne(new FixedRandom(9999, 4));
            Assert.AreSame(data.Mythics[4], pet);

            pet = drawer.DrawOne(new FixedRandom(0, 9));
            Assert.AreSame(data.Normals[9], pet);
        }

        [Test]
        public void 열번_뽑기는_난수를_20개_쓰고_10마리를_돌려준다()
        {
            var drawer = new GachaDrawer(data.Database);
            var values = new List<int>();
            for (int i = 0; i < 10; i++) { values.Add(9700); values.Add(i % 5); }
            var pets = drawer.Draw(10, new FixedRandom(values.ToArray()));
            Assert.AreEqual(10, pets.Count);
            foreach (var p in pets) Assert.AreEqual(PetGrade.Mythic, p.Grade);
        }

        [Test]
        public void 시뮬레이션_10만회_등급비율과_펫별_균등()
        {
            const int n = 100000;
            var drawer = new GachaDrawer(data.Database);
            var rng = new SystemRandomSource(12345);
            var grade = new Dictionary<PetGrade, int> { { PetGrade.Normal, 0 }, { PetGrade.Rare, 0 }, { PetGrade.Mythic, 0 } };
            var perPet = new Dictionary<string, int>();
            for (int i = 0; i < n; i++)
            {
                var p = drawer.DrawOne(rng);
                grade[p.Grade]++;
                perPet[p.Id] = perPet.TryGetValue(p.Id, out var c) ? c + 1 : 1;
            }

            // 등급 비율: 목표 ±0.5%p
            Assert.AreEqual(80.0, grade[PetGrade.Normal] * 100.0 / n, 0.5);
            Assert.AreEqual(17.0, grade[PetGrade.Rare] * 100.0 / n, 0.5);
            Assert.AreEqual(3.0, grade[PetGrade.Mythic] * 100.0 / n, 0.5);

            // 같은 등급 펫끼리는 비슷한 횟수 (기대값의 ±15%)
            AssertEven(data.Normals, perPet, n * 0.08);
            AssertEven(data.Rares, perPet, n * 0.017);
            AssertEven(data.Mythics, perPet, n * 0.006);
        }

        private static void AssertEven(List<GachaPetData> pets, Dictionary<string, int> counts, double expected)
        {
            foreach (var p in pets)
            {
                counts.TryGetValue(p.Id, out var c);
                Assert.AreEqual(expected, c, expected * 0.15, $"{p.Id}: {c}회 (기대 {expected:0})");
            }
        }

        [Test]
        public void 확률_합이_10000이_아니면_데이터_오류()
        {
            var bad = new GachaTestData(normalRate: 8000, rareRate: 1700, mythicRate: 200);
            try
            {
                Assert.IsNotNull(new GachaDrawer(bad.Database).DataError);
            }
            finally { bad.Destroy(); }
        }

        [Test]
        public void 확률이_있는_등급에_펫이_없으면_데이터_오류()
        {
            var bad = new GachaTestData(mythicCount: 0);
            try
            {
                Assert.IsNotNull(new GachaDrawer(bad.Database).DataError);
            }
            finally { bad.Destroy(); }
        }

        [Test]
        public void 기본_데이터는_오류가_없다()
        {
            Assert.IsNull(new GachaDrawer(data.Database).DataError);
        }
    }
}
