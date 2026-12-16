using System;
using System.Collections.Generic;
using System.Linq;
using Gacha.Core;
using ProjectA.Data.Master;
using ProjectA.Data.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 펫 배치창.
    /// - 왼쪽: 보유 펫 카드 격자 (페이지 단위, 속성·등급 필터, 배치 가능만 보기)
    /// - 오른쪽: 선택한 펫 상세 (속성·등급·레벨·경험치, 잘하는 일·특기 작물·좋아하는 일·싫어하는 일, 현재 배치 정보) + 배치할 밭 선택 / 배치 해제
    /// 펫 정보는 펫 관리와 같은 가챠 펫 데이터(FarmPetInfo)를 읽는다.
    /// - 펫 관리 버튼은 창 틀 바깥 왼쪽 아래.
    /// '배치할 밭 선택'을 누르면 창을 닫고 농장에서 밭을 고르는 배치 모드가 된다.
    /// </summary>
    public class PetPlacementPanel : MonoBehaviour
    {
        [Header("보유 펫 카드")]
        [Tooltip("카드가 놓이는 부모 (GridLayoutGroup)")]
        [SerializeField] private Transform listContent;
        [SerializeField] private PetSlotItem slotPrefab;
        [Tooltip("한 페이지에 보이는 카드 수 (남는 칸은 빈 칸 이미지)")]
        [Min(1)] [SerializeField] private int slotsPerPage = 15;
        [SerializeField] private Button prevListPageButton;
        [SerializeField] private Button nextListPageButton;
        [SerializeField] private TMP_Text listPageText;
        [SerializeField] private TMP_Text emptyText;
        [SerializeField] private TMP_Text capacityText;
        [Header("필터")]
        [SerializeField] private TMP_Dropdown elementFilter;
        [SerializeField] private TMP_Dropdown rarityFilter;
        [SerializeField] private Toggle placeableOnlyToggle;
        [SerializeField] private string allElementsLabel = "전체 속성";
        [SerializeField] private string allRaritiesLabel = "전체 등급";

        [Header("상세 정보")]
        [SerializeField] private GameObject detailGroup;
        [SerializeField] private Image detailPortrait;
        [SerializeField] private Image detailElementIcon;
        [SerializeField] private TMP_Text detailName;
        [SerializeField] private Image[] detailStars;
        [SerializeField] private Image statusTag;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Color placeableColor = new Color(0.42f, 0.66f, 0.33f);
        [SerializeField] private Color notPlaceableColor = new Color(0.62f, 0.45f, 0.38f);
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text expText;
        [SerializeField] private Image expFill;
        [SerializeField] private TMP_Text elementValue;
        [Tooltip("종족 (농장 프로필에 있을 때만, 없으면 -)")]
        [SerializeField] private TMP_Text speciesValue;
        [Tooltip("등급 (노멀·희귀·신화)")]
        [SerializeField] private TMP_Text rarityValue;
        [Tooltip("잘하는 일 (예: 조리, 토마토 농사)")]
        [SerializeField] private TMP_Text skillValue;
        [SerializeField] private TMP_Text specialtyValue;
        [SerializeField] private TMP_Text preferredValue;
        [SerializeField] private TMP_Text dislikedValue;
        [SerializeField] private TMP_Text placeValue;
        [SerializeField] private TMP_Text pageValue;
        [SerializeField] private TMP_Text fieldValue;
        [SerializeField] private Button placeButton;
        [SerializeField] private Button removeButton;
        [SerializeField] private TMP_Text placeLabel;
        [SerializeField] private string placeText = "배치할 밭 선택";
        [SerializeField] private string moveText = "다른 밭으로 이동";

        [Header("기타")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Button petManagementButton;
        [SerializeField] private ElementIconSet elementNames;
        [SerializeField] private Sprite fallbackPortrait;

        private static readonly PetElement[] FilterElements = { PetElement.Fire, PetElement.Water, PetElement.Earth, PetElement.Wind, PetElement.Light };
        private static readonly PetGrade[] FilterGrades = { PetGrade.Normal, PetGrade.Rare, PetGrade.Mythic };

        private readonly List<PetSlotItem> slots = new List<PetSlotItem>();
        private List<PetState> filtered = new List<PetState>();
        private FarmContext ctx;
        private int listPage;

        public bool IsOpen => gameObject.activeSelf;
        public string SelectedPetId { get; private set; }
        public IReadOnlyList<PetSlotItem> Slots => slots;
        /// <summary>지금 페이지에 보이는 펫 카드 (빈 칸 제외)</summary>
        public IEnumerable<PetSlotItem> PetSlots => slots.Where(s => s.gameObject.activeSelf && !s.IsEmpty);
        public int ListPage => listPage;
        public int ListPageCount => Mathf.Max(1, Mathf.CeilToInt(filtered.Count / (float)slotsPerPage));
        public int FilteredCount => filtered.Count;
        public string DetailText => string.Join("\n", new[] { detailName, elementValue, speciesValue, rarityValue, skillValue, specialtyValue, placeValue, pageValue, fieldValue }
            .Where(t => t != null).Select(t => t.text));
        public Button PetManagementButton => petManagementButton;
        public Button PlaceButton => placeButton;
        public Button RemoveButton => removeButton;
        public TMP_Dropdown ElementFilter => elementFilter;
        public TMP_Dropdown RarityFilter => rarityFilter;
        public Toggle PlaceableOnlyToggle => placeableOnlyToggle;

        public event Action<string> PlaceRequested;
        public event Action<string> RemoveRequested;
        public event Action<string> PetManagementRequested;
        public event Action Closed;

        private void Awake()
        {
            placeButton.onClick.AddListener(() => { if (SelectedPetId != null) PlaceRequested?.Invoke(SelectedPetId); });
            removeButton.onClick.AddListener(() => { if (SelectedPetId != null) RemoveRequested?.Invoke(SelectedPetId); });
            closeButton.onClick.AddListener(Close);
            if (petManagementButton != null) petManagementButton.onClick.AddListener(() => PetManagementRequested?.Invoke(SelectedPetId));
            if (prevListPageButton != null) prevListPageButton.onClick.AddListener(() => SetListPage(listPage - 1));
            if (nextListPageButton != null) nextListPageButton.onClick.AddListener(() => SetListPage(listPage + 1));
            if (elementFilter != null)
            {
                elementFilter.ClearOptions();
                elementFilter.AddOptions(new List<string> { allElementsLabel }.Concat(FilterElements.Select(ElementName)).ToList());
                elementFilter.onValueChanged.AddListener(_ => { listPage = 0; Refresh(SelectedPetId); });
            }
            if (rarityFilter != null)
            {
                rarityFilter.ClearOptions();
                rarityFilter.AddOptions(new List<string> { allRaritiesLabel }.Concat(FilterGrades.Select(PetText.Grade)).ToList());
                rarityFilter.onValueChanged.AddListener(_ => { listPage = 0; Refresh(SelectedPetId); });
            }
            if (placeableOnlyToggle != null) placeableOnlyToggle.onValueChanged.AddListener(_ => { listPage = 0; Refresh(SelectedPetId); });
        }

        public void Open(FarmContext context, string selectPetId = null)
        {
            ctx = context;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Refresh(selectPetId ?? SelectedPetId);
        }

        public void Close()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        public void Refresh(string selectPetId = null)
        {
            if (ctx == null) return;
            filtered = ctx.OwnedPets.Where(Passes).ToList();
            // 고른 펫이 다른 페이지에 있으면 그 페이지로
            int idx = selectPetId == null ? -1 : filtered.FindIndex(p => p.instanceId == selectPetId);
            if (idx >= 0) listPage = idx / slotsPerPage;
            listPage = Mathf.Clamp(listPage, 0, ListPageCount - 1);

            while (slots.Count < slotsPerPage)
            {
                var s = Instantiate(slotPrefab, listContent);
                s.Clicked += item => Select(item.PetInstanceId);
                slots.Add(s);
            }
            int start = listPage * slotsPerPage;
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].gameObject.SetActive(i < slotsPerPage);
                int n = start + i;
                if (n < filtered.Count) slots[i].Setup(ctx, filtered[n], elementNames);
                else slots[i].SetEmpty();
            }
            if (listPageText != null) listPageText.text = $"{listPage + 1} / {ListPageCount}";
            if (prevListPageButton != null) prevListPageButton.interactable = listPage > 0;
            if (nextListPageButton != null) nextListPageButton.interactable = listPage < ListPageCount - 1;
            if (emptyText != null) emptyText.gameObject.SetActive(filtered.Count == 0);
            if (capacityText != null) capacityText.text = $"농장 배치 {ctx.PlacedPetCount} / {ctx.UnlockedFieldCount}";

            string sel = idx >= 0 ? selectPetId : filtered.Skip(start).FirstOrDefault()?.instanceId;
            Select(sel);
        }

        private void SetListPage(int page)
        {
            listPage = Mathf.Clamp(page, 0, ListPageCount - 1);
            Refresh(null);
        }

        private bool Passes(PetState pet)
        {
            var p = ctx.PetInfo(pet);
            if (elementFilter != null && elementFilter.value > 0 && (p == null || !p.HasElement(FilterElements[elementFilter.value - 1]))) return false;
            if (rarityFilter != null && rarityFilter.value > 0 && (p == null || p.Grade != FilterGrades[rarityFilter.value - 1])) return false;
            if (placeableOnlyToggle != null && placeableOnlyToggle.isOn && FarmContext.IsAssignedElsewhere(pet)) return false;
            return true;
        }

        public void Select(string petInstanceId)
        {
            SelectedPetId = petInstanceId;
            foreach (var s in slots) s.SetSelected(s.gameObject.activeSelf && !s.IsEmpty && s.PetInstanceId == petInstanceId);
            var pet = ctx?.GetPet(petInstanceId);
            if (detailGroup != null) detailGroup.SetActive(pet != null);
            if (pet == null) return;
            var p = ctx.PetInfo(pet);
            if (detailPortrait != null) detailPortrait.sprite = p != null && p.Portrait != null ? p.Portrait : fallbackPortrait;
            if (detailName != null) detailName.text = p != null ? p.DisplayName : pet.petId;
            var el = elementNames != null && p != null ? elementNames.Get(FarmPetInfo.ToCropElement(p.MainElement)) : null;
            if (detailElementIcon != null)
            {
                detailElementIcon.gameObject.SetActive(el != null && el.icon != null);
                if (el != null) { detailElementIcon.sprite = el.icon; detailElementIcon.color = el.tint; }
            }
            PetSlotItem.SetStars(detailStars, p != null ? PetSlotItem.GradeStars(p.Grade) : 0);

            bool elsewhere = FarmContext.IsAssignedElsewhere(pet);
            bool onFarm = ctx.Farm.FindByPet(pet.instanceId) != null;
            if (statusTag != null) statusTag.color = elsewhere ? notPlaceableColor : placeableColor;
            if (statusText != null) statusText.text = elsewhere ? "농장 배치 불가" : "농장 배치 가능";

            // 펫 레벨표 (노션 메인 시스템 3-5, 펫 관리와 같음). 최대 레벨이면 MAX.
            int need = PetLevelTable.ExpToNext(pet.level);
            if (levelText != null) levelText.text = $"Lv.{pet.level}";
            if (expText != null) expText.text = need > 0 ? $"{pet.exp} / {need}" : "MAX";
            if (expFill != null) expFill.fillAmount = need > 0 ? Mathf.Clamp01(pet.exp / (float)need) : 1f;

            SetText(elementValue, p == null || p.Elements.Count == 0 ? "-" : string.Join(" · ", p.Elements.Select(ElementName)) + " 속성");
            SetText(speciesValue, p != null && p.Profile != null && !string.IsNullOrEmpty(p.Profile.Species) ? p.Profile.Species : "-");
            SetText(rarityValue, p != null ? PetText.Grade(p.Grade) : "-");
            SetText(skillValue, p == null || p.GoodAt.Count == 0 ? "없음" : string.Join(", ", p.GoodAt.Select(PetText.Work)));
            SetText(specialtyValue, SpecialtyText(ctx, p));
            SetText(preferredValue, p != null ? WorkText(p.Likes) : "-");
            SetText(dislikedValue, p != null ? WorkText(p.Dislikes) : "-");

            Location(ctx, pet, out string place, out string page, out string fieldName);
            SetText(placeValue, place);
            SetText(pageValue, page);
            SetText(fieldValue, fieldName);

            placeButton.interactable = !elsewhere && ctx.UnlockedFieldCount > 0;
            if (placeLabel != null) placeLabel.text = onFarm ? moveText : placeText;
            removeButton.interactable = onFarm;
        }

        private static void SetText(TMP_Text t, string s) { if (t != null) t.text = s; }

        private string ElementName(CropElement e)
        {
            var entry = elementNames != null ? elementNames.Get(e) : null;
            if (entry != null && !string.IsNullOrEmpty(entry.displayName)) return entry.displayName;
            return e switch { CropElement.Fire => "불", CropElement.Water => "물", CropElement.Earth => "흙", CropElement.Wind => "바람", _ => "없음" };
        }

        private string ElementName(PetElement e) =>
            e == PetElement.Light ? PetText.Element(e) : ElementName(FarmPetInfo.ToCropElement(e));

        private static string WorkText(PetWork w) => w == PetWork.None ? "없음" : PetText.Work(w);

        /// <summary>잘하는 일 중 농사 일의 작물 이름 (예: "토마토"). 없으면 "없음".</summary>
        public static string SpecialtyText(FarmContext ctx, FarmPetInfo p)
        {
            if (p == null) return "-";
            var names = new List<string>();
            foreach (var w in p.GoodAt)
            {
                var seed = ctx?.Seeds?.FindByWork(w);
                if (seed != null) names.Add(PetText.Work(w).Replace(" 농사", ""));
            }
            return names.Count == 0 ? "없음" : string.Join(", ", names);
        }

        public static string RarityName(Rarity r) => r switch
        {
            Rarity.Common => "일반", Rarity.Uncommon => "고급", Rarity.Rare => "희귀", Rarity.Epic => "영웅", Rarity.Legendary => "전설", _ => r.ToString(),
        };

        public static string WorkName(PetWorkType w) => w switch
        {
            PetWorkType.Farming => "농사", PetWorkType.Cooking => "요리", PetWorkType.Serving => "서빙", PetWorkType.Gathering => "채집", _ => "없음",
        };

        /// <summary>현재 배치 정보: 장소 (농장/식당/대기 중), 농장 페이지, 밭.</summary>
        public static void Location(FarmContext ctx, PetState pet, out string place, out string page, out string fieldName)
        {
            page = "-"; fieldName = "-";
            if (FarmContext.IsAssignedElsewhere(pet)) { place = pet.assignment == "kitchen" ? "식당" : pet.assignment; return; }
            var f = ctx.Farm.FindByPet(pet.instanceId);
            if (f == null || !ctx.Db.TryGetField(f.fieldId, out var pg, out var def)) { place = "대기 중"; return; }
            place = "농장";
            page = $"{ctx.Db.GetPageIndex(pg.PageId) + 1}페이지 ({pg.DisplayName})";
            fieldName = def.displayName;
        }

        /// <summary>짧은 배치 표시 (예: "1P 밭 3", "식당", "")</summary>
        public static string LocationShort(FarmContext ctx, PetState pet)
        {
            if (FarmContext.IsAssignedElsewhere(pet)) return pet.assignment == "kitchen" ? "식당" : pet.assignment;
            var f = ctx.Farm.FindByPet(pet.instanceId);
            if (f == null || !ctx.Db.TryGetField(f.fieldId, out var page, out var def)) return "";
            return $"{ctx.Db.GetPageIndex(page.PageId) + 1}P {def.displayName}";
        }

        /// <summary>한 줄 배치 장소 (예: "농장 · 기본 농장(1페이지) · 밭 3")</summary>
        public static string LocationLong(FarmContext ctx, PetState pet)
        {
            Location(ctx, pet, out string place, out string page, out string fieldName);
            return page == "-" ? place : $"{place} · {page} · {fieldName}";
        }
    }
}
