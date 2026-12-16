using System.Collections.Generic;
using Gacha.Core;
using ProjectA.Data.Master;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 씨앗 한 종류의 Master 데이터 (기획자가 Inspector에서 수정하는 고정 데이터).
    /// - 고유 ID / 이름 / 설명은 팀 공통 베이스(MasterDataEntry)를 그대로 쓴다.
    /// - 플레이어가 가진 개수는 Save 데이터(inventory.items)에 이 ID로만 저장된다.
    ///   그래서 이름·표시 순서·가격을 바꿔도 기존 저장 데이터는 그대로 이어진다.
    /// - 지금 수치는 M3 테스트용 임시 값이다. 최종 기획 값이 아니다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Farm/Seed", fileName = "seed_")]
    public class SeedData : MasterDataEntry
    {
        [Header("상점")]
        [Tooltip("1개 구매 가격 (골드). 0 이상")]
        [Min(0)] [SerializeField] private int price = 10;
        [Tooltip("한 번에 살 수 있는 최대 개수")]
        [Min(1)] [SerializeField] private int maxPerPurchase = 99;
        [Tooltip("끄면 상점 목록에서 숨긴다. 이미 산 씨앗과 재배 데이터는 지워지지 않는다. (데이터 삭제 대신 이걸 쓰세요)")]
        [SerializeField] private bool isVisible = true;
        [Tooltip("상점 표시 순서. 작은 숫자가 앞 (같으면 SeedDatabase 목록 순서)")]
        [SerializeField] private int displayOrder;
        [Tooltip("해금 조건. 조건을 못 채우면 상점에서 잠금으로 표시되고 살 수 없다")]
        [SerializeField] private SeedUnlockCondition unlockCondition = SeedUnlockCondition.Always;

        [Header("재배")]
        [Tooltip("심고 나서 수확까지 걸리는 시간 (분). 1 이상")]
        [Min(1)] [SerializeField] private int growthMinutes = 30;
        [Tooltip("수확하면 얻는 작물 ID. 예: ing_tomato (재료 Master 데이터의 ID)")]
        [SerializeField] private string cropId;
        [Tooltip("한 번 수확할 때 얻는 작물 개수. 1 이상")]
        [Min(1)] [SerializeField] private int harvestAmount = 1;
        [Tooltip("작물 속성. 씨앗 창고 카드에 속성 아이콘으로 표시 (펫 궁합 계산은 추후)")]
        [SerializeField] private CropElement cropElement = CropElement.None;
        [Tooltip("이 작물을 키우는 펫 일 (예: 감자 농사). 펫의 잘하는 일·좋아하는 일·싫어하는 일과 비교한다. 기획서 8종이 아니면 None")]
        [SerializeField] private PetWork farmWork = PetWork.None;

        [Header("이미지 (비워 두면 회색 임시 이미지가 표시됨)")]
        [Tooltip("상점 카드·구매 팝업·씨앗 창고에 쓰는 씨앗 아이콘")]
        [SerializeField] private Sprite icon;
        [Tooltip("수확한 작물 이미지 (농장 연동용)")]
        [SerializeField] private Sprite cropIcon;
        [Tooltip("성장 단계별 이미지. 0번 = 막 심은 상태 → 마지막 = 수확 가능 (농장 연동용)")]
        [SerializeField] private List<Sprite> growthStageSprites = new List<Sprite>();

        public int Price => price;
        public int MaxPerPurchase => maxPerPurchase;
        public bool IsVisible => isVisible;
        public int DisplayOrder => displayOrder;
        public SeedUnlockCondition UnlockCondition => unlockCondition;
        public int GrowthMinutes => growthMinutes;
        public string CropId => cropId;
        public int HarvestAmount => harvestAmount;
        public CropElement CropElement => cropElement;
        public PetWork FarmWork => farmWork;
        public Sprite Icon => icon;
        public Sprite CropIcon => cropIcon;
        public IReadOnlyList<Sprite> GrowthStageSprites => growthStageSprites;

        /// <summary>데이터 문제를 찾아 errors에 더한다 (SeedDatabase 검사에서 호출).</summary>
        public void Validate(List<string> errors)
        {
            string who = string.IsNullOrEmpty(Id) ? name : Id;
            if (string.IsNullOrWhiteSpace(Id)) errors.Add($"{name}: 고유 ID가 비어 있어요.");
            if (string.IsNullOrWhiteSpace(DisplayName)) errors.Add($"{who}: 씨앗 이름이 비어 있어요.");
            if (price < 0) errors.Add($"{who}: 가격은 0 이상이어야 해요. (지금 {price})");
            if (maxPerPurchase < 1) errors.Add($"{who}: 한 번에 살 수 있는 개수는 1 이상이어야 해요.");
            if (growthMinutes < 1) errors.Add($"{who}: 성장 시간은 1분 이상이어야 해요. (지금 {growthMinutes})");
            if (harvestAmount < 1) errors.Add($"{who}: 수확량은 1 이상이어야 해요. (지금 {harvestAmount})");
            if (string.IsNullOrWhiteSpace(cropId)) errors.Add($"{who}: 작물 ID(Crop ID)가 비어 있어요.");
            unlockCondition.Validate(who, errors);
        }

#if UNITY_EDITOR
        /// <summary>에디터 도구·테스트에서 임시 데이터를 채울 때만 사용한다.</summary>
        public void EditorSetup(string newCropId, int newPrice, int newGrowthMinutes, int newHarvestAmount,
            int newDisplayOrder, SeedUnlockCondition newUnlock, bool visible = true, int newMaxPerPurchase = 99)
        {
            cropId = newCropId;
            price = newPrice;
            growthMinutes = newGrowthMinutes;
            harvestAmount = newHarvestAmount;
            displayOrder = newDisplayOrder;
            unlockCondition = newUnlock;
            isVisible = visible;
            maxPerPurchase = newMaxPerPurchase;
        }

        /// <summary>에디터 도구·테스트에서 임시 속성을 넣을 때만 사용한다.</summary>
        public void EditorSetElement(CropElement element) => cropElement = element;

        /// <summary>에디터 도구·테스트에서 작물 일을 넣을 때만 사용한다.</summary>
        public void EditorSetFarmWork(PetWork work) => farmWork = work;
#endif
    }
}
