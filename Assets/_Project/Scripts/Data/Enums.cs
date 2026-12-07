using System;

namespace Farm.Data
{
    /// <summary>재료·펫 속성 (노션 2-1, 4-1)</summary>
    public enum Element
    {
        None,
        Fire,
        Water,
        Earth,
        Wind
    }

    /// <summary>손님 종족. 초반엔 인간과 펫만 등장 (노션 5장)</summary>
    public enum Species
    {
        Human,
        Pet
    }

    /// <summary>주문 유형 (노션 1-3)</summary>
    public enum OrderType
    {
        Ingredient, // 재료형: "토마토가 들어간 거였으면 좋겠어요"
        Picture,    // 그림형(펫): [감자 아이콘] + [태그]
        Feeling,    // 느낌형: "속이 뜨끈해지는 빨간 거…"
        Rumor,      // 소문형: 다른 손님이 먹어 본 요리
        Name        // 이름형: "해시브라운 주세요!"
    }

    /// <summary>요리 특징. 느낌형·그림형 주문의 판정 기준으로 쓴다.</summary>
    [Flags]
    public enum DishTag
    {
        None    = 0,
        Cooked  = 1 << 0, // 익힌 요리
        Warm    = 1 << 1, // 따뜻한 것
        Red     = 1 << 2, // 빨간 것
        Soup    = 1 << 3, // 수프·스튜류
        Grilled = 1 << 4  // 구이·굽기
    }
}
