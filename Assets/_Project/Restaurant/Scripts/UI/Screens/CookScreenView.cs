using System;
using System.Collections;
using System.Collections.Generic;
using Farm.Data;
using Farm.Restaurant;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    public enum CookStep
    {
        Ingredients = 0, // 재료 담기: 트레이 카드 → 볼
        Prep = 1,        // 손질: 도마
        Fire = 2,        // 굽기: 불 세기 + 온도계 + 익힘
        Plate = 3        // 완성: [서빙하기] / [다시 만들기]
    }

    /// <summary>
    /// B. 조리 화면 · 4단계 (디자인 목업 v2 기준: art/restaurant-cooking-ui.md).
    /// 왼쪽은 탑뷰 조리대 위의 도구 그림(볼 · 도마 · 팬 · 접시)에 재료/요리 아이콘을 올린다.
    /// 오른쪽 패널은 단계별 내용, 오른쪽 아래 금색 [다음] 버튼으로 단계를 넘긴다.
    ///
    /// 재료는 영업 준비에서 정한 주방 트레이에서 꺼낸다 (노션 1-6: 트레이 펫 = 자동 보충).
    /// 굽기: 약불/중불/강불로 온도를 조절하고, 익힘이 목표 구간일 때 [꺼내기]를 누른다.
    ///   완성도 = 꺼낸 순간의 익힘 (목표 구간 100 / 가까움 70 / 그 밖 40),
    ///   너무 뜨거운 구간에 오래 두면(겉이 탐) 한 단계 내린다. 프라이팬 펫은 익는 속도를 높인다.
    /// 화면 그림(스프라이트)은 씬에서 연결한다. 씬 빌더로 다시 만들면 그림 연결이 빠진다.
    /// </summary>
    public class CookScreenView : MonoBehaviour
    {
        [Serializable]
        private class TrayCard
        {
            public Button button;
            public Image background;
            public Image icon;
            public TMP_Text nameText;
            public GameObject badge;
            public TMP_Text badgeText;
            public TMP_Text hintText;
        }

        [Header("공통")]
        [SerializeField] private Image stepBar;
        [SerializeField] private Sprite[] stepBarSprites = new Sprite[4];
        [SerializeField] private TMP_Text[] stepLabels = new TMP_Text[4];
        [SerializeField] private TMP_Text[] stepNumbers = new TMP_Text[4];
        [SerializeField] private Image customerFace;
        [SerializeField] private TMP_Text customerInitial;
        [SerializeField] private TMP_Text orderText;
        [SerializeField] private GameObject[] stations = new GameObject[4];
        [SerializeField] private TMP_Text panelTitle;
        [SerializeField] private TMP_Text panelDesc;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextLabel;
        [SerializeField] private Button subButton;
        [SerializeField] private TMP_Text subLabel;
        [SerializeField] private TMP_Text hintText;

        [Header("1. 재료 담기")]
        [SerializeField] private TrayCard[] trayCards = new TrayCard[3];
        [SerializeField] private Sprite cardNormal;
        [SerializeField] private Sprite cardSelected;
        [SerializeField] private Sprite cardEmpty;
        [SerializeField] private TMP_Text trayPetText;
        [SerializeField] private Image[] bowlFood = new Image[2];
        [SerializeField] private Button[] bowlSlots = new Button[2];
        [SerializeField] private Image[] bowlSlotIcons = new Image[2];
        [SerializeField] private Sprite slotEmpty;
        [SerializeField] private Sprite slotFilled;
        [SerializeField] private TMP_Text bowlCountText;

        [Header("2. 손질")]
        [SerializeField] private Button boardButton;
        [SerializeField] private Image[] boardFood = new Image[2];
        [SerializeField] private Image[] prepIcons = new Image[2];
        [SerializeField] private Image prepFill;
        [SerializeField] private TMP_Text prepCountText;
        [SerializeField] private GameObject prepDoneTag;
        [SerializeField] private GameObject tapGuide;

        [Header("3. 굽기")]
        [SerializeField] private Image[] panFood = new Image[2];
        [SerializeField] private TMP_Text fireStatusText;
        [SerializeField] private RectTransform thermoNeedle;
        [SerializeField] private Vector2 thermoRange = new Vector2(-97.5f, 240f); // 온도 0 → 1 바늘 y
        [SerializeField] private Image donenessFill;
        [SerializeField] private TMP_Text donenessText;
        [SerializeField] private Button[] heatButtons = new Button[3];
        [SerializeField] private RectTransform heatSelection;

        [Header("4. 완성")]
        [SerializeField] private Image dishIcon;
        [SerializeField] private GameObject newBadge;
        [SerializeField] private TMP_Text dishText;
        [SerializeField] private Image[] stars = new Image[3];
        [SerializeField] private Sprite starOn;
        [SerializeField] private Sprite starOff;
        [SerializeField] private TMP_Text qualityText;
        [SerializeField] private RectTransform ingredientRow;
        [SerializeField] private TMP_Text plateReactionText;

        [Header("손질")]
        [SerializeField, Min(1)] private int prepTaps = 4;

        [Header("굽기 (임시 값, 기획 확정 필요)")]
        [Tooltip("약불 / 중불 / 강불이 향하는 온도 (0~1, 온도계 아래 → 위)")]
        [SerializeField] private Vector3 heatTargets = new Vector3(0.35f, 0.61f, 0.88f);
        [Tooltip("온도가 목표 온도로 움직이는 속도 (초당)")]
        [SerializeField] private float tempSpeed = 0.35f;
        [Tooltip("딱 좋은 온도(0.61)에서 초당 익는 양. 0.10이면 약 9초에 90%")]
        [SerializeField] private float cookRate = 0.10f;
        [Tooltip("프라이팬에 펫이 있을 때 익는 속도 배수 (노션 1-6: 굽기·볶기 가속)")]
        [SerializeField] private float petFireSpeed = 2f;
        [SerializeField] private Vector2 greenZone = new Vector2(0.52f, 0.70f);
        [Tooltip("이 온도를 넘으면 겉이 탄다")]
        [SerializeField] private float scorchTemp = 0.78f;
        [Tooltip("겉이 타는 온도에 이 시간(초) 넘게 있으면 완성도 한 단계 내림")]
        [SerializeField] private float scorchLimit = 1.5f;
        [Tooltip("익힘 목표 구간 (완성도 100)")]
        [SerializeField] private Vector2 targetDoneness = new Vector2(0.78f, 0.95f);
        [Tooltip("목표 밖이어도 이 범위면 '가까움' (완성도 70)")]
        [SerializeField] private Vector2 nearDoneness = new Vector2(0.65f, 1.0f);
        [Tooltip("[꺼내기]가 켜지는 익힘")]
        [SerializeField, Range(0f, 1f)] private float minTakeOut = 0.3f;
        [SerializeField] private float maxDoneness = 1.3f;
        [SerializeField, Range(0, 100)] private int qualityInZone = 100;
        [SerializeField, Range(0, 100)] private int qualityNear = 70;
        [SerializeField, Range(0, 100)] private int qualityFar = 40;
        [SerializeField] private float stepDelay = 0.25f;

        /// <summary>[손질하기]를 눌러 재료가 정해졌을 때.</summary>
        public event Action<List<IngredientAmount>> IngredientsConfirmed;
        public event Action PrepFinished;
        public event Action FireFinished;
        /// <summary>손질 단계에서 도마를 탭할 때마다 (칼질 소리용).</summary>
        public event Action BoardTapped;

        /// <summary>굽기 단계에서 불 위에 올라 있는지 (볶기 소리용). 꺼내면 false.</summary>
        public bool IsStirring => Step == CookStep.Fire && fireRunning;
        public event Action RetryPressed;
        /// <summary>완성 단계에서 [서빙하기]를 눌렀을 때.</summary>
        public event Action ServePressed;

        public CookStep Step { get; private set; }

        /// <summary>마지막 굽기의 완성도(0~100%). [꺼내기]를 누를 때 정해진다.</summary>
        public int LastQuality { get; private set; } = CookingJudge.FullQuality;

        private static readonly string[] StepNames = { "재료 담기", "손질", "굽기", "완성" };
        private static readonly string[] HeatNames = { "약불", "중불", "강불" };
        private static readonly Color Dark = new Color32(0x37, 0x46, 0x58, 255);
        private static readonly Color Muted = new Color32(0x6E, 0x64, 0x5A, 255);
        private static readonly Color Faint = new Color32(0xA5, 0x9C, 0x92, 255);

        private readonly IngredientData[] bowl = new IngredientData[2];
        private KitchenTrays trays;
        private string panPet;
        private bool panPetFire; // 프라이팬 펫이 불 속성일 때만 굽기 가속
        private int assistChance; // 펫 조리 정확도: 아쉬운 완성도를 한 단계 올려 줄 확률(%)
        private float specialtySpeed = 1f; // 펫 조리 속도 보정
        private int prepCount;
        private bool fireRunning;
        private int heat = 1;
        private float temp;
        private float doneness;
        private float scorchTime;
        private float animTime;
        private bool served;
        private bool busy;
        private List<IngredientAmount> confirmed = new List<IngredientAmount>();

        // ---------- 에디터 빌드 (씬 빌더용 뼈대. 그림은 씬에서 연결) ----------

        public void Build()
        {
            var bg = gameObject.AddComponent<Image>();
            bg.color = UiTheme.Wood;

            // 위: 주문 칩 · 단계 바
            var chip = UiFactory.Box(transform, "OrderChip", new Vector2(-656, 445), new Vector2(538, 88), UiTheme.Panel);
            chip.raycastTarget = false;
            customerFace = UiFactory.Circle(chip.transform, "Face", new Vector2(-225, 0), 68, UiTheme.Cream);
            customerInitial = UiFactory.Label(customerFace.transform, "Initial", "?", 30, Vector2.zero, new Vector2(68, 68), UiTheme.Text);
            UiFactory.Label(chip.transform, "Caption", "주문", 17, new Vector2(10, 18), new Vector2(380, 26), Muted, TextAlignmentOptions.Left);
            orderText = UiFactory.Label(chip.transform, "Order", "", 21, new Vector2(10, -12), new Vector2(380, 34), Dark, TextAlignmentOptions.Left);
            stepBar = UiFactory.Box(transform, "StepBar", new Vector2(-10, 434), new Vector2(778, 170), Color.white, false);
            stepBar.raycastTarget = false;
            for (int i = 0; i < 4; i++)
            {
                stepLabels[i] = UiFactory.Label(stepBar.transform, $"Label{i + 1}", StepNames[i], 19,
                    new Vector2(-281.25f + 187.5f * i, -30), new Vector2(150, 30), Muted);
                stepNumbers[i] = UiFactory.Label(stepBar.transform, $"Number{i + 1}", (i + 1).ToString(), 18,
                    new Vector2(-281.25f + 187.5f * i, 22.5f), new Vector2(40, 40), Muted);
            }

            // 오른쪽 패널 · 버튼 · 힌트
            var panel = UiFactory.Box(transform, "Panel", new Vector2(630, 60), new Vector2(590, 700), UiTheme.Panel);
            panel.raycastTarget = false;
            panelTitle = UiFactory.Label(transform, "PanelTitle", "", 34, new Vector2(630, 357), new Vector2(520, 50), Dark);
            panelDesc = UiFactory.Label(transform, "PanelDesc", "", 20, new Vector2(630, 283), new Vector2(520, 34), Muted);
            nextButton = UiFactory.CreateButton(transform, "NextButton", "", new Vector2(725, -380), new Vector2(400, 100),
                UiTheme.Orange, Color.white, 32);
            nextLabel = nextButton.GetComponentInChildren<TMP_Text>();
            subButton = UiFactory.CreateButton(transform, "SubButton", "", new Vector2(420, -380), new Vector2(170, 80),
                UiTheme.Panel, Dark, 22);
            subLabel = subButton.GetComponentInChildren<TMP_Text>();
            var hint = UiFactory.Box(transform, "Hint", new Vector2(-310, -445), new Vector2(475, 75), UiTheme.Panel);
            hint.raycastTarget = false;
            hintText = UiFactory.Label(hint.transform, "Text", "", 21, Vector2.zero, new Vector2(430, 60), Dark, TextAlignmentOptions.Left);

            for (int i = 0; i < 4; i++)
            {
                stations[i] = UiFactory.Stretch(transform, $"Station{i + 1}_{StepNames[i]}").gameObject;
                stations[i].transform.SetSiblingIndex(1 + i); // 배경 바로 위, UI 아래
            }
            BuildIngredientStation(stations[0].transform);
            BuildPrepStation(stations[1].transform);
            BuildFireStation(stations[2].transform);
            BuildPlateStation(stations[3].transform);
        }

        private Image Tool(Transform root, string name, Vector2 pos, Vector2 size)
        {
            var img = UiFactory.Box(root, name, pos, size, Color.white, false);
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        private static Image Food(Transform parent, string name, Vector2 pos, float size)
        {
            var img = UiFactory.Rect(parent, name, pos, new Vector2(size, size)).gameObject.AddComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private void BuildIngredientStation(Transform root)
        {
            Tool(root, "Bowl", new Vector2(-310, 50), new Vector2(660, 656));
            bowlFood[0] = Food(root, "BowlFood1", new Vector2(-310, 60), 260);
            bowlFood[1] = Food(root, "BowlFood2", new Vector2(-220, 60), 210);
            for (int i = 0; i < 2; i++)
            {
                bowlSlots[i] = UiFactory.CreateButton(root, $"BowlSlot{i + 1}", "", new Vector2(-372.5f + 100 * i, -300),
                    new Vector2(80, 80), UiTheme.Panel, Dark, 20, true);
                bowlSlotIcons[i] = Food(bowlSlots[i].transform, "Icon", Vector2.zero, 52);
            }
            bowlCountText = UiFactory.Label(root, "BowlCount", "담은 재료 0 / 2", 24, new Vector2(-60, -300),
                new Vector2(260, 40), Dark, TextAlignmentOptions.Left);

            float[] xs = { 450f, 633.75f, 817.5f };
            for (int i = 0; i < 3; i++)
            {
                var b = UiFactory.CreateButton(root, $"TrayCard{i + 1}", "", new Vector2(xs[i], 150), new Vector2(165, 160),
                    UiTheme.Panel, Dark, 19);
                var card = new TrayCard { button = b, background = (Image)b.targetGraphic };
                card.icon = Food(b.transform, "Icon", new Vector2(0, 12.5f), 78);
                card.nameText = b.GetComponentInChildren<TMP_Text>();
                card.nameText.rectTransform.anchoredPosition = new Vector2(0, -52.5f);
                card.nameText.rectTransform.sizeDelta = new Vector2(160, 30);
                var badge = UiFactory.Box(b.transform, "Badge", new Vector2(41, 54), new Vector2(68, 33), UiTheme.Header);
                badge.raycastTarget = false;
                card.badge = badge.gameObject;
                card.badgeText = UiFactory.Label(badge.transform, "Text", "×0", 18, Vector2.zero, new Vector2(68, 33), Color.white);
                card.hintText = UiFactory.Label(root, $"TrayHint{i + 1}", "", 17, new Vector2(xs[i], 48), new Vector2(170, 28), Muted);
                trayCards[i] = card;
            }
            trayPetText = UiFactory.Label(root, "TrayPet", "", 19, new Vector2(630, -40), new Vector2(520, 60), Muted);
        }

        private void BuildPrepStation(Transform root)
        {
            var board = Tool(root, "Board", new Vector2(-310, 25), new Vector2(1060, 691));
            board.raycastTarget = true;
            boardButton = board.gameObject.AddComponent<Button>();
            boardButton.transition = Selectable.Transition.None;
            boardFood[0] = Food(root, "BoardFood1", new Vector2(-310, -20), 230);
            boardFood[1] = Food(root, "BoardFood2", new Vector2(-140, -20), 200);
            tapGuide = UiFactory.Rect(root, "TapGuide", new Vector2(137.5f, -87.5f), new Vector2(215, 215)).gameObject;
            tapGuide.AddComponent<Image>().raycastTarget = false;
            UiFactory.Label(tapGuide.transform, "Text", "탭! 탭!", 26, new Vector2(0, -100), new Vector2(200, 40), Dark);

            prepIcons[0] = Food(root, "PrepIcon1", new Vector2(630, 135), 137);
            prepIcons[1] = Food(root, "PrepIcon2", new Vector2(700, 135), 120);
            UiFactory.Label(root, "PrepLabel", "칼질", 22, new Vector2(485, -3), new Vector2(200, 34), Dark, TextAlignmentOptions.Left);
            prepCountText = UiFactory.Label(root, "PrepCount", "0 / 4", 22, new Vector2(775, -3), new Vector2(200, 34), Dark,
                TextAlignmentOptions.Right);
            var barBg = UiFactory.Box(root, "PrepBar", new Vector2(630, -46), new Vector2(510, 52.5f), UiTheme.Grey, false);
            barBg.raycastTarget = false;
            prepFill = UiFactory.Box(barBg.transform, "Fill", Vector2.zero, new Vector2(510, 52.5f), UiTheme.Orange, false);
            prepFill.type = Image.Type.Filled;
            prepFill.fillMethod = Image.FillMethod.Horizontal;
            prepFill.raycastTarget = false;
            var tag = UiFactory.Box(root, "PrepDoneTag", new Vector2(630, -144), new Vector2(440, 122), UiTheme.Green, false);
            tag.raycastTarget = false;
            UiFactory.Label(tag.transform, "Text", "손질 완료! 깔끔하게 잘렸어요", 21, Vector2.zero, new Vector2(400, 50), Color.white);
            prepDoneTag = tag.gameObject;
        }

        private void BuildFireStation(Transform root)
        {
            Tool(root, "Pan", new Vector2(-260, 17.5f), new Vector2(985, 745));
            panFood[0] = Food(root, "PanFood1", new Vector2(-394, 27), 200);
            panFood[1] = Food(root, "PanFood2", new Vector2(-314, -20), 180);
            var tag = UiFactory.Box(root, "FireStatus", new Vector2(-310, 345), new Vector2(520, 122), UiTheme.Green, false);
            tag.raycastTarget = false;
            fireStatusText = UiFactory.Label(tag.transform, "Text", "", 21, Vector2.zero, new Vector2(480, 50), Color.white);

            UiFactory.Box(root, "Thermometer", new Vector2(433.75f, 52.5f), new Vector2(122.5f, 440), Color.white, false).raycastTarget = false;
            var needle = UiFactory.Box(root, "Needle", new Vector2(446.25f, 0), new Vector2(87.5f, 30), Dark, false);
            needle.raycastTarget = false;
            thermoNeedle = needle.rectTransform;
            UiFactory.Label(root, "TempLabel", "온도", 17, new Vector2(433.75f, -182), new Vector2(100, 26), Muted);

            UiFactory.Box(root, "RingBg", new Vector2(690, 142.5f), new Vector2(225, 225), Color.white, false).raycastTarget = false;
            donenessFill = UiFactory.Box(root, "RingFill", new Vector2(690, 142.5f), new Vector2(225, 225), UiTheme.Orange, false);
            donenessFill.type = Image.Type.Filled;
            donenessFill.fillMethod = Image.FillMethod.Radial360;
            donenessFill.fillOrigin = (int)Image.Origin360.Top;
            donenessFill.fillClockwise = true;
            donenessFill.raycastTarget = false;
            donenessText = UiFactory.Label(root, "RingValue", "0%", 34, new Vector2(690, 152.5f), new Vector2(160, 44), Dark);
            UiFactory.Label(root, "RingLabel", "익힘", 18, new Vector2(690, 115), new Vector2(120, 26), Muted);
            UiFactory.Label(root, "Target", "목표 80~95%", 19, new Vector2(690, 40), new Vector2(240, 28), Muted);
            UiFactory.Label(root, "BurnNote", "타기 시작: 100%", 16, new Vector2(690, 10), new Vector2(240, 26), Faint);

            UiFactory.Box(root, "HeatBar", new Vector2(630, -225), new Vector2(555, 135), UiTheme.Panel, false).raycastTarget = false;
            var sel = UiFactory.Box(root, "HeatSelection", new Vector2(630, -225), new Vector2(158.3f, 65), UiTheme.Orange, false);
            sel.raycastTarget = false;
            heatSelection = sel.rectTransform;
            for (int i = 0; i < 3; i++)
            {
                heatButtons[i] = UiFactory.CreateButton(root, $"Heat{i + 1}", HeatNames[i], new Vector2(630 + (i - 1) * 163.3f, -225),
                    new Vector2(163.3f, 70), Color.clear, Dark, 22, false);
                heatButtons[i].transition = Selectable.Transition.None;
            }
        }

        private void BuildPlateStation(Transform root)
        {
            var glow = UiFactory.Box(root, "Glow", new Vector2(-310, 25), new Vector2(800, 800), new Color(1f, 0.9f, 0.67f, 0.59f), false);
            glow.raycastTarget = false;
            Tool(root, "Plate", new Vector2(-310, 37.5f), new Vector2(735, 733));
            dishIcon = Food(root, "DishIcon", new Vector2(-310, 45), 420);

            var badge = UiFactory.Box(root, "NewBadge", new Vector2(630, 265), new Vector2(332.5f, 115), UiTheme.Orange, false);
            badge.raycastTarget = false;
            UiFactory.Label(badge.transform, "Text", "NEW  레시피 도감 등록", 19, Vector2.zero, new Vector2(300, 40), Color.white);
            newBadge = badge.gameObject;
            dishText = UiFactory.Label(root, "DishName", "", 42, new Vector2(630, 165), new Vector2(520, 56), Dark);
            for (int i = 0; i < 3; i++)
            {
                stars[i] = UiFactory.Box(root, $"Star{i + 1}", new Vector2(567.5f + 62.5f * i, 86), new Vector2(67.5f, 67.5f), UiTheme.Orange, false);
                stars[i].raycastTarget = false;
            }
            qualityText = UiFactory.Label(root, "Quality", "", 24, new Vector2(630, 15), new Vector2(400, 34), Dark);
            ingredientRow = UiFactory.Rect(root, "IngredientRow", new Vector2(630, -70), new Vector2(520, 60));
            plateReactionText = UiFactory.Label(root, "Reaction", "", 20, new Vector2(630, -165), new Vector2(520, 80), Muted);
        }

        // ---------- 런타임 ----------

        private void Awake()
        {
            nextButton.onClick.AddListener(OnNext);
            subButton.onClick.AddListener(OnSub);
            for (int i = 0; i < trayCards.Length; i++)
            {
                int captured = i;
                trayCards[i].button.onClick.AddListener(() => TapTray(captured));
            }
            for (int i = 0; i < bowlSlots.Length; i++)
            {
                int captured = i;
                bowlSlots[i].onClick.AddListener(() => RemoveFromBowl(captured));
            }
            boardButton.onClick.AddListener(TapBoard);
            for (int i = 0; i < heatButtons.Length; i++)
            {
                int captured = i;
                heatButtons[i].onClick.AddListener(() => SetHeat(captured));
            }
        }

        /// <summary>조리 화면 진입. 재료는 주방 트레이에서 꺼낸다.</summary>
        /// <param name="panPetIsFire">프라이팬 펫이 불 속성이면 true. 다른 속성 펫은 옆에서 지켜보기만 한다.</param>
        public void Open(Order order, KitchenTrays kitchenTrays, string panPetName, bool panPetIsFire = false,
            int cookingAccuracy = 0, int cookingSpeedPercent = 0)
        {
            gameObject.SetActive(true);
            if (trays != null) trays.Changed -= RefreshIngredients;
            trays = kitchenTrays;
            trays.Changed += RefreshIngredients;
            panPet = panPetName;
            panPetFire = panPetName != null && panPetIsFire;
            assistChance = panPet == null ? 0 : cookingAccuracy;
            specialtySpeed = panPet == null ? 1f : 1f + cookingSpeedPercent / 100f;
            orderText.text = OrderTexts.Bubble(order);
            var portrait = order.Customer.Portrait;
            customerFace.sprite = portrait;
            customerFace.color = portrait != null ? Color.white : UiTheme.Cream;
            customerInitial.text = portrait != null ? string.Empty : UiFactory.FirstLetter(order.Customer.DisplayName);
            BindTrays();
            ShowStep(CookStep.Ingredients);
        }

        public void Hide()
        {
            if (trays != null) trays.Changed -= RefreshIngredients;
            gameObject.SetActive(false);
        }

        public void ShowStep(CookStep step)
        {
            Step = step;
            busy = false;
            for (int i = 0; i < stations.Length; i++) stations[i].SetActive(i == (int)step);
            if (stepBarSprites != null && (int)step < stepBarSprites.Length && stepBarSprites[(int)step] != null)
                stepBar.sprite = stepBarSprites[(int)step];
            for (int i = 0; i < stepLabels.Length; i++)
            {
                stepLabels[i].fontStyle = i == (int)step ? FontStyles.Bold : FontStyles.Normal;
                stepLabels[i].color = i <= (int)step ? Dark : Muted;
                if (stepNumbers != null && i < stepNumbers.Length && stepNumbers[i] != null)
                {
                    stepNumbers[i].text = (i + 1).ToString();
                    stepNumbers[i].color = i == (int)step ? Color.white : Muted;
                    stepNumbers[i].gameObject.SetActive(i >= (int)step); // 지난 단계는 체크 표시(그림)
                }
            }
            subButton.gameObject.SetActive(step == CookStep.Ingredients || step == CookStep.Plate);
            nextButton.gameObject.SetActive(true);

            switch (step)
            {
                case CookStep.Ingredients:
                    SetPanel("재료 담기", "트레이를 탭해서 볼에 담아요");
                    nextLabel.text = "손질하기 ›";
                    subLabel.text = "비우기";
                    hintText.text = "같은 재료를 2개 담으면 다른 요리가 돼요";
                    bowl[0] = bowl[1] = null;
                    RefreshIngredients();
                    break;
                case CookStep.Prep:
                    SetPanel("재료 손질", "도마를 탭해서 썰어요");
                    nextLabel.text = "굽기 ›";
                    hintText.text = "도마를 톡톡 탭해서 썰어요";
                    prepCount = 0;
                    ShowFood(boardFood, confirmed);
                    Place(boardFood, new Vector2(-330, -30), FoodCount(), 150f, 240f, 200f);
                    ShowFood(prepIcons, confirmed);
                    Place(prepIcons, new Vector2(630, 135), FoodCount(), 70f, 137f, 115f);
                    RefreshPrep();
                    break;
                case CookStep.Fire:
                    SetPanel("불 조절", "온도를 초록 구간에 맞춰요");
                    nextLabel.text = "꺼내기";
                    hintText.text = panPetFire ? $"{panPet} 화르륵! 불을 봐 줘서 빨리 익어요"
                        : panPet != null ? $"{panPet}이(가) 지켜보고 있어요"
                        : "너무 오래 두면 타요! 80% 넘으면 꺼내세요";
                    ShowFood(panFood, confirmed);
                    Place(panFood, new Vector2(-394, 25), FoodCount(), 75f, 210f, 175f);
                    temp = 0.15f;
                    doneness = 0f;
                    scorchTime = 0f;
                    fireRunning = true;
                    LastQuality = CookingJudge.FullQuality;
                    SetHeat(1);
                    RefreshFire();
                    break;
                case CookStep.Plate:
                    SetPanel("완성!", string.Empty);
                    nextLabel.text = "서빙하기";
                    subLabel.text = "다시 만들기";
                    hintText.text = "서빙하면 손님 반응을 볼 수 있어요";
                    break;
            }
        }

        /// <summary>예전 호환용. 지금은 굽기 도구가 하나(팬 그림)라 쓰지 않는다.</summary>
        public void SetCookware(bool wok) { }

        /// <summary>완성 단계 표시. reaction은 서빙 후 채운다.</summary>
        public void ShowPlate(RecipeData recipe, float seconds, bool isNew)
        {
            ShowStep(CookStep.Plate);
            served = false;
            dishText.text = recipe != null ? recipe.DisplayName : "정체불명의 요리";
            var icon = recipe != null ? recipe.Icon : null;
            dishIcon.sprite = icon;
            dishIcon.gameObject.SetActive(icon != null);
            newBadge.SetActive(isNew);
            int starCount = recipe == null ? 0 : LastQuality >= qualityInZone ? 3 : LastQuality >= qualityNear ? 2 : 1;
            for (int i = 0; i < stars.Length; i++) stars[i].sprite = i < starCount ? starOn : starOff;
            qualityText.text = $"완성도 {LastQuality}%";
            BuildIngredientRow();
            plateReactionText.color = Muted;
            plateReactionText.fontSize = 20;
            plateReactionText.text = "손님이 원한 요리가 맞을까요?";
            nextButton.interactable = true;
            subButton.interactable = true;
        }

        public void ShowServed(string reaction)
        {
            served = true;
            plateReactionText.color = Dark;
            plateReactionText.fontSize = 28;
            plateReactionText.text = reaction;
            nextButton.interactable = false;
            subButton.interactable = false;
        }

        private void SetPanel(string title, string desc)
        {
            panelTitle.text = title;
            panelDesc.text = desc;
        }

        private void OnNext()
        {
            if (busy) return;
            switch (Step)
            {
                case CookStep.Ingredients: ConfirmIngredients(); break;
                case CookStep.Prep:
                    if (prepCount < prepTaps) return;
                    busy = true;
                    StartCoroutine(AfterDelay(() => PrepFinished?.Invoke()));
                    break;
                case CookStep.Fire: TakeOut(); break;
                case CookStep.Plate:
                    if (served) return;
                    busy = true;
                    nextButton.interactable = false;
                    subButton.interactable = false;
                    ServePressed?.Invoke();
                    break;
            }
        }

        private void OnSub()
        {
            if (busy) return;
            if (Step == CookStep.Ingredients)
            {
                bowl[0] = bowl[1] = null;
                RefreshIngredients();
            }
            else if (Step == CookStep.Plate && !served)
            {
                RetryPressed?.Invoke();
            }
        }

        private void Update()
        {
            animTime += Time.deltaTime;
            if (Step == CookStep.Fire) UpdateFire();
            if (Step == CookStep.Prep && tapGuide != null)
            {
                float s = 1f + Mathf.Sin(animTime * 6f) * 0.06f;
                tapGuide.transform.localScale = new Vector3(s, s, 1f);
            }
        }

        // ----- 1. 재료 담기 -----

        private void BindTrays()
        {
            int pets = 0;
            for (int i = 0; i < trayCards.Length; i++)
            {
                bool has = trays != null && i < trays.Trays.Count;
                var card = trayCards[i];
                card.icon.sprite = has ? trays.Trays[i].Ingredient.Icon : null;
                card.icon.gameObject.SetActive(has && card.icon.sprite != null);
                card.nameText.text = has ? trays.Trays[i].Ingredient.DisplayName : "잠김";
                card.badge.SetActive(has);
                if (has && trays.Trays[i].HasPet) pets++;
            }
            trayPetText.text = pets > 0
                ? "펫이 있는 트레이는 비면 창고에서 자동으로 채워요"
                : "트레이가 비면 탭해서 창고에서 채워요";
        }

        private void TapTray(int index)
        {
            if (Step != CookStep.Ingredients || trays == null || index >= trays.Trays.Count) return;
            var tray = trays.Trays[index];
            if (Available(index) > 0)
            {
                AddToBowl(tray.Ingredient);
                return;
            }
            if (tray.Amount == 0) trays.Refill(index); // Changed 이벤트로 화면이 갱신된다
        }

        private void AddToBowl(IngredientData ingredient)
        {
            for (int i = 0; i < bowl.Length; i++)
            {
                if (bowl[i] != null) continue;
                bowl[i] = ingredient;
                RefreshIngredients();
                return;
            }
        }

        private void RemoveFromBowl(int index)
        {
            if (Step != CookStep.Ingredients || bowl[index] == null) return;
            bowl[index] = null;
            if (index == 0 && bowl[1] != null) { bowl[0] = bowl[1]; bowl[1] = null; }
            RefreshIngredients();
        }

        private void ConfirmIngredients()
        {
            var picked = PickedFromBowl();
            if (picked.Count == 0) return;
            busy = true;
            confirmed = picked;
            StartCoroutine(AfterDelay(() => IngredientsConfirmed?.Invoke(picked)));
        }

        private List<IngredientAmount> PickedFromBowl()
        {
            var picked = new List<IngredientAmount>();
            foreach (var ing in bowl)
            {
                if (ing != null) picked.Add(new IngredientAmount(ing, 1));
            }
            return picked;
        }

        /// <summary>트레이에 남은 것 중 아직 볼에 담지 않은 개수.</summary>
        private int Available(int trayIndex)
        {
            var tray = trays.Trays[trayIndex];
            int inBowl = 0;
            foreach (var b in bowl) if (b == tray.Ingredient) inBowl++;
            return tray.Amount - inBowl;
        }

        private void RefreshIngredients()
        {
            if (trays == null) return;
            for (int i = 0; i < trayCards.Length; i++)
            {
                var card = trayCards[i];
                if (i >= trays.Trays.Count)
                {
                    card.background.sprite = cardEmpty;
                    card.button.interactable = false;
                    card.nameText.color = Faint;
                    card.hintText.text = string.Empty;
                    continue;
                }
                var tray = trays.Trays[i];
                int left = Available(i);
                int inBowl = tray.Amount - left;
                int inWarehouse = trays.Warehouse.GetCount(tray.Ingredient);
                card.badgeText.text = $"×{left}";
                card.background.sprite = inBowl > 0 ? cardSelected : left > 0 ? cardNormal : cardEmpty;
                card.nameText.color = left > 0 || inBowl > 0 ? Dark : Faint;
                card.icon.color = left > 0 || inBowl > 0 ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                card.hintText.text = tray.Amount == 0
                    ? (inWarehouse > 0 ? (tray.HasPet ? "펫이 채우는 중" : "탭해서 채우기") : "창고 비었음")
                    : $"창고 {inWarehouse}";
                card.button.interactable = left > 0 || (tray.Amount == 0 && inWarehouse > 0);
            }

            int count = 0;
            for (int i = 0; i < bowl.Length; i++)
            {
                bool has = bowl[i] != null;
                if (has) count++;
                var icon = has ? bowl[i].Icon : null;
                bowlSlotIcons[i].sprite = icon;
                bowlSlotIcons[i].gameObject.SetActive(icon != null);
                ((Image)bowlSlots[i].targetGraphic).sprite = has ? slotFilled : slotEmpty;
                var label = bowlSlots[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = has && icon == null ? UiFactory.FirstLetter(bowl[i].DisplayName) : string.Empty;
            }
            // 볼 안 그림: 1개면 가운데 크게, 2개면 나란히
            for (int i = 0; i < bowlFood.Length; i++)
            {
                var icon = bowl[i] != null ? bowl[i].Icon : null;
                bowlFood[i].sprite = icon;
                bowlFood[i].gameObject.SetActive(icon != null);
            }
            Place(bowlFood, new Vector2(-310, 60), count, 95f, 260f, 210f);
            bowlCountText.text = $"담은 재료 {count} / {bowl.Length}";
            if (Step == CookStep.Ingredients) nextButton.interactable = count > 0;
        }

        // ----- 2. 손질 -----

        private void TapBoard()
        {
            if (Step != CookStep.Prep || prepCount >= prepTaps) return;
            prepCount++;
            BoardTapped?.Invoke();
            foreach (var f in boardFood) if (f.gameObject.activeSelf) f.transform.localScale = new Vector3(1.08f, 0.94f, 1f);
            StartCoroutine(Settle(boardFood));
            RefreshPrep();
        }

        private void RefreshPrep()
        {
            prepFill.fillAmount = (float)prepCount / prepTaps;
            prepCountText.text = $"{prepCount} / {prepTaps}";
            bool done = prepCount >= prepTaps;
            prepDoneTag.SetActive(done);
            tapGuide.SetActive(!done);
            nextButton.interactable = done;
        }

        // ----- 3. 굽기 -----

        private void SetHeat(int index)
        {
            if (Step != CookStep.Fire || !fireRunning) return;
            heat = Mathf.Clamp(index, 0, 2);
            var p = heatSelection.anchoredPosition;
            heatSelection.anchoredPosition = new Vector2(((RectTransform)heatButtons[heat].transform).anchoredPosition.x, p.y);
            for (int i = 0; i < heatButtons.Length; i++)
            {
                var t = heatButtons[i].GetComponentInChildren<TMP_Text>();
                if (t != null) t.fontStyle = i == heat ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        private void UpdateFire()
        {
            if (!fireRunning) return;
            float dt = Time.deltaTime;
            temp = Mathf.MoveTowards(temp, heatTargets[heat], tempSpeed * dt);
            float speed = cookRate * (temp / 0.61f) * (panPetFire ? petFireSpeed : 1f) * specialtySpeed;
            doneness = Mathf.Min(maxDoneness, doneness + speed * dt);
            if (temp > scorchTemp) scorchTime += dt;

            // 팬 위 재료: 지글지글 살짝 들썩
            for (int i = 0; i < panFood.Length; i++)
            {
                if (!panFood[i].gameObject.activeSelf) continue;
                float wob = Mathf.Sin(animTime * (6f + temp * 8f) + i * 1.7f) * (1.5f + temp * 4f);
                panFood[i].rectTransform.localRotation = Quaternion.Euler(0, 0, wob);
                // 익을수록 노릇하게, 타면 거뭇하게
                float d = Mathf.Clamp01(doneness);
                var cooked = Color.Lerp(Color.white, new Color(0.86f, 0.66f, 0.52f), d);
                if (doneness > 1f) cooked = Color.Lerp(cooked, new Color(0.45f, 0.32f, 0.26f), Mathf.Clamp01((doneness - 1f) / (maxDoneness - 1f)));
                panFood[i].color = cooked;
            }
            RefreshFire();
        }

        private void RefreshFire()
        {
            if (thermoNeedle != null)
                thermoNeedle.anchoredPosition = new Vector2(thermoNeedle.anchoredPosition.x, Mathf.Lerp(thermoRange.x, thermoRange.y, temp));
            donenessFill.fillAmount = Mathf.Clamp01(doneness);
            donenessFill.color = doneness > 1f ? new Color(0.85f, 0.35f, 0.25f) : Color.white;
            donenessText.text = $"{Mathf.RoundToInt(doneness * 100)}%";
            nextButton.interactable = fireRunning && doneness >= minTakeOut;

            string status;
            if (doneness > 1f) status = "타기 시작했어요! 얼른 꺼내요";
            else if (doneness >= targetDoneness.x && doneness <= targetDoneness.y) status = "지금이에요! 꺼내세요";
            else if (temp > scorchTemp) status = "너무 뜨거워요! 겉이 탈 수 있어요";
            else if (temp > greenZone.y) status = "조금 뜨거워요";
            else if (temp >= greenZone.x) status = "지글지글… 딱 좋은 온도예요!";
            else status = "온도가 낮아요… 천천히 익어요";
            fireStatusText.text = status;
        }

        private void TakeOut()
        {
            if (!fireRunning || doneness < minTakeOut) return;
            fireRunning = false;
            busy = true;
            int q;
            if (doneness >= targetDoneness.x && doneness <= targetDoneness.y) q = qualityInZone;
            else if (doneness >= nearDoneness.x && doneness <= nearDoneness.y) q = qualityNear;
            else q = qualityFar;
            if (scorchTime > scorchLimit) q = q >= qualityInZone ? qualityNear : qualityFar; // 겉이 탐 → 한 단계 내림
            if (q < qualityInZone && assistChance > 0 && UnityEngine.Random.Range(0, 100) < assistChance)
            {
                q = q < qualityNear ? qualityNear : qualityInZone; // 펫 도움: 한 단계 올림
                LastQuality = q;
                fireStatusText.text = $"{panPet} 도움! 완성도 {q}%";
            }
            else
            {
                LastQuality = q;
                fireStatusText.text = q >= qualityInZone ? "딱 알맞게 구웠어요!" : q >= qualityNear ? "조금 아쉬워요" : "아쉽게 됐어요";
            }
            nextButton.interactable = false;
            StartCoroutine(AfterDelay(() => FireFinished?.Invoke()));
        }

        // ----- 4. 완성 -----

        private void BuildIngredientRow()
        {
            for (int i = ingredientRow.childCount - 1; i >= 0; i--) Destroy(ingredientRow.GetChild(i).gameObject);
            var counts = new List<IngredientAmount>();
            foreach (var a in confirmed)
            {
                int k = counts.FindIndex(c => c.Ingredient == a.Ingredient);
                if (k >= 0) counts[k] = new IngredientAmount(a.Ingredient, counts[k].Count + a.Count);
                else counts.Add(a);
            }
            var font = dishText.font;
            float x = -(counts.Count * 100f + 150f) * 0.5f;
            foreach (var c in counts)
            {
                var icon = Food(ingredientRow, "Icon", new Vector2(x + 27, 0), 55);
                icon.sprite = c.Ingredient.Icon;
                var t = UiFactory.Label(ingredientRow, "Count", $"× {c.Count}", 20, new Vector2(x + 85, 0), new Vector2(60, 34), Dark,
                    TextAlignmentOptions.Left);
                t.font = font;
                x += 100f;
            }
            var steps = UiFactory.Label(ingredientRow, "Steps", "· 손질 · 굽기", 20, new Vector2(x + 75, 0), new Vector2(150, 34), Muted,
                TextAlignmentOptions.Left);
            steps.font = font;
        }

        // ----- 공통 -----

        private void ShowFood(Image[] slots, List<IngredientAmount> picked)
        {
            var list = new List<Sprite>();
            foreach (var a in picked) for (int k = 0; k < a.Count; k++) list.Add(a.Ingredient.Icon);
            for (int i = 0; i < slots.Length; i++)
            {
                var sp = i < list.Count ? list[i] : null;
                slots[i].sprite = sp;
                slots[i].gameObject.SetActive(sp != null);
                slots[i].transform.localScale = Vector3.one;
                slots[i].rectTransform.localRotation = Quaternion.identity;
                slots[i].color = Color.white;
            }
        }

        private int FoodCount()
        {
            int n = 0;
            foreach (var a in confirmed) n += a.Count;
            return n;
        }

        /// <summary>아이콘 1개면 가운데, 2개면 좌우로 나란히 놓는다.</summary>
        private static void Place(Image[] items, Vector2 center, int count, float gap, float sizeOne, float sizeTwo)
        {
            for (int i = 0; i < items.Length; i++)
            {
                var rt = items[i].rectTransform;
                if (count <= 1) { rt.anchoredPosition = center; rt.sizeDelta = new Vector2(sizeOne, sizeOne); }
                else { rt.anchoredPosition = center + new Vector2(i == 0 ? -gap : gap, 0); rt.sizeDelta = new Vector2(sizeTwo, sizeTwo); }
            }
        }

        private IEnumerator Settle(Image[] items)
        {
            yield return new WaitForSeconds(0.08f);
            foreach (var f in items) f.transform.localScale = Vector3.one;
        }

        private IEnumerator AfterDelay(Action action)
        {
            yield return new WaitForSeconds(stepDelay);
            action();
        }
    }
}
