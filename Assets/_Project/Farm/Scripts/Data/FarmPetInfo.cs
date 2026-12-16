using System.Collections.Generic;
using Gacha.Core;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 화면·계산이 보는 펫 정보 (읽기 전용 묶음).
    /// - 이름·등급·속성·잘하는 일·좋아하는 일·싫어하는 일·대표 그림은 가챠 펫 데이터(GachaPetData, 펫 관리와 같은 기준)에서 읽는다.
    /// - 농장 프로필(FarmPetProfile)은 가챠 데이터가 없는 펫의 보조 정보(이름·그림)와 종족에만 쓴다.
    /// - 가챠 데이터에 없는 펫(예전 테스트 펫)은 농장 프로필 값으로 만든다.
    /// </summary>
    public sealed class FarmPetInfo
    {
        private static readonly IReadOnlyList<PetElement> NoElements = new PetElement[0];
        private static readonly IReadOnlyList<PetWork> NoWorks = new PetWork[0];

        public string PetId { get; private set; }
        public string DisplayName { get; private set; }
        public PetGrade Grade { get; private set; }
        /// <summary>속성 1~2개 (빛 포함).</summary>
        public IReadOnlyList<PetElement> Elements { get; private set; } = NoElements;
        /// <summary>잘하는 일 (특기). 농사 일이면 그 작물이 특기 작물.</summary>
        public IReadOnlyList<PetWork> GoodAt { get; private set; } = NoWorks;
        public PetWork Likes { get; private set; }
        public PetWork Dislikes { get; private set; }
        /// <summary>목록·상세 그림 (가챠 대표 그림 우선).</summary>
        public Sprite Portrait { get; private set; }
        /// <summary>밭 위에 서 있는 그림 (가챠 대표 그림 우선, 없으면 농장 프로필 밭 그림, 그다음 초상화).</summary>
        public Sprite FarmSprite { get; private set; }
        public GachaPetData GachaData { get; private set; }
        public FarmPetProfile Profile { get; private set; }

        /// <summary>첫 번째 속성. 없으면 None.</summary>
        public PetElement MainElement => Elements.Count > 0 ? Elements[0] : PetElement.None;

        /// <summary>작물 속성과 맞는 속성이 하나라도 있는지 (복합 속성은 하나만 맞아도 됨).</summary>
        public bool HasElement(CropElement element)
        {
            if (element == CropElement.None) return false;
            foreach (var e in Elements) if (ToCropElement(e) == element) return true;
            return false;
        }

        public bool HasElement(PetElement element)
        {
            foreach (var e in Elements) if (e == element) return true;
            return false;
        }

        public bool IsGoodAt(PetWork work) => work != PetWork.None && Contains(GoodAt, work);

        /// <summary>
        /// 가챠 데이터와 농장 프로필로 만든다. 둘 다 없으면 null.
        /// </summary>
        public static FarmPetInfo Create(string petId, GachaPetData data, FarmPetProfile profile)
        {
            if (data == null && profile == null) return null;
            var info = new FarmPetInfo { PetId = petId, GachaData = data, Profile = profile };
            if (data != null)
            {
                info.DisplayName = string.IsNullOrEmpty(data.DisplayName) ? petId : data.DisplayName;
                info.Grade = data.Grade;
                info.Elements = data.Elements ?? NoElements;
                info.GoodAt = data.GoodAt ?? NoWorks;
                info.Likes = data.Likes;
                info.Dislikes = data.Dislikes;
                info.Portrait = data.Icon != null ? data.Icon : profile != null ? profile.Portrait : null;
            }
            else
            {
                info.DisplayName = string.IsNullOrEmpty(profile.DisplayName) ? petId : profile.DisplayName;
                info.Grade = PetGrade.Normal;
                info.Elements = profile.Element == CropElement.None ? NoElements : new[] { ToPetElement(profile.Element) };
                info.Portrait = profile.Portrait;
            }
            // 밭 위 그림: 가챠 대표 그림 → 농장 프로필 밭 그림(임시 그림) → 초상화 순.
            // 밭 전용 그림이 따로 나오면 그때 순서를 다시 정한다.
            if (data != null && data.Icon != null) info.FarmSprite = data.Icon;
            else if (profile != null && profile.FarmSprite != null) info.FarmSprite = profile.FarmSprite;
            else info.FarmSprite = info.Portrait;
            return info;
        }

        /// <summary>가챠 속성 → 작물 속성. 번호가 같다 (불1 물2 대지3 바람4). 빛은 작물 속성에 없어 None.</summary>
        public static CropElement ToCropElement(PetElement e) =>
            e >= PetElement.Fire && e <= PetElement.Wind ? (CropElement)(int)e : CropElement.None;

        public static PetElement ToPetElement(CropElement e) =>
            e >= CropElement.Fire && e <= CropElement.Wind ? (PetElement)(int)e : PetElement.None;

        private static bool Contains(IReadOnlyList<PetWork> list, PetWork w)
        {
            foreach (var x in list) if (x == w) return true;
            return false;
        }
    }
}
