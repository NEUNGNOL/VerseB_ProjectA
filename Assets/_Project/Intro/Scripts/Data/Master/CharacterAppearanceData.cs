using UnityEngine;
using ProjectA.Data.Save;

namespace ProjectA.Data.Master
{
    /// <summary>성별별 주인공 이미지 세트. 그래픽 완성 시 Sprite만 교체한다.</summary>
    [CreateAssetMenu(menuName = "ProjectA/Content/Character Appearance", fileName = "CharacterAppearance")]
    public class CharacterAppearanceData : ScriptableObject
    {
        [Header("남자")]
        public Sprite malePortrait;
        public Sprite maleFullBody;
        public Sprite maleSelectCard;
        [Header("여자")]
        public Sprite femalePortrait;
        public Sprite femaleFullBody;
        public Sprite femaleSelectCard;

        public Sprite GetPortrait(Gender g) => g == Gender.Female ? femalePortrait : malePortrait;
        public Sprite GetFullBody(Gender g) => g == Gender.Female ? femaleFullBody : maleFullBody;
        public Sprite GetSelectCard(Gender g) => g == Gender.Female ? femaleSelectCard : maleSelectCard;
    }
}
