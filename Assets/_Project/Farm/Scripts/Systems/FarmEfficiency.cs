using System;
using System.Collections.Generic;
using Gacha.Core;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>재배 효율 결과 (재배를 시작할 때 계산해 밭 저장 데이터에 확정한다).</summary>
    public readonly struct FarmEfficiencyResult
    {
        public readonly float timeMultiplier;
        public readonly long baseSeconds;
        public readonly long durationSeconds;
        public readonly int yieldAmount;
        /// <summary>보정 내역 (이름, 줄어드는 %). 싫어함처럼 늘어나는 보정은 음수.</summary>
        public readonly List<KeyValuePair<string, int>> parts;

        public FarmEfficiencyResult(float timeMultiplier, long baseSeconds, long durationSeconds, int yieldAmount, List<KeyValuePair<string, int>> parts)
        {
            this.timeMultiplier = timeMultiplier; this.baseSeconds = baseSeconds; this.durationSeconds = durationSeconds;
            this.yieldAmount = yieldAmount; this.parts = parts;
        }

        /// <summary>보정 % 합계 (양수면 단축).</summary>
        public int TotalPercent { get { int s = 0; if (parts != null) foreach (var p in parts) s += p.Value; return s; } }
    }

    /// <summary>
    /// 재배 시간 계산 (노션 메인 시스템 5-5). 펫 정보는 가챠 펫 데이터(FarmPetInfo), 레벨은 세이브의 펫 레벨.
    /// - 특기 작물: 작물의 농사 일이 펫의 잘하는 일이면 15% + Lv10·20·30마다 5%p
    /// - 속성 일치: 10% / 좋아하는 일: 10% / 싫어하는 일: −20%
    /// - 배율 = clamp(1 − 합계 / 100, 0.5, 1.2). 수확량은 씨앗 그대로 (특기 작물 수확량 보너스 없음, 노션 3-3).
    /// </summary>
    public static class FarmEfficiency
    {
        public static FarmEfficiencyResult Compute(FarmBalance b, FarmPetInfo pet, int petLevel, SeedData seed)
        {
            b ??= new FarmBalance();
            var parts = new List<KeyValuePair<string, int>>();
            if (pet != null && seed != null)
            {
                var work = seed.FarmWork;
                if (work != PetWork.None && pet.IsGoodAt(work))
                    parts.Add(new KeyValuePair<string, int>("특기 작물", SpecialtyPercent(b, petLevel)));
                if (seed.CropElement != CropElement.None && pet.HasElement(seed.CropElement))
                    parts.Add(new KeyValuePair<string, int>("속성 일치", b.elementMatchPercent));
                if (work != PetWork.None && work == pet.Likes)
                    parts.Add(new KeyValuePair<string, int>("좋아하는 일", b.likedWorkPercent));
                else if (work != PetWork.None && work == pet.Dislikes)
                    parts.Add(new KeyValuePair<string, int>("싫어하는 일", -b.dislikedWorkPercent));
            }
            int total = 0;
            foreach (var p in parts) total += p.Value;
            float mult = Multiplier(b, total);
            long baseSeconds = (seed != null ? seed.GrowthMinutes : 1) * 60L;
            long duration = Math.Max(1L, (long)Math.Round(baseSeconds * (double)mult, MidpointRounding.AwayFromZero));
            int yield = seed != null ? seed.HarvestAmount : 1;
            return new FarmEfficiencyResult(mult, baseSeconds, duration, yield, parts);
        }

        /// <summary>특기 % = 기본 + 단계 × 레벨 구간 (Lv1~9: 15, Lv10~19: 20, Lv20~29: 25, Lv30: 30).</summary>
        public static int SpecialtyPercent(FarmBalance b, int petLevel)
        {
            b ??= new FarmBalance();
            return b.specialtyBasePercent + b.specialtyPercentPerTier * PetWorkProgress.Tier(petLevel);
        }

        /// <summary>보정 % 합계 → 배율 (최소·최대 제한).</summary>
        public static float Multiplier(FarmBalance b, int totalPercent)
        {
            b ??= new FarmBalance();
            float lo = Mathf.Min(b.minTimeMultiplier, b.maxTimeMultiplier);
            float hi = Mathf.Max(b.minTimeMultiplier, b.maxTimeMultiplier);
            return Mathf.Clamp(1f - totalPercent / 100f, lo, hi);
        }

        /// <summary>
        /// 밭에 저장된 배율. 예전 세이브(배율 칸 없음)는 저장된 시간 ÷ 기본 시간으로 구한다.
        /// </summary>
        public static float SavedMultiplier(FieldSave f, SeedData seed)
        {
            if (f == null) return 1f;
            if (f.timeMultiplier > 0f) return f.timeMultiplier;
            long baseSeconds = (seed != null ? seed.GrowthMinutes : 0) * 60L;
            return baseSeconds > 0 && f.durationSeconds > 0 ? f.durationSeconds / (float)baseSeconds : 1f;
        }
    }
}
