using System.Collections.Generic;
using ProjectA.Data.Master;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>재배 효율 결과 (재배를 시작할 때 계산해 밭 저장 데이터에 확정한다).</summary>
    public readonly struct FarmEfficiencyResult
    {
        public readonly float timeMultiplier;
        public readonly long durationSeconds;
        public readonly int yieldAmount;
        public readonly List<string> notes;
        public FarmEfficiencyResult(float timeMultiplier, long durationSeconds, int yieldAmount, List<string> notes)
        {
            this.timeMultiplier = timeMultiplier; this.durationSeconds = durationSeconds;
            this.yieldAmount = yieldAmount; this.notes = notes;
        }
    }

    /// <summary>
    /// 재배 효율 계산: 작물 추천 속성 ↔ 펫 속성, 농사 기술도, 특기 작물, 작업 선호. 밭에는 속성이 없다.
    /// </summary>
    public static class FarmEfficiency
    {
        public static FarmEfficiencyResult Compute(FarmBalance b, FarmPetProfile pet, SeedData seed)
        {
            b ??= new FarmBalance();
            var notes = new List<string>();
            float mult = 1f;
            int yield = seed != null ? seed.HarvestAmount : 1;
            if (pet != null && seed != null)
            {
                if (seed.CropElement != CropElement.None && pet.Element == seed.CropElement)
                {
                    mult *= b.elementMatchTimeMultiplier;
                    notes.Add("속성 일치");
                }
                if (pet.FarmingSkill > 0)
                {
                    mult *= Mathf.Max(0f, 1f - pet.FarmingSkill * b.timeReductionPerSkill);
                    notes.Add($"농사 기술도 {pet.FarmingSkill}");
                }
                if (pet.PreferredWork == PetWorkType.Farming) { mult *= b.preferredWorkTimeMultiplier; notes.Add("농사를 좋아함"); }
                if (pet.DislikedWork == PetWorkType.Farming) { mult *= b.dislikedWorkTimeMultiplier; notes.Add("농사를 싫어함"); }
                if (pet.IsSpecialty(seed.Id)) { yield += b.specialtyBonusYield; notes.Add("특기 작물"); }
            }
            mult = Mathf.Max(b.minTimeRatio, mult);
            long baseSeconds = (seed != null ? seed.GrowthMinutes : 1) * 60L;
            long duration = System.Math.Max(1L, (long)Mathf.Round(baseSeconds * mult));
            return new FarmEfficiencyResult(mult, duration, yield, notes);
        }
    }
}
