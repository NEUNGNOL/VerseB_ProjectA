using System;
using System.Collections.Generic;
using ProjectA.Data.Save;
using UnityEngine;

namespace ProjectA.Farm
{
    public enum SeedUnlockType
    {
        [Tooltip("처음부터 살 수 있음")] None = 0,
        [Tooltip("플레이어 숙련도 레벨(player.masteryLevel)이 일정 이상")] MasteryLevel = 1,
    }

    /// <summary>
    /// 씨앗 해금 조건 (Master 데이터).
    /// 해금 여부는 저장 데이터에 따로 쓰지 않고, 플레이어 상태(레벨)로 그때그때 계산한다.
    /// 조건 종류가 늘어나면 SeedUnlockType에 값을 뒤에 추가한다 (기존 값 번호는 바꾸지 않는다).
    /// </summary>
    [Serializable]
    public struct SeedUnlockCondition
    {
        [Tooltip("해금 조건 종류")]
        public SeedUnlockType type;
        [Tooltip("MasteryLevel일 때 필요한 레벨")]
        [Min(1)] public int requiredLevel;

        public static SeedUnlockCondition Always => new SeedUnlockCondition { type = SeedUnlockType.None, requiredLevel = 1 };
        public static SeedUnlockCondition Level(int level) => new SeedUnlockCondition { type = SeedUnlockType.MasteryLevel, requiredLevel = level };

        public bool IsMet(SaveData data)
        {
            switch (type)
            {
                case SeedUnlockType.None: return true;
                case SeedUnlockType.MasteryLevel: return data != null && data.player.masteryLevel >= requiredLevel;
                default: return false; // 모르는 조건은 안전하게 잠금
            }
        }

        /// <summary>잠금 표시용 짧은 문구. 예: "Lv.3"</summary>
        public string ShortText(string levelFormat) =>
            type == SeedUnlockType.MasteryLevel ? string.Format(levelFormat, requiredLevel) : "";

        public void Validate(string who, List<string> errors)
        {
            if (!Enum.IsDefined(typeof(SeedUnlockType), type)) errors.Add($"{who}: 알 수 없는 해금 조건이에요. ({(int)type})");
            if (type == SeedUnlockType.MasteryLevel && requiredLevel < 1) errors.Add($"{who}: 해금 레벨은 1 이상이어야 해요.");
        }
    }
}
