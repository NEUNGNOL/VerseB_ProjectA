using System;
using System.Collections.Generic;
using Farm.Data;
using Farm.Restaurant;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>주방 펫 칸 (노션 1-6): 재료 트레이, 조리 도구(프라이팬).</summary>
    public enum KitchenSlotKind
    {
        Tray, // 재료 트레이: 펫이 있으면 비었을 때 창고에서 자동 보충
        Pan   // 프라이팬: 펫이 있으면 굽기·볶기 가속
    }

    /// <summary>
    /// 0. 영업 준비 · 주방 펫 배치 (디자인 목업 v1.1: art/prep-ui.md).
    /// 왼쪽 '주방 펫' 카드 4×2에서 펫을 고르고 → 오른쪽 '주방 배치'의 줄(조리 도구 1칸 · 재료 트레이 1칸)을 탭하면 배치.
    /// 배치된 줄을 펫 선택 없이 탭하면 해제. 아래 '창고 재고' 칩으로 오늘 재료 수량을 보여준다.
    ///
    /// 기획 확정(2026-12-15): 재료 트레이는 파트 전체에 펫 1마리. 트레이 칸 수(trayCount)는 그대로 여러 개이고,
    /// PetAt(Tray, i)는 어느 칸이든 같은 트레이 펫을 돌려준다 (그 펫이 모든 트레이를 채운다).
    /// 궁합(문서 4-1): 불 = 프라이팬 좋아함 / 물 = 재료 트레이 좋아함·프라이팬 싫어함 / 대지 = 프라이팬 싫어함 / 바람 = 재료 트레이 좋아함.
    /// 펫 목록: 게임 세이브가 있으면 실행 중에 SetPets로 보유 펫(가챠 펫)을 넣는다. 없으면 씬에 저장된 임시 목록.
    /// 화면 그림은 씬에서 연결한다. 씬 빌더로 다시 만들면 그림 연결이 빠진다.
    /// </summary>
    public class PrepScreenView : MonoBehaviour
    {
        [Serializable]
        public class PetInfo
        {
            public string instanceId; // 게임 세이브 펫 고유 번호 (임시 목록은 비어 있음)
            public string displayName;
            public Element element;
            public int affinityLevel;
            public int cookingAccuracy;      // 조리 보정(%): 아쉬운 완성도를 한 단계 올려 줄 확률
            public int refillAccuracy = 100; // 자동 보충 정확도(%)
            public int cookingSpeedPercent;  // 조리 속도 +%

            public string Preview()
            {
                string fire = element == Element.Fire ? " · 불 가속" : "";
                string speed = cookingSpeedPercent > 0 ? $" · 속도 +{cookingSpeedPercent}%" : "";
                return $"자동 보충 {refillAccuracy}% · 조리 보정 {cookingAccuracy}%{fire}{speed}";
            }
            public int level;         // 펫 레벨 (0이면 교감 레벨을 보여 준다)
            public Sprite icon;       // 펫 그림 (없으면 속성 그림)
            public bool atFarm; // 농장 배치 중 = 흐리게, 선택 불가
            public bool locked; // 아직 없는 펫 = 잠김
        }

        [Serializable]
        private class PetCard
        {
            public Button button;
            public Image frame;
            public Image art;
            public Image element;
            public TMP_Text nameText;
            public GameObject tag;
            public TMP_Text tagText;
            public GameObject lockIcon;
        }

        [Serializable]
        private class SlotRow
        {
            public KitchenSlotKind kind;
            public Button button;
            public Image disc;
            public Image art;
            public Image element;
            public TMP_Text nameText;
            public TMP_Text descText;
            public Image affinityTag;
            public TMP_Text affinityText;
        }

        [Serializable]
        private class StockChip
        {
            public GameObject root;
            public Image background;
            public Image icon;
            public TMP_Text countText;
            public Image tag;
            public TMP_Text tagText;
        }

        private enum Affinity { Normal, Like, Dislike }

        [SerializeField] private List<PetInfo> pets = new List<PetInfo>();
        [Tooltip("재료 트레이 칸 수 (노션 1-7: 2~3). 펫은 트레이 파트 전체에 1마리")]
        [SerializeField, Range(1, 3)] private int trayCount = 2;

        [Header("화면")]
        [SerializeField] private List<PetCard> cards = new List<PetCard>();
        [SerializeField] private List<SlotRow> rows = new List<SlotRow>(); // 0 = 조리 도구, 1 = 재료 트레이
        [SerializeField] private Image[] trayIcons = new Image[3];
        [SerializeField] private List<StockChip> stockChips = new List<StockChip>();
        [SerializeField] private TMP_Text stockTitle;
        [SerializeField] private TMP_Text stockNote;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button autoButton;
        [SerializeField] private Button petManageButton;
        [SerializeField] private Button prevPageButton;
        [SerializeField] private Button nextPageButton;
        [SerializeField] private TMP_Text pageText;

        [Header("그림")]
        [SerializeField] private Sprite cardNormal;
        [SerializeField] private Sprite cardSelected;
        [SerializeField] private Sprite cardPlaced;
        [SerializeField] private Sprite cardLocked;
        [Tooltip("불 · 물 · 대지 · 바람 · 빛 순서")]
        [SerializeField] private Sprite[] elementBadges = new Sprite[5];
        [SerializeField] private Sprite discFilled;
        [SerializeField] private Sprite discEmpty;
        [SerializeField] private Sprite tagLike;
        [SerializeField] private Sprite tagDislike;
        [SerializeField] private Sprite chipNormal;
        [SerializeField] private Sprite chipOut;
        [SerializeField] private Sprite tagLow;
        [SerializeField] private Sprite tagNone;

        public event Action StartPressed;
        /// <summary>펫을 칸에 넣거나 뺄 때 (주방 배치 저장용).</summary>
        public event Action PlacementChanged;

        private const string DefaultHint = "좋아하는 자리에 두면 신나서 일을 더 잘해요 ♥";
        private const int PanSaveIndex = 3; // 예전 저장 호환: 칸 번호 0~2 = 트레이, 3 = 프라이팬
        private static readonly Color Dark = new Color32(0x37, 0x46, 0x58, 255);
        private static readonly Color Muted = new Color32(0x6E, 0x64, 0x5A, 255);
        private static readonly Color Faint = new Color32(0xA5, 0x9C, 0x92, 255);

        private int selectedPet = -1;
        private readonly int[] rowPet = { -1, -1 };
        private int page;
        private KitchenSlotKind? sortKind; // null = 기본 순. 펫 없이 자리를 누르면 그 자리 기준 궁합 좋은 순
        private readonly List<int> viewOrder = new List<int>(); // 화면 순서 → pets 인덱스 (배치·선택은 pets 인덱스 그대로)

        private int PageSize => Mathf.Max(1, cards.Count);
        private int PageCount => Mathf.Max(1, (pets.Count + PageSize - 1) / PageSize);

        // ---------- 에디터 빌드 (씬 빌더용 뼈대. 그림은 씬에서 연결) ----------

        public void Build(List<PetInfo> petList)
        {
            pets = new List<PetInfo>(petList);
            var bg = gameObject.AddComponent<Image>();
            bg.color = Color.clear;

            // 왼쪽: 주방 펫
            Panel("PetPanel", new Vector2(-550, 55), new Vector2(815, 815));
            UiFactory.Label(transform, "PetTitle", "주방 펫", 33, new Vector2(-550, 377.5f), new Vector2(400, 46), Dark);
            UiFactory.Label(transform, "PetDesc", "펫을 골라 오른쪽 자리에 놓아요", 20, new Vector2(-550, 305), new Vector2(600, 30), Muted);
            for (int i = 0; i < 8; i++)
            {
                cards.Add(BuildCard(i, new Vector2(-808.75f + 172.5f * (i % 4), 162.5f - 235f * (i / 4))));
            }
            prevPageButton = UiFactory.CreateButton(transform, "PrevPage", "‹", new Vector2(-330, 377.5f), new Vector2(44, 44), UiTheme.Panel, Dark, 28, true);
            pageText = UiFactory.Label(transform, "PageText", "1 / 1", 19, new Vector2(-275, 377.5f), new Vector2(70, 30), Muted);
            nextPageButton = UiFactory.CreateButton(transform, "NextPage", "›", new Vector2(-220, 377.5f), new Vector2(44, 44), UiTheme.Panel, Dark, 28, true);
            petManageButton = UiFactory.CreateButton(transform, "PetManageButton", "펫 관리에서 레벨·능력 보기 ›",
                new Vector2(-550, -237.5f), new Vector2(675, 70), UiTheme.Panel, Dark, 22);
            var hint = UiFactory.Box(transform, "Hint", new Vector2(-550, -395), new Vector2(750, 80), UiTheme.Panel);
            hint.raycastTarget = false;
            hintText = UiFactory.Label(hint.transform, "Text", DefaultHint, 21, new Vector2(10, 0), new Vector2(690, 60), Dark,
                TextAlignmentOptions.Left);

            // 오른쪽: 주방 배치
            Panel("KitchenPanel", new Vector2(390, 150), new Vector2(1135, 625));
            UiFactory.Label(transform, "KitchenTitle", "주방 배치", 33, new Vector2(390, 377.5f), new Vector2(400, 46), Dark);
            UiFactory.Label(transform, "KitchenDesc", "펫이 있으면 자동, 없으면 내가 직접 해요", 20, new Vector2(390, 305), new Vector2(700, 30), Muted);
            rows.Add(BuildRow(KitchenSlotKind.Pan, "조리 도구", 180, 275, "굽기·볶기를 자동으로 해요"));
            rows.Add(BuildRow(KitchenSlotKind.Tray, "재료 트레이", -25, 82.5f, "트레이가 비면 창고에서 자동으로 채워요"));
            var pan = UiFactory.Rect(rows[0].button.transform, "ToolIcon", new Vector2(132.5f - 390, 0), new Vector2(100, 100)).gameObject.AddComponent<Image>();
            pan.preserveAspect = true;
            pan.raycastTarget = false;
            Vector2[] trayPos = { new Vector2(-290, -17.5f), new Vector2(-250, 15), new Vector2(-222.5f, -25) };
            for (int i = 0; i < 3; i++)
            {
                trayIcons[i] = UiFactory.Rect(rows[1].button.transform, $"TrayIcon{i + 1}", trayPos[i], new Vector2(57.5f, 57.5f)).gameObject.AddComponent<Image>();
                trayIcons[i].preserveAspect = true;
                trayIcons[i].raycastTarget = false;
                trayIcons[i].gameObject.SetActive(false);
            }

            // 창고 재고
            Panel("StockPanel", new Vector2(390, -235), new Vector2(1135, 235));
            stockTitle = UiFactory.Label(transform, "StockTitle", "창고 재고", 24, new Vector2(-10, -187.5f), new Vector2(200, 32), Dark, TextAlignmentOptions.Left);
            stockNote = UiFactory.Label(transform, "StockNote", "부족한 재료는 씨앗 상점에서", 17, new Vector2(680, -187.5f), new Vector2(400, 28), Muted, TextAlignmentOptions.Right);
            for (int i = 0; i < 10; i++) stockChips.Add(BuildChip(i));

            // 버튼
            autoButton = UiFactory.CreateButton(transform, "AutoButton", "자동 배치", new Vector2(373.75f, -397.5f), new Vector2(242.5f, 90), UiTheme.Panel, Dark, 24);
            startButton = UiFactory.CreateButton(transform, "StartButton", "영업 시작 ›", new Vector2(720, -396), new Vector2(410, 107.5f), UiTheme.Orange, Color.white, 36);
        }

        private Image Panel(string name, Vector2 pos, Vector2 size)
        {
            var img = UiFactory.Box(transform, name, pos, size, UiTheme.Panel, false);
            img.raycastTarget = false;
            return img;
        }

        private PetCard BuildCard(int index, Vector2 pos)
        {
            var frame = UiFactory.Box(transform, $"PetCard{index + 1}", pos, new Vector2(222.5f, 285), UiTheme.Panel, false);
            var card = new PetCard { frame = frame, button = frame.gameObject.AddComponent<Button>() };
            card.button.targetGraphic = frame;
            card.art = UiFactory.Rect(frame.transform, "Art", new Vector2(0, 27.5f), new Vector2(130, 130)).gameObject.AddComponent<Image>();
            card.art.preserveAspect = true;
            card.art.raycastTarget = false;
            card.element = UiFactory.Box(frame.transform, "Element", new Vector2(-52.5f, 83.75f), new Vector2(97.5f, 97.5f), Color.white, false);
            card.element.raycastTarget = false;
            card.nameText = UiFactory.Label(frame.transform, "Name", "", 19, new Vector2(0, -60), new Vector2(150, 28), Dark);
            var tag = UiFactory.Box(frame.transform, "Tag", new Vector2(0, -96.25f), new Vector2(125, 52.5f), UiTheme.Green, false);
            tag.raycastTarget = false;
            card.tag = tag.gameObject;
            card.tagText = UiFactory.Label(tag.transform, "Text", "배치됨", 16, Vector2.zero, new Vector2(110, 30), Color.white);
            card.lockIcon = UiFactory.Label(frame.transform, "Lock", "", 20, new Vector2(0, 20), new Vector2(60, 60), Faint).gameObject;
            return card;
        }

        private SlotRow BuildRow(KitchenSlotKind kind, string label, float y, float labelY, string desc)
        {
            UiFactory.Label(transform, $"{kind}Label", $"{label}  <size=70%><color=#A59C92>1칸</color></size>", 24,
                new Vector2(5, labelY), new Vector2(200, 34), Dark, TextAlignmentOptions.Left).richText = true;
            var plate = UiFactory.Box(transform, $"{kind}Row", new Vector2(390, y), new Vector2(1045, 215), UiTheme.Panel, false);
            var row = new SlotRow { kind = kind, button = plate.gameObject.AddComponent<Button>() };
            row.button.targetGraphic = plate;
            row.disc = UiFactory.Box(plate.transform, "Disc", new Vector2(-407.5f, 0), new Vector2(195, 195), Color.white, false);
            row.disc.raycastTarget = false;
            var mask = UiFactory.Box(plate.transform, "ArtMask", new Vector2(-407.5f, 0), new Vector2(120, 120), Color.white, false);
            mask.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            row.art = UiFactory.Rect(mask.transform, "Art", new Vector2(0, -6), new Vector2(136, 136)).gameObject.AddComponent<Image>();
            row.art.preserveAspect = true;
            row.art.raycastTarget = false;
            row.element = UiFactory.Box(plate.transform, "Element", new Vector2(-358.75f, 51.25f), new Vector2(97.5f, 97.5f), Color.white, false);
            row.element.raycastTarget = false;
            float textX = kind == KitchenSlotKind.Pan ? -185 : -170;
            row.nameText = UiFactory.Label(plate.transform, "Name", "", 24, new Vector2(textX + 160, 22.5f), new Vector2(320, 34), Dark, TextAlignmentOptions.Left);
            row.descText = UiFactory.Label(plate.transform, "Desc", desc, 20, new Vector2(textX + 210, -20), new Vector2(420, 30), Muted, TextAlignmentOptions.Left);
            row.affinityTag = UiFactory.Box(plate.transform, "Affinity", new Vector2(372.5f, 0), new Vector2(185, 60), UiTheme.Pink, false);
            row.affinityTag.raycastTarget = false;
            row.affinityText = UiFactory.Label(row.affinityTag.transform, "Text", "♥ 잘 맞아요", 19, Vector2.zero, new Vector2(170, 34), Color.white);
            return row;
        }

        private StockChip BuildChip(int i)
        {
            var bg = UiFactory.Box(transform, $"StockChip{i + 1}", new Vector2(-53.75f + 98.75f * i, -260), new Vector2(157.5f, 170), UiTheme.Panel, false);
            bg.raycastTarget = false;
            var chip = new StockChip { root = bg.gameObject, background = bg };
            chip.icon = UiFactory.Rect(bg.transform, "Icon", new Vector2(0, 10), new Vector2(55, 55)).gameObject.AddComponent<Image>();
            chip.icon.preserveAspect = true;
            chip.icon.raycastTarget = false;
            chip.countText = UiFactory.Label(bg.transform, "Count", "×0", 19, new Vector2(0, -35), new Vector2(80, 28), Dark);
            chip.tag = UiFactory.Box(bg.transform, "Tag", new Vector2(33.75f, 48.75f), new Vector2(80, 47.5f), UiTheme.Orange, false);
            chip.tag.raycastTarget = false;
            chip.tagText = UiFactory.Label(chip.tag.transform, "Text", "부족", 13, Vector2.zero, new Vector2(60, 24), Color.white);
            return chip;
        }

        // ---------- 런타임 ----------

        private void Awake()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                int captured = i;
                cards[i].button.onClick.AddListener(() => SelectPet(PetIndexAt(page * PageSize + captured)));
            }
            for (int i = 0; i < rows.Count; i++)
            {
                int captured = i;
                rows[i].button.onClick.AddListener(() => TapRow(captured));
            }
            startButton.onClick.AddListener(() => StartPressed?.Invoke());
            if (autoButton != null) autoButton.onClick.AddListener(AutoPlace);
            if (petManageButton != null) petManageButton.onClick.AddListener(() => hintText.text = "펫 관리 화면은 준비 중이에요");
            if (prevPageButton != null) prevPageButton.onClick.AddListener(() => { page--; Refresh(); });
            if (nextPageButton != null) nextPageButton.onClick.AddListener(() => { page++; Refresh(); });
            var tool = rows.Count > 0 ? rows[0].button.transform.Find("ToolIcon") : null;
            if (tool != null && tool.GetComponent<Image>().sprite == null) tool.GetComponent<Image>().sprite = KitchenArt.FryingPan;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            selectedPet = -1;
            hintText.text = DefaultHint;
            Refresh();
        }

        /// <summary>해당 종류의 index번째 칸에 있는 펫 이름. 없으면 null. 트레이는 모든 칸이 같은 펫.</summary>
        public string PetAt(KitchenSlotKind kind, int index = 0) => PetInfoAt(kind, index)?.displayName;

        /// <summary>해당 종류의 index번째 칸에 있는 펫. 없으면 null. 트레이는 칸 수 안이면 모두 같은 트레이 펫.</summary>
        public PetInfo PetInfoAt(KitchenSlotKind kind, int index = 0)
        {
            if (kind == KitchenSlotKind.Tray && (index < 0 || index >= trayCount)) return null;
            if (kind == KitchenSlotKind.Pan && index != 0) return null;
            int r = RowOf(kind);
            return r >= 0 && rowPet[r] >= 0 ? pets[rowPet[r]] : null;
        }

        /// <summary>주방에 배치된 펫의 고유 번호 (게임 세이브 펫만).</summary>
        public List<string> PlacedInstanceIds()
        {
            var list = new List<string>();
            foreach (var p in rowPet)
            {
                if (p >= 0 && !string.IsNullOrEmpty(pets[p].instanceId)) list.Add(pets[p].instanceId);
            }
            return list;
        }

        /// <summary>실행 중에 펫 목록을 바꾼다 (게임 세이브의 보유 펫). 배치는 비운다.</summary>
        public void SetPets(List<PetInfo> petList)
        {
            pets = new List<PetInfo>(petList ?? new List<PetInfo>());
            rowPet[0] = rowPet[1] = -1;
            selectedPet = -1;
            sortKind = null;
            page = 0;
            Refresh();
        }

        /// <summary>저장용: 지금 배치 (칸 번호 + 펫 이름). 칸 번호 0 = 재료 트레이, 3 = 프라이팬 (예전 저장과 같은 번호).</summary>
        public List<Farm.Save.PetPlacement> GetPlacements()
        {
            var list = new List<Farm.Save.PetPlacement>();
            for (int r = 0; r < rows.Count; r++)
            {
                if (rowPet[r] < 0) continue;
                int saveIndex = rows[r].kind == KitchenSlotKind.Pan ? PanSaveIndex : 0;
                list.Add(new Farm.Save.PetPlacement(saveIndex, pets[rowPet[r]].displayName) { petInstanceId = pets[rowPet[r]].instanceId ?? "" });
            }
            return list;
        }

        /// <summary>불러오기용: 저장된 배치를 적용한다. 예전 저장의 트레이 칸(0~2)은 첫 펫만 트레이 펫으로 쓴다.</summary>
        public void ApplyPlacements(IEnumerable<Farm.Save.PetPlacement> placements)
        {
            rowPet[0] = rowPet[1] = -1;
            if (placements != null)
            {
                foreach (var p in placements)
                {
                    if (p == null || p.slotIndex < 0) continue;
                    int r = RowOf(p.slotIndex == PanSaveIndex ? KitchenSlotKind.Pan : KitchenSlotKind.Tray);
                    if (r < 0 || rowPet[r] >= 0) continue;
                    int pet = !string.IsNullOrEmpty(p.petInstanceId)
                        ? pets.FindIndex(x => x.instanceId == p.petInstanceId)
                        : pets.FindIndex(x => x.displayName == p.petName);
                    if (pet < 0 || pets[pet].locked || pets[pet].atFarm || RowOfPet(pet) >= 0) continue;
                    rowPet[r] = pet;
                }
            }
            Refresh();
        }

        /// <summary>해당 종류의 칸 수. 트레이는 재료 트레이 칸 수(펫은 1마리), 프라이팬은 1.</summary>
        public int OpenSlotCount(KitchenSlotKind kind) => kind == KitchenSlotKind.Tray ? trayCount : 1;

        /// <summary>창고 재고 칩 (WarehouseStockPanel이 부른다). 앞에서 trayCount개 재료가 오늘 트레이에 오른다.</summary>
        public void ShowStock(IReadOnlyList<IngredientData> ingredients, IIngredientStock warehouse, int trays, int capacity, bool isGameWarehouse)
        {
            stockTitle.text = isGameWarehouse ? "창고 재고" : "창고 재고 <size=70%><color=#A59C92>(테스트 재고)</color></size>";
            stockTitle.richText = true;
            bool anyEmpty = false;
            for (int i = 0; i < stockChips.Count; i++)
            {
                var chip = stockChips[i];
                var ing = ingredients != null && i < ingredients.Count ? ingredients[i] : null;
                chip.root.SetActive(ing != null);
                if (ing == null) continue;
                int n = warehouse != null ? warehouse.GetCount(ing) : 0;
                if (n <= 0) anyEmpty = true;
                chip.icon.sprite = ing.Icon;
                chip.icon.color = n > 0 ? Color.white : new Color(1f, 1f, 1f, 0.4f);
                chip.background.sprite = n > 0 ? chipNormal : chipOut;
                chip.countText.text = $"×{n}";
                chip.countText.color = n <= 0 ? Faint : n < capacity ? new Color32(0xC8, 0x82, 0x28, 255) : Dark;
                bool low = n > 0 && n < capacity;
                chip.tag.gameObject.SetActive(n <= 0 || low);
                chip.tag.sprite = n <= 0 ? tagNone : tagLow;
                chip.tagText.text = n <= 0 ? "없음" : "부족";
            }
            stockNote.text = anyEmpty ? "없는 재료는 농장에서 수확해 와요" : "부족한 재료는 씨앗 상점에서";

            // 재료 트레이 줄: 오늘 트레이에 오를 재료 그림
            for (int i = 0; i < trayIcons.Length; i++)
            {
                var ing = ingredients != null && i < trays && i < ingredients.Count ? ingredients[i] : null;
                trayIcons[i].sprite = ing != null ? ing.Icon : null;
                trayIcons[i].gameObject.SetActive(ing != null && ing.Icon != null);
            }
        }

        private int RowOf(KitchenSlotKind kind)
        {
            for (int i = 0; i < rows.Count; i++) if (rows[i].kind == kind) return i;
            return -1;
        }

        private int RowOfPet(int pet)
        {
            for (int i = 0; i < rowPet.Length; i++) if (rowPet[i] == pet) return i;
            return -1;
        }

        private void SelectPet(int index)
        {
            if (index < 0 || index >= pets.Count) return;
            var pet = pets[index];
            if (pet.locked || pet.atFarm)
            {
                hintText.text = pet.locked ? "아직 만나지 못한 펫이에요" : "농장에 배치된 펫이에요";
                return;
            }
            selectedPet = selectedPet == index ? -1 : index;
            hintText.text = selectedPet >= 0 ? $"{pet.displayName}을(를) 놓을 자리를 탭하세요" : DefaultHint;
            Refresh();
        }

        private void TapRow(int row)
        {
            if (selectedPet < 0)
            {
                // 펫을 고르지 않고 자리를 탭 = 배치 해제 + 그 자리 기준 궁합 좋은 순으로 목록 정렬 (노션 4-1)
                bool had = rowPet[row] >= 0;
                rowPet[row] = -1;
                if (sortKind != rows[row].kind) page = 0;
                sortKind = rows[row].kind;
                hintText.text = $"{KindName(rows[row].kind)}에 궁합 좋은 펫부터 보여 줘요";
                Refresh();
                if (had) PlacementChanged?.Invoke();
                return;
            }
            int other = RowOfPet(selectedPet);
            if (other >= 0) rowPet[other] = -1; // 펫은 한 자리에만
            rowPet[row] = selectedPet;
            selectedPet = -1;
            hintText.text = DefaultHint;
            Refresh();
            PlacementChanged?.Invoke();
        }

        /// <summary>자동 배치: 자리마다 궁합이 가장 좋은 펫(좋아함 → 보통, 같으면 레벨 높은 순)을 고른다.</summary>
        private void AutoPlace()
        {
            rowPet[0] = rowPet[1] = -1;
            for (int r = 0; r < rows.Count; r++)
            {
                int best = -1, bestScore = int.MinValue;
                for (int i = 0; i < pets.Count; i++)
                {
                    var p = pets[i];
                    if (p.locked || p.atFarm || RowOfPet(i) >= 0) continue;
                    var a = AffinityOf(p.element, rows[r].kind);
                    if (a == Affinity.Dislike) continue;
                    int score = (a == Affinity.Like ? 1000 : 0) + Mathf.Max(p.level, p.affinityLevel);
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                rowPet[r] = best;
            }
            selectedPet = -1;
            hintText.text = rowPet[0] >= 0 || rowPet[1] >= 0 ? "궁합이 좋은 펫으로 배치했어요" : "배치할 수 있는 펫이 없어요";
            Refresh();
            PlacementChanged?.Invoke();
        }

        private static Affinity AffinityOf(Element element, KitchenSlotKind kind)
        {
            switch (element)
            {
                case Element.Fire: return kind == KitchenSlotKind.Pan ? Affinity.Like : Affinity.Normal;
                case Element.Water: return kind == KitchenSlotKind.Tray ? Affinity.Like : Affinity.Dislike;
                case Element.Earth: return kind == KitchenSlotKind.Pan ? Affinity.Dislike : Affinity.Normal;
                case Element.Wind: return kind == KitchenSlotKind.Tray ? Affinity.Like : Affinity.Normal;
                default: return Affinity.Normal; // 빛: 미정
            }
        }

        /// <summary>
        /// 고른 자리 기준 궁합 좋은 순 (노션에 목록 정렬 규칙이 없어 순서는 임의로 정함):
        /// 1) 고를 수 있는 펫 먼저 (농장 배치 중·잠긴 펫은 뒤)  2) 좋아함 → 보통 → 싫어함  3) 원래 순서.
        /// </summary>
        private void RebuildViewOrder()
        {
            viewOrder.Clear();
            for (int i = 0; i < pets.Count; i++) viewOrder.Add(i);
            if (sortKind == null) return;
            var kind = sortKind.Value;
            viewOrder.Sort((a, b) =>
            {
                int c = Unusable(pets[a]).CompareTo(Unusable(pets[b]));
                if (c != 0) return c;
                c = Score(AffinityOf(pets[b].element, kind)).CompareTo(Score(AffinityOf(pets[a].element, kind)));
                return c != 0 ? c : a.CompareTo(b);
            });
        }

        private static int Score(Affinity a) => a == Affinity.Like ? 1 : a == Affinity.Dislike ? -1 : 0;

        private static int Unusable(PetInfo pet) => pet.locked || pet.atFarm ? 1 : 0;

        private static string KindName(KitchenSlotKind kind) => kind == KitchenSlotKind.Pan ? "프라이팬/웍" : "재료 트레이";

        private int PetIndexAt(int position) => position >= 0 && position < viewOrder.Count ? viewOrder[position] : -1;

        private Sprite BadgeOf(Element element)
        {
            int i = element == Element.Fire ? 0 : element == Element.Water ? 1 : element == Element.Earth ? 2
                : element == Element.Wind ? 3 : element == Element.Light ? 4 : -1;
            return i >= 0 && elementBadges != null && i < elementBadges.Length ? elementBadges[i] : null;
        }

        private static Sprite ArtOf(PetInfo pet) => pet.icon != null ? pet.icon : PetArt.Get(pet.element);

        private void Refresh()
        {
            RebuildViewOrder();
            page = Mathf.Clamp(page, 0, PageCount - 1);
            bool paged = PageCount > 1;
            if (prevPageButton != null)
            {
                prevPageButton.gameObject.SetActive(paged);
                nextPageButton.gameObject.SetActive(paged);
                pageText.gameObject.SetActive(paged);
                prevPageButton.interactable = page > 0;
                nextPageButton.interactable = page < PageCount - 1;
                pageText.text = $"{page + 1} / {PageCount}";
            }

            for (int c = 0; c < cards.Count; c++)
            {
                var card = cards[c];
                int i = PetIndexAt(page * PageSize + c); // 이 카드가 보여 주는 펫 (pets 인덱스, 없으면 -1)
                bool has = i >= 0;
                var pet = has ? pets[i] : null;
                bool locked = !has || pet.locked;
                bool placed = !locked && RowOfPet(i) >= 0;
                bool farm = !locked && pet.atFarm;

                card.frame.sprite = locked ? cardLocked : i == selectedPet ? cardSelected : placed ? cardPlaced : cardNormal;
                var art = locked ? null : ArtOf(pet);
                card.art.sprite = art;
                card.art.gameObject.SetActive(art != null);
                card.art.color = placed || farm ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
                var badge = locked ? null : BadgeOf(pet.element);
                card.element.sprite = badge;
                card.element.gameObject.SetActive(badge != null);
                card.nameText.text = locked ? "잠김" : pet.displayName;
                card.nameText.color = locked ? Faint : placed || farm ? Muted : Dark;
                card.tag.SetActive(placed || farm);
                card.tagText.text = farm ? "농장" : "배치됨";
                if (card.lockIcon != null) card.lockIcon.SetActive(false); // 자물쇠는 카드_잠김 그림에 있음
            }

            for (int r = 0; r < rows.Count; r++)
            {
                var row = rows[r];
                bool filled = rowPet[r] >= 0;
                var pet = filled ? pets[rowPet[r]] : null;
                row.disc.sprite = filled ? discFilled : discEmpty;
                var art = filled ? ArtOf(pet) : null;
                row.art.sprite = art;
                row.art.gameObject.SetActive(art != null);
                var badge = filled ? BadgeOf(pet.element) : null;
                row.element.sprite = badge;
                row.element.gameObject.SetActive(badge != null);
                row.nameText.text = filled ? pet.displayName : selectedPet >= 0 ? "여기에 놓기" : "비어 있어요";
                row.nameText.color = filled ? Dark : Faint;
                var a = filled ? AffinityOf(pet.element, row.kind) : Affinity.Normal;
                row.affinityTag.gameObject.SetActive(a != Affinity.Normal);
                row.affinityTag.sprite = a == Affinity.Like ? tagLike : tagDislike;
                row.affinityText.text = a == Affinity.Like ? "♥ 잘 맞아요" : "안 맞아요";
            }
        }
    }
}
