using System.Collections.Generic;
using ProjectA.Data.Master;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장에서 쓰는 펫 정보 (Master). 펫 종류 ID(Pet Id)로 저장 데이터의 PetState.petId와 연결된다.
    /// 팀 공용 PetData(M1)는 고치지 않고, 농장에 필요한 속성·종족·농사 기술도 등을 여기에 둔다.
    /// 지금 값은 임시 테스트 값이다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Farm/Farm Pet Profile", fileName = "farmpet_")]
    public class FarmPetProfile : ScriptableObject
    {
        [Tooltip("펫 종류 ID (PetState.petId와 같아야 함, 예: pet_mochi)")]
        [SerializeField] private string petId = "pet_mochi";
        [SerializeField] private string displayName = "모찌";
        [Tooltip("펫 속성 (작물 추천 속성과 비교)")]
        [SerializeField] private CropElement element = CropElement.Earth;
        [Tooltip("종족 (예: 슬라임)")]
        [SerializeField] private string species = "슬라임";
        [Header("사용 안 함 (가챠 펫 데이터의 등급·잘하는 일·좋아하는 일·싫어하는 일로 대체, 에셋 호환용으로만 남김)")]
        [SerializeField] private Rarity rarity = Rarity.Common;
        [Tooltip("사용 안 함 (재배 시간은 펫 레벨 기준, 노션 5-5)")]
        [Min(0)] [SerializeField] private int farmingSkill = 3;
        [Tooltip("사용 안 함 (특기 작물은 가챠 데이터의 잘하는 일 + 씨앗의 농사 일로 정함)")]
        [SerializeField] private List<string> specialtySeedIds = new List<string>();
        [Tooltip("사용 안 함 (가챠 데이터의 좋아하는 일)")]
        [SerializeField] private PetWorkType preferredWork = PetWorkType.Farming;
        [Tooltip("사용 안 함 (가챠 데이터의 싫어하는 일)")]
        [SerializeField] private PetWorkType dislikedWork = PetWorkType.Cooking;
        [Header("이미지 (비우면 회색 임시 이미지)")]
        [Tooltip("농장 위에 서 있는 모습 (Pivot 바닥 가운데)")]
        [SerializeField] private Sprite farmSprite;
        [Tooltip("펫 배치창 목록·상세 정보 이미지")]
        [SerializeField] private Sprite portrait;
        [Tooltip("공용 PetData (있으면 연결, 비워도 됨)")]
        [SerializeField] private PetData petData;

        public string PetId => petId;
        public string DisplayName => displayName;
        public CropElement Element => element;
        public string Species => species;
        public Rarity Rarity => rarity;
        public int FarmingSkill => farmingSkill;
        public IReadOnlyList<string> SpecialtySeedIds => specialtySeedIds;
        public PetWorkType PreferredWork => preferredWork;
        public PetWorkType DislikedWork => dislikedWork;
        public Sprite FarmSprite => farmSprite;
        public Sprite Portrait => portrait != null ? portrait : farmSprite;
        public PetData PetData => petData;

        public bool IsSpecialty(string seedId) => !string.IsNullOrEmpty(seedId) && specialtySeedIds.Contains(seedId);

#if UNITY_EDITOR
        public void EditorSetup(string id, string newName, CropElement newElement, string newSpecies, Rarity newRarity,
            int skill, List<string> specialty, PetWorkType preferred, PetWorkType disliked, Sprite sprite)
        {
            petId = id; displayName = newName; element = newElement; species = newSpecies; rarity = newRarity;
            farmingSkill = skill; specialtySeedIds = specialty; preferredWork = preferred; dislikedWork = disliked;
            farmSprite = sprite;
        }
#endif
    }
}
