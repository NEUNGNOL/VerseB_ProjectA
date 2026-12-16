using Gacha.Core;

namespace ProjectA.Farm
{
    /// <summary>밭 위 펫 표정.</summary>
    public enum FarmPetFace
    {
        Normal = 0,
        /// <summary>신남 (하트 말풍선)</summary>
        Happy = 1,
        /// <summary>시무룩 (먹구름 말풍선)</summary>
        Sad = 2,
    }

    /// <summary>밭 위 펫 동작.</summary>
    public enum FarmPetMotion
    {
        Idle = 0,
        Working = 1,
    }

    /// <summary>펫 표정 + 동작 한 묶음.</summary>
    public readonly struct FarmPetMoodState
    {
        public readonly FarmPetFace Face;
        public readonly FarmPetMotion Motion;

        public FarmPetMoodState(FarmPetFace face, FarmPetMotion motion)
        {
            Face = face;
            Motion = motion;
        }

        public override string ToString() => $"{Face}/{Motion}";
    }

    /// <summary>
    /// 밭 상태와 펫의 좋아하는 일·싫어하는 일로 표정과 동작을 정한다 (노션 메인 시스템 4-1, 5-5).
    /// - 재배 중: 작업 동작. 작물의 농사 일이 좋아하는 일이면 신남, 싫어하는 일이면 시무룩, 그 외 기본.
    ///   특기 작물이어도 좋아하는 일이 아니면 기본 표정.
    /// - 수확 완료·빈 밭·씨앗 예약: 대기 동작, 기본 표정.
    /// </summary>
    public static class FarmPetMood
    {
        public static FarmPetMoodState Decide(FieldState state, PetWork cropWork, PetWork likes, PetWork dislikes)
        {
            if (state != FieldState.Growing) return new FarmPetMoodState(FarmPetFace.Normal, FarmPetMotion.Idle);
            var face = FarmPetFace.Normal;
            if (cropWork != PetWork.None && cropWork == likes) face = FarmPetFace.Happy;
            else if (cropWork != PetWork.None && cropWork == dislikes) face = FarmPetFace.Sad;
            return new FarmPetMoodState(face, FarmPetMotion.Working);
        }

        /// <summary>씨앗·펫 정보로 판단. 펫 정보가 없으면 기본 표정.</summary>
        public static FarmPetMoodState Decide(FieldState state, SeedData seed, FarmPetInfo pet) =>
            Decide(state, seed != null ? seed.FarmWork : PetWork.None, pet?.Likes ?? PetWork.None, pet?.Dislikes ?? PetWork.None);
    }
}
