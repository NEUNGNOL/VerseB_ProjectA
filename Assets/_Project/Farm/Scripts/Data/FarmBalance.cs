using System;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 재배 효율 수치 (FarmDatabase에서 수정). 모두 임시 테스트 값이다.
    /// 작물의 추천 속성과 펫 속성을 비교하고, 펫의 농사 기술도·특기 작물·작업 선호를 반영한다. 밭에는 속성이 없다.
    /// </summary>
    [Serializable]
    public class FarmBalance
    {
        [Tooltip("펫 속성 = 작물 속성일 때 성장 시간 배율 (0.8 = 20% 빨라짐)")]
        [Range(0.1f, 2f)] public float elementMatchTimeMultiplier = 0.8f;
        [Tooltip("농사 기술도 1당 성장 시간 감소 비율 (0.02 = 2%)")]
        [Range(0f, 0.1f)] public float timeReductionPerSkill = 0.02f;
        [Tooltip("특기 작물일 때 추가 수확량")]
        [Min(0)] public int specialtyBonusYield = 1;
        [Tooltip("농사를 싫어하는 펫의 성장 시간 배율")]
        [Range(0.5f, 3f)] public float dislikedWorkTimeMultiplier = 1.2f;
        [Tooltip("농사를 좋아하는 펫의 성장 시간 배율")]
        [Range(0.1f, 2f)] public float preferredWorkTimeMultiplier = 0.9f;
        [Tooltip("성장 시간은 기본 시간의 이 비율 밑으로 줄지 않는다")]
        [Range(0.05f, 1f)] public float minTimeRatio = 0.3f;
    }
}
