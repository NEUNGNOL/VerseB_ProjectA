using System.Collections.Generic;
using Gacha.Core;
using NUnit.Framework;
using UnityEngine;

namespace ProjectA.Farm.Tests
{
    /// <summary>효율 문구 · 수확 경험치 · 펫 감정 판단 (농장 결정 사항 5-5).</summary>
    public class FarmHelpersTests
    {
        // ── 효율 문구 ──

        [TestCase(1800, 0.83f, "30분 → 25분 (17% 단축)")]
        [TestCase(1800, 1.2f, "30분 → 36분 (20% 증가)")]
        [TestCase(1800, 1f, "기본 재배 시간 (30분)")]
        [TestCase(1800, 0.996f, "기본 재배 시간 (30분)")]
        [TestCase(2700, 0.75f, "45분 → 34분 (25% 단축)")]
        [TestCase(4800, 0.5f, "1시간 20분 → 40분 (50% 단축)")]
        [TestCase(3600, 1f, "기본 재배 시간 (1시간)")]
        public void EfficiencyText_Describe(long baseSeconds, float multiplier, string expected)
        {
            Assert.AreEqual(expected, FarmEfficiencyText.Describe(baseSeconds, multiplier));
        }

        [Test]
        public void EfficiencyText_Breakdown_SkipsZero_AndMarksPenalty()
        {
            var parts = new List<KeyValuePair<string, int>>
            {
                new KeyValuePair<string, int>("특기 작물", 15),
                new KeyValuePair<string, int>("속성 일치", 10),
                new KeyValuePair<string, int>("좋아하는 일", 0),
                new KeyValuePair<string, int>("싫어하는 일", -20),
            };
            Assert.AreEqual("특기 작물 −15% · 속성 일치 −10% · 싫어하는 일 +20%", FarmEfficiencyText.Breakdown(parts));
            Assert.AreEqual("", FarmEfficiencyText.Breakdown(null));
        }

        [TestCase(30, "30초")]
        [TestCase(89, "1분")]
        [TestCase(90, "2분")]
        [TestCase(3570, "1시간")]
        [TestCase(5400, "1시간 30분")]
        public void EfficiencyText_Duration_RoundsToMinutes(long seconds, string expected)
        {
            Assert.AreEqual(expected, FarmEfficiencyText.Duration(seconds));
        }

        // ── 수확 경험치 ──

        [Test]
        public void HarvestExp_TenPerCrop_LikedPlus20_DislikedMinus20()
        {
            Assert.AreEqual(30, FarmHarvestExp.For(3, PetWork.CarrotFarming, PetWork.PotatoFarming, PetWork.Refilling, 1));
            Assert.AreEqual(36, FarmHarvestExp.For(3, PetWork.PotatoFarming, PetWork.PotatoFarming, PetWork.Refilling, 1));
            Assert.AreEqual(24, FarmHarvestExp.For(3, PetWork.MushroomFarming, PetWork.TomatoFarming, PetWork.MushroomFarming, 1));
        }

        [Test]
        public void HarvestExp_ZeroAtMaxLevel_OrNoHarvest()
        {
            Assert.AreEqual(0, FarmHarvestExp.For(3, PetWork.CarrotFarming, PetWork.None, PetWork.None, PetLevelTable.MaxLevel));
            Assert.AreEqual(0, FarmHarvestExp.For(0, PetWork.CarrotFarming, PetWork.None, PetWork.None, 1));
            Assert.AreEqual(10, FarmHarvestExp.For(1, PetWork.CarrotFarming, PetWork.None, PetWork.None, PetLevelTable.MaxLevel - 1));
        }

        [Test]
        public void HarvestExp_FromSeedAndPetInfo()
        {
            var seed = ScriptableObject.CreateInstance<SeedData>();
            seed.EditorSetFarmWork(PetWork.TomatoFarming);
            var data = ScriptableObject.CreateInstance<GachaPetData>();
            data.Setup("pet_fire", "화롱", PetGrade.Normal, new[] { PetElement.Fire }, new[] { PetWork.FireChiliFarming },
                PetWork.TomatoFarming, PetWork.MushroomFarming);
            var info = FarmPetInfo.Create("pet_fire", data, null);

            Assert.AreEqual(24, FarmHarvestExp.For(2, seed, info, 1));
            Assert.AreEqual(20, FarmHarvestExp.For(2, seed, null, 1));
            Assert.AreEqual("화롱 경험치 +24", FarmHarvestExp.PopupText("화롱", 24));
            Assert.AreEqual("", FarmHarvestExp.PopupText("화롱", 0));
        }

        // ── 감정·작업 판단 ──

        [Test]
        public void Mood_Growing_FollowsLikesAndDislikes()
        {
            var liked = FarmPetMood.Decide(FieldState.Growing, PetWork.TomatoFarming, PetWork.TomatoFarming, PetWork.MushroomFarming);
            var disliked = FarmPetMood.Decide(FieldState.Growing, PetWork.MushroomFarming, PetWork.TomatoFarming, PetWork.MushroomFarming);
            var normal = FarmPetMood.Decide(FieldState.Growing, PetWork.CarrotFarming, PetWork.TomatoFarming, PetWork.MushroomFarming);

            Assert.AreEqual(FarmPetFace.Happy, liked.Face);
            Assert.AreEqual(FarmPetFace.Sad, disliked.Face);
            Assert.AreEqual(FarmPetFace.Normal, normal.Face);
            Assert.AreEqual(FarmPetMotion.Working, liked.Motion);
            Assert.AreEqual(FarmPetMotion.Working, disliked.Motion);
            Assert.AreEqual(FarmPetMotion.Working, normal.Motion);
        }

        [TestCase(FieldState.Ready)]
        [TestCase(FieldState.Empty)]
        [TestCase(FieldState.Reserved)]
        public void Mood_NotGrowing_IsIdleNormal(FieldState state)
        {
            var m = FarmPetMood.Decide(state, PetWork.TomatoFarming, PetWork.TomatoFarming, PetWork.None);
            Assert.AreEqual(FarmPetFace.Normal, m.Face);
            Assert.AreEqual(FarmPetMotion.Idle, m.Motion);
        }

        [Test]
        public void Mood_CropWithoutWork_IsNormalEvenIfPetLikesNothing()
        {
            var m = FarmPetMood.Decide(FieldState.Growing, PetWork.None, PetWork.None, PetWork.None);
            Assert.AreEqual(FarmPetFace.Normal, m.Face);
        }

        // ── 감정 말풍선·동작 (밭 위 펫) ──

        [Test]
        public void MoodView_Placeholders_DrawnInCode()
        {
            Assert.IsNotNull(FarmPetMoodView.Placeholder(FarmPetFace.Happy));
            Assert.IsNotNull(FarmPetMoodView.Placeholder(FarmPetFace.Sad));
            Assert.IsNull(FarmPetMoodView.Placeholder(FarmPetFace.Normal));
        }

        [Test]
        public void MoodView_Init_WrapsVisual_AndShowsBubbleOnlyForHappyOrSad()
        {
            var root = new GameObject("Pet");
            try
            {
                var visualGo = new GameObject("Visual");
                visualGo.transform.SetParent(root.transform, false);
                var visual = visualGo.AddComponent<SpriteRenderer>();
                var mood = root.AddComponent<FarmPetMoodView>();
                mood.Init(visual);

                Assert.IsNotNull(mood.Body);
                Assert.AreSame(mood.Body, visual.transform.parent, "Visual을 Body로 감싸 그림 크기 맞춤과 동작이 겹치지 않게");
                Assert.AreSame(root.transform, mood.Body.parent);
                Assert.IsNotNull(mood.EmotionBubble);

                mood.Apply(new FarmPetMoodState(FarmPetFace.Happy, FarmPetMotion.Working));
                Assert.IsTrue(mood.EmotionBubble.gameObject.activeSelf);
                Assert.AreSame(FarmPetMoodView.Placeholder(FarmPetFace.Happy), mood.EmotionBubble.sprite);

                mood.Apply(new FarmPetMoodState(FarmPetFace.Normal, FarmPetMotion.Idle));
                Assert.IsFalse(mood.EmotionBubble.gameObject.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
