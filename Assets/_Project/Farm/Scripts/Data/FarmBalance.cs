using System;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 재배 시간 수치 (FarmDatabase에서 수정, 노션 메인 시스템 5-5).
    /// 배율 = clamp(1 − (특기 + 속성 + 좋아함 − 싫어함) / 100, 최소, 최대). 퍼센트를 모두 더한 뒤 한 번에 적용한다.
    /// 특기 = 기본 + 단계 × (펫 레벨 ÷ 10). 밭에는 속성이 없다.
    /// </summary>
    [Serializable]
    public class FarmBalance
    {
        [Tooltip("특기 작물(펫의 잘하는 일)일 때 줄어드는 기본 % (Lv1~9)")]
        [Range(0, 100)] public int specialtyBasePercent = 15;
        [Tooltip("Lv10·20·30마다 특기에 더해지는 %")]
        [Range(0, 50)] public int specialtyPercentPerTier = 5;
        [Tooltip("펫 속성 = 작물 속성일 때 줄어드는 % (복합 속성은 하나만 맞아도 한 번)")]
        [Range(0, 100)] public int elementMatchPercent = 10;
        [Tooltip("작물의 농사 일이 펫의 좋아하는 일일 때 줄어드는 %")]
        [Range(0, 100)] public int likedWorkPercent = 10;
        [Tooltip("작물의 농사 일이 펫의 싫어하는 일일 때 늘어나는 %")]
        [Range(0, 100)] public int dislikedWorkPercent = 20;
        [Tooltip("배율 최소값 (0.5 = 기본 시간의 절반보다 빨라지지 않음)")]
        [Range(0.05f, 1f)] public float minTimeMultiplier = 0.5f;
        [Tooltip("배율 최대값 (1.2 = 기본 시간의 1.2배보다 느려지지 않음)")]
        [Range(1f, 3f)] public float maxTimeMultiplier = 1.2f;
    }
}
