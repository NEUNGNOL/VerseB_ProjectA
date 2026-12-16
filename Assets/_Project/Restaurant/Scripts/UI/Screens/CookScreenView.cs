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
        Ingredients = 0, // 재료: 트레이 → 그릇
        Prep = 1,        // 손질: 도마
        Fire = 2,        // 불 조리: 프라이팬
        Plate = 3        // 완성: 접시 → 자동 서빙
    }

    /// <summary>
    /// B. 조리 화면 · 4단계 스테이션 (스케치 v7). [다음] 버튼 없이 단계가 끝나면 자동으로 넘어간다.
    /// 주방 펫 규칙은 노션 1-6 기준: 트레이 펫 = 자동 보충, 프라이팬 펫 = 굽기 가속. 손질은 플레이어가 직접.
    /// 불 조리: 다 익은 뒤 팬을 탭한 순간 타이밍 바 마커 위치로 완성도(100/70/40%)를 정한다.
    /// </summary>
    public class CookScreenView : MonoBehaviour
    {
        [Serializable]
        private class TrayItem
        {
            public Button button;
            public TMP_Text nameText;
            public TMP_Text countText;
            public TMP_Text hintText; // 예전에 만든 씬에는 없을 수 있다 (씬 다시 만들기 권장)
            public int trayIndex;
        }

        [Header("상단 탭")]
        [SerializeField] private Image[] tabs = new Image[4];
        [SerializeField] private Button noteButton;
        [SerializeField] private GameObject notePopup;
        [SerializeField] private TMP_Text noteText;
        [SerializeField] private GameObject[] stations = new GameObject[4];

        [Header("1. 재료")]
        [SerializeField] private RectTransform trayRoot;
        [SerializeField] private Button trayTemplate;
        [SerializeField] private TMP_Text trayPetText;
        [SerializeField] private Button[] bowlSlots = new Button[2];
        [SerializeField] private Button cookNowButton;

        [Header("2. 손질")]
        [SerializeField] private Button boardButton;
        [SerializeField] private RectTransform prepGauge;

        [Header("3. 불 조리")]
        [SerializeField] private Button panButton;
        [SerializeField] private RectTransform timingTrack;
        [SerializeField] private RectTransform timingMarker;
        [SerializeField] private RectTransform donenessGauge;
        [SerializeField] private TMP_Text firePetText;

        [Header("4. 완성")]
        [SerializeField] private TMP_Text dishText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private GameObject newBadge;
        [SerializeField] private Button retryButton;
        [SerializeField] private TMP_Text plateReactionText;

        [Header("임시 조작 값")]
        [SerializeField, Range(0.1f, 1f)] private float prepPerTap = 0.34f;
        [SerializeField] private float markerSpeed = 1.2f;
        [SerializeField] private float stepDelay = 0.35f;
        [Tooltip("펫 없이 익힘 게이지가 다 차는 시간(초). 플레이어가 기다린다.")]
        [SerializeField] private float fireDuration = 4f;
        [Tooltip("프라이팬에 펫이 있을 때 익는 속도 배수 (노션 1-6: 굽기·볶기 가속)")]
        [SerializeField] private float petFireSpeed = 2f;

        [Header("완성도 (타이밍 바)")]
        [Tooltip("마커가 초록 칸 밖이어도 이 거리(px) 안이면 '가까움'")]
        [SerializeField] private float nearZoneMargin = 60f;
        [SerializeField, Range(0, 100)] private int qualityInZone = 100;
        [SerializeField, Range(0, 100)] private int qualityNear = 70;
        [SerializeField, Range(0, 100)] private int qualityFar = 40;

        [Header("볶기 연출")]
        [SerializeField] private float stirSwing = 32f;      // 앞뒤로 미는 거리(px)
        [SerializeField] private float stirTilt = 5f;        // 앞뒤로 기울이는 각도
        [SerializeField] private float stirSpeed = 1.6f;     // 초당 앞뒤 왕복 수
        [SerializeField] private float tossInterval = 1.6f;  // 토스 간격(초)
        [SerializeField] private float tossHeight = 46f;

        /// <summary>[조리 시작]을 눌러 재료가 정해졌을 때.</summary>
        public event Action<List<IngredientAmount>> IngredientsConfirmed;
        public event Action PrepFinished;
        public event Action FireFinished;
        public event Action RetryPressed;
        /// <summary>손질 단계에서 도마를 탭할 때마다 (칼질 소리용).</summary>
        public event Action BoardTapped;

        /// <summary>불 단계에서 팬이 흔들리는 중인지 (볶기 소리용). 다 익거나 팬을 꺼내면 false.</summary>
        public bool IsStirring => Step == CookStep.Fire && fireRunning && doneness < 1f;

        public CookStep Step { get; private set; }

        /// <summary>마지막 불 조리의 완성도(0~100%). 팬을 탭할 때 정해진다.</summary>
        public int LastQuality { get; private set; } = CookingJudge.FullQuality;

        private readonly List<TrayItem> trayItems = new List<TrayItem>();
        private readonly IngredientData[] bowl = new IngredientData[2];
        private KitchenTrays trays;
        private float prepProgress;
        private bool fireRunning;
        private float fireTime;
        private float doneness;
        private string panPet;
        private int assistChance;
        private float specialtySpeed;
        private bool panPetFire; // 프라이팬 펫이 불 속성일 때만 화르륵(불 1.5배·굽기 가속)
        private FlameEffect flame;
        private Vector2 panHome;
        private bool panHomeSaved;
        private float stirTime;
        private float stirAmount;
        private bool useWok;

        // ---------- 에디터 빌드 ----------

        public void Build()
        {
            var bg = gameObject.AddComponent<Image>();
            bg.color = UiTheme.Panel;

            // 상단 탭바
            var bar = UiFactory.Box(transform, "TabBar", new Vector2(0, 470), new Vector2(1920, 70), UiTheme.Header, false);
            string[] names = { "재료", "손질", "불 조리", "완성" };
            for (int i = 0; i < 4; i++)
            {
                tabs[i] = UiFactory.Box(bar.transform, $"Tab{i + 1}", new Vector2(-840 + i * 150, 0), new Vector2(130, 40), UiTheme.Grey);
                UiFactory.Label(tabs[i].transform, "Text", names[i], 20, Vector2.zero, new Vector2(130, 40), UiTheme.TextLight);
            }
            noteButton = UiFactory.CreateButton(bar.transform, "NoteButton", "손님 노트 +", new Vector2(820, 0), new Vector2(200, 50),
                UiTheme.Header, UiTheme.TextLight, 22);

            for (int i = 0; i < 4; i++)
            {
                stations[i] = UiFactory.Stretch(transform, $"Station{i + 1}_{names[i]}", 0, 0, 70, 0).gameObject;
            }
            BuildIngredientStation(stations[0].transform);
            BuildPrepStation(stations[1].transform);
            BuildFireStation(stations[2].transform);
            BuildPlateStation(stations[3].transform);

            // 손님 노트 팝업 (맨 위에 그려지도록 마지막에 만든다)
            var popup = UiFactory.Box(transform, "NotePopup", new Vector2(620, 300), new Vector2(560, 220), Color.white, true, true);
            noteText = UiFactory.Label(popup.transform, "Text", "", 26, Vector2.zero, new Vector2(520, 200), UiTheme.Text);
            notePopup = popup.gameObject;
            notePopup.SetActive(false);
        }

        private void BuildIngredientStation(Transform root)
        {
            trayRoot = UiFactory.Rect(root, "Tray", new Vector2(-440, 40), new Vector2(760, 220));
            var layout = trayRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 24;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;

            trayTemplate = UiFactory.CreateButton(trayRoot, "TrayItemTemplate", "", Vector2.zero, new Vector2(180, 200),
                Color.white, UiTheme.Text, 26, false, true);
            var label = trayTemplate.GetComponentInChildren<TMP_Text>();
            label.rectTransform.anchoredPosition = new Vector2(0, 60);
            label.alignment = TextAlignmentOptions.Center;
            UiFactory.Label(trayTemplate.transform, "Count", "×0", 22, new Vector2(0, -40), new Vector2(160, 40), UiTheme.Header);
            UiFactory.Label(trayTemplate.transform, "Hint", "", 16, new Vector2(0, -78), new Vector2(170, 30), UiTheme.Grey);

            var locked = UiFactory.Box(trayRoot, "TrayLocked", Vector2.zero, new Vector2(180, 200), UiTheme.Locked, true, true);
            UiFactory.Label(locked.transform, "Text", "잠김", 26, Vector2.zero, new Vector2(160, 40), UiTheme.Grey);

            trayPetText = UiFactory.Tag(root, "TrayPet", "펫: 비면 창고에서 자동 보충", new Vector2(-600, -180), 420);

            // 그릇
            var bowlImg = UiFactory.Box(root, "Bowl", new Vector2(420, 40), new Vector2(520, 320), Color.white, true, true);
            UiFactory.Label(bowlImg.transform, "Title", "그릇", 30, new Vector2(0, 120), new Vector2(200, 50), UiTheme.Text);
            for (int i = 0; i < 2; i++)
            {
                bowlSlots[i] = UiFactory.CreateButton(bowlImg.transform, $"BowlSlot{i + 1}", "+", new Vector2(-110 + i * 220, -20),
                    new Vector2(170, 170), UiTheme.Panel, UiTheme.Text, 30, true, true);
            }
            cookNowButton = UiFactory.CreateButton(root, "CookStartButton", "조리 시작", new Vector2(420, -250),
                new Vector2(300, 70), UiTheme.Green, UiTheme.TextLight, 28);
        }

        private void BuildPrepStation(Transform root)
        {
            var board = UiFactory.Box(root, "CuttingBoard", new Vector2(-120, 60), new Vector2(900, 440), UiTheme.Wood, true, true);
            boardButton = board.gameObject.AddComponent<Button>();
            boardButton.targetGraphic = board;
            for (int i = 0; i < 3; i++)
            {
                UiFactory.Circle(board.transform, $"Piece{i + 1}", new Vector2(-220 + i * 220, -10), 160, Color.white, true).raycastTarget = false;
            }
            var knife = UiFactory.Box(root, "Knife", new Vector2(520, 60), new Vector2(50, 440), UiTheme.Grey, true, true);
            knife.raycastTarget = false;
            prepGauge = UiFactory.Gauge(root, "PrepGauge", new Vector2(-120, -250), new Vector2(900, 30), UiTheme.Green);
        }

        private void BuildFireStation(Transform root)
        {
            var pan = UiFactory.Circle(root, "Pan", new Vector2(-420, 40), 440, UiTheme.Pan, true);
            panButton = pan.gameObject.AddComponent<Button>();
            panButton.targetGraphic = pan;
            var handle = UiFactory.Box(root, "Handle", new Vector2(-90, 40), new Vector2(260, 50), UiTheme.Header, true);
            handle.raycastTarget = false;

            var panel = UiFactory.Box(root, "TimingPanel", new Vector2(480, 60), new Vector2(560, 440), Color.white, true, true);
            timingTrack = UiFactory.Box(panel.transform, "TimingTrack", new Vector2(-40, 130), new Vector2(400, 34), UiTheme.Grey).rectTransform;
            UiFactory.Box(timingTrack, "GoodZone", new Vector2(60, 0), new Vector2(90, 34), UiTheme.Green);
            timingMarker = UiFactory.Box(timingTrack, "Marker", Vector2.zero, new Vector2(10, 56), UiTheme.Line, false).rectTransform;

            var gaugeBg = UiFactory.Box(panel.transform, "Doneness", new Vector2(220, -20), new Vector2(40, 320), UiTheme.Grey);
            var fill = UiFactory.Box(gaugeBg.transform, "Fill", Vector2.zero, Vector2.zero, new Color(0.85f, 0.2f, 0.2f));
            donenessGauge = fill.rectTransform;
            donenessGauge.anchorMin = Vector2.zero;
            donenessGauge.anchorMax = Vector2.one;
            donenessGauge.offsetMin = donenessGauge.offsetMax = Vector2.zero;
            donenessGauge.pivot = new Vector2(0.5f, 0f);
            donenessGauge.localScale = new Vector3(1f, 0f, 1f);

            firePetText = UiFactory.Label(root, "PetText", "", 40, new Vector2(620, 340), new Vector2(400, 80), UiTheme.Pink);
        }

        private void BuildPlateStation(Transform root)
        {
            var plate = UiFactory.Circle(root, "Plate", new Vector2(-380, 40), 460, Color.white, true);
            plate.raycastTarget = false;
            var food = UiFactory.Circle(plate.transform, "Food", Vector2.zero, 300, new Color(0.97f, 0.82f, 0.7f), true);
            food.raycastTarget = false;
            dishText = UiFactory.Label(plate.transform, "DishName", "", 30, Vector2.zero, new Vector2(280, 120), UiTheme.Text);

            var stats = UiFactory.Box(root, "StatsBox", new Vector2(420, 180), new Vector2(440, 160), Color.white, true, true);
            statsText = UiFactory.Label(stats.transform, "Text", "", 30, Vector2.zero, new Vector2(420, 150), UiTheme.Text);
            var badge = UiFactory.Box(root, "NewBadge", new Vector2(420, 50), new Vector2(440, 64), UiTheme.Pink);
            UiFactory.Label(badge.transform, "Text", "도감 NEW", 28, Vector2.zero, new Vector2(440, 64), UiTheme.TextLight);
            newBadge = badge.gameObject;
            plateReactionText = UiFactory.Label(root, "Reaction", "", 28, new Vector2(420, -140), new Vector2(560, 120), UiTheme.Header);
            retryButton = UiFactory.CreateButton(root, "RetryButton", "다시 조리", new Vector2(-380, -280), new Vector2(240, 64),
                UiTheme.Panel, UiTheme.Text, 26, false, true);
        }

        // ---------- 런타임 ----------

        /// <summary>
        /// 상단 바가 디자인 그림(일차·만족도·코인 칸)이면 예전 바(70)보다 아래까지 내려온다.
        /// 그만큼 탭 바와 조리 화면을 내려서 겹치지 않게 한다 (씬을 다시 만들 필요 없음).
        /// </summary>
        private void MoveBelowHeaderArt()
        {
            float shift = HeaderBarView.ArtBottom - HeaderBarView.ClassicHeight;
            if (shift <= 0f || RestaurantHudArt.Load() == null) return;

            // 탭 바(손님 노트 버튼 포함)와 손님 노트 팝업은 그대로 내린다
            foreach (var name in new[] { "TabBar", "NotePopup" })
            {
                if (transform.Find(name) is RectTransform rt) rt.anchoredPosition -= new Vector2(0, shift);
            }
            // 조리 단계 화면은 위쪽만 줄인다 (아래 끝은 그대로)
            foreach (var station in stations)
            {
                if (station != null && station.transform is RectTransform st) st.offsetMax -= new Vector2(0, shift);
            }
        }

        private void Awake()
        {
            UiFactory.HideByName(transform, "TrayNote", "BowlNote", "HowTo", "GaugeNote", "PanNote",
                "TimingNote", "DonenessNote", "ServeNote");
            MoveBelowHeaderArt();
            trayTemplate.gameObject.SetActive(false);
            noteButton.onClick.AddListener(() => notePopup.SetActive(!notePopup.activeSelf));
            for (int i = 0; i < bowlSlots.Length; i++)
            {
                int captured = i;
                bowlSlots[i].onClick.AddListener(() => RemoveFromBowl(captured));
            }
            cookNowButton.onClick.AddListener(ConfirmIngredients);
            cookNowButton.GetComponentInChildren<TMP_Text>().text = "조리 시작"; // 예전에 만든 씬도 이름이 바뀌도록
            boardButton.onClick.AddListener(TapBoard);
            panButton.onClick.AddListener(TapPan);
            retryButton.onClick.AddListener(() => RetryPressed?.Invoke());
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
            assistChance = panPet == null ? 0 : cookingAccuracy;
            specialtySpeed = panPet == null ? 1f : 1f + cookingSpeedPercent / 100f;
            panPetFire = panPetName != null && panPetIsFire;
            noteText.text = $"{order.Customer.DisplayName}\n{OrderTexts.Bubble(order)}";
            notePopup.SetActive(false);
            BuildTray();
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
            for (int i = 0; i < stations.Length; i++) stations[i].SetActive(i == (int)step);
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].color = i < (int)step ? UiTheme.Green : (i == (int)step ? UiTheme.Orange : UiTheme.Grey);
            }

            switch (step)
            {
                case CookStep.Ingredients:
                    bowl[0] = bowl[1] = null;
                    RefreshIngredients();
                    break;
                case CookStep.Prep:
                    prepProgress = 0f;
                    SetScaleX(prepGauge, 0f);
                    break;
                case CookStep.Fire:
                    fireTime = 0f;
                    doneness = 0f;
                    fireRunning = true;
                    stirTime = 0f;
                    LastQuality = CookingJudge.FullQuality;
                    donenessGauge.localScale = new Vector3(1f, 0f, 1f);
                    firePetText.text = panPetFire ? $"{panPet} 화르륵! 굽기 가속"
                        : panPet != null ? $"{panPet} 조리 보정 {assistChance}%"
                        : "익을 때까지 기다려요";
                    ApplyCookware();
                    break;
            }
        }


        /// <summary>불 조리 도구 선택: 국물 요리는 웍, 나머지는 프라이팬.</summary>
        public void SetCookware(bool wok) => useWok = wok;

        /// <summary>도형 팬(원 + 손잡이)을 숨기고 도구 그림을 올린다. 그림이 없으면 도형 그대로.</summary>
        private void ApplyCookware()
        {
            var sprite = useWok ? KitchenArt.Wok : KitchenArt.FryingPan;
            var panShape = panButton.targetGraphic as Image;
            if (panShape != null)
            {
                panShape.color = sprite != null ? Color.clear : UiTheme.Pan; // 투명해도 탭은 받는다
                var outline = panShape.GetComponent<Outline>();
                if (outline != null) outline.enabled = sprite == null;
            }
            var handle = panButton.transform.parent.Find("Handle");
            if (handle != null) handle.gameObject.SetActive(sprite == null);
            UiFactory.SetIcon(panButton.transform, "CookwareIcon", sprite, new Vector2(70, -10), 600);
            ApplyHand(sprite != null);
            EnsureFlame();
            UpdateFlame();
        }

        /// <summary>
        /// 손잡이를 잡은 손. 팬의 자식이라 볶을 때 같이 움직인다.
        /// 팬과 웍은 손잡이 끝 위치가 달라서 따로 맞춘다 (도구 그림 600px 기준 좌표).
        /// </summary>
        private void ApplyHand(bool hasCookwareArt)
        {
            var handSprite = hasCookwareArt ? KitchenArt.Hand : null;
            var pos = useWok ? new Vector2(305, -205) : new Vector2(285, -165);
            var hand = UiFactory.SetIcon(panButton.transform, "Hand", handSprite, pos, 150);
            if (hand == null) return;
            hand.rectTransform.anchoredPosition = pos;
            hand.rectTransform.localRotation = Quaternion.Euler(0, 0, useWok ? -28f : -32f);
            hand.transform.SetAsLastSibling(); // 도구 그림 위에
        }

        /// <summary>팬·웍 밑 가스불. 팬보다 먼저 그려서 팬 뒤로 불꽃이 올라오게 한다.</summary>
        private void EnsureFlame()
        {
            if (flame != null) return;
            var station = panButton.transform.parent;
            // 도구 그림의 몸통 가운데(x≈-400) 아래, 몸통 밑면보다 조금 낮은 곳에 밑동을 둔다
            flame = FlameEffect.Create(station, "Flame", new Vector2(-400, -120), 300);
            if (flame != null) flame.transform.SetSiblingIndex(panButton.transform.GetSiblingIndex());
        }

        /// <summary>불 세기: 꺼짐(조리 끝) / 약불(다 익음) / 화르륵(펫) / 보통.</summary>
        private void UpdateFlame()
        {
            if (flame == null) return;
            float intensity = !fireRunning ? 0f : doneness >= 1f ? 0.45f : panPetFire ? 1.5f : 1f;
            flame.SetIntensity(intensity);
        }

        /// <summary>완성 단계 표시. reaction은 서빙 후 채운다.</summary>
        public void ShowPlate(RecipeData recipe, float seconds, bool isNew)
        {
            ShowStep(CookStep.Plate);
            dishText.text = recipe != null ? recipe.DisplayName : "정체불명의 요리";
            // 요리 그림이 있으면 접시 위에 올리고 이름은 아래로 내린다
            var dishIcon = recipe != null ? recipe.Icon : null;
            UiFactory.SetIcon(dishText.transform.parent, "DishIcon", dishIcon, new Vector2(0, 30), 320);
            dishText.transform.SetAsLastSibling();
            dishText.rectTransform.anchoredPosition = dishIcon != null ? new Vector2(0, -175) : Vector2.zero;
            int s = Mathf.FloorToInt(seconds);
            statsText.text = $"조리 {s / 60}:{s % 60:00}\n완성도 {LastQuality}%";
            newBadge.SetActive(isNew);
            plateReactionText.text = string.Empty;
            retryButton.interactable = true;
        }

        public void ShowServed(string reaction)
        {
            plateReactionText.text = reaction;
            retryButton.interactable = false;
        }

        private void Update()
        {
            UpdateFlame();
            UpdateStir();
            if (Step != CookStep.Fire || !fireRunning) return;
            fireTime += Time.deltaTime;

            // 타이밍 바는 움직이기만 한다 (판정은 다음 단계)
            float half = timingTrack.rect.width * 0.5f;
            float x = Mathf.PingPong(fireTime * markerSpeed, 1f) * 2f * half - half;
            timingMarker.anchoredPosition = new Vector2(x, 0f);

            // 익힘: 보통은 fireDuration초, 불 속성 펫이 있으면 petFireSpeed배 빠르게
            float speed = (panPetFire ? petFireSpeed : 1f) * specialtySpeed;
            doneness = Mathf.Clamp01(doneness + Time.deltaTime * speed / Mathf.Max(0.1f, fireDuration));
            donenessGauge.localScale = new Vector3(1f, doneness, 1f);
            if (doneness >= 1f && panPet == null) firePetText.text = "다 익었어요! 팬을 탭하세요";
            if (doneness >= 1f && panPet != null) firePetText.text = $"{panPet}: 다 익었어! 팬을 탭해";
        }

        // ----- 1. 재료 -----

        private void BuildTray()
        {
            var lockedSlot = trayRoot.Find("TrayLocked");
            if (lockedSlot != null) lockedSlot.gameObject.SetActive(trays.Trays.Count < 3);
            foreach (var item in trayItems) Destroy(item.button.gameObject);
            trayItems.Clear();

            for (int i = 0; i < trays.Trays.Count; i++)
            {
                var button = Instantiate(trayTemplate, trayRoot);
                button.gameObject.SetActive(true);
                button.transform.SetSiblingIndex(trayItems.Count + 1); // 템플릿(0) 다음, 잠김 칸 앞
                var texts = button.GetComponentsInChildren<TMP_Text>(true);
                var item = new TrayItem { button = button, trayIndex = i, nameText = texts[0], countText = texts[1],
                    hintText = texts.Length > 2 ? texts[2] : null };
                item.nameText.text = trays.Trays[i].Ingredient.DisplayName;
                UiFactory.SetIcon(button.transform, "Icon", trays.Trays[i].Ingredient.Icon, new Vector2(0, 12), 96);
                int captured = i;
                button.onClick.AddListener(() => TapTray(captured));
                trayItems.Add(item);
            }

            int pets = 0;
            foreach (var t in trays.Trays) if (t.HasPet) pets++;
            trayPetText.text = pets > 0 ? "자동 보충 실패 시 빈 트레이를 탭하세요" : "펫 없음: 비면 탭해서 직접 채우기";
        }

        /// <summary>트레이 탭: 재료가 있으면 그릇에 담고, 비었으면 창고에서 채운다.</summary>
        private void TapTray(int index)
        {
            if (Step != CookStep.Ingredients) return;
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
                RefreshIngredients(); // 다 차도 자동으로 넘어가지 않는다. [조리 시작]을 눌러야 넘어간다.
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
            if (Step != CookStep.Ingredients) return;
            var picked = PickedFromBowl();
            if (picked.Count == 0) return;
            cookNowButton.gameObject.SetActive(false); // 연타 방지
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

        /// <summary>트레이에 남은 것 중 아직 그릇에 담지 않은 개수.</summary>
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
            foreach (var item in trayItems)
            {
                var tray = trays.Trays[item.trayIndex];
                int left = Available(item.trayIndex);
                int inWarehouse = trays.Warehouse.GetCount(tray.Ingredient);
                item.countText.text = $"×{left} / {trays.Capacity}";
                if (item.hintText != null)
                {
                    item.hintText.text = tray.Amount == 0
                        ? (inWarehouse > 0 ? "탭해서 채우기" : "창고 비었음")
                        : $"창고 {inWarehouse}";
                }
                item.button.interactable = left > 0 || (tray.Amount == 0 && inWarehouse > 0);
            }
            for (int i = 0; i < bowlSlots.Length; i++)
            {
                var label = bowlSlots[i].GetComponentInChildren<TMP_Text>();
                var icon = bowl[i] != null ? bowl[i].Icon : null;
                UiFactory.SetIcon(bowlSlots[i].transform, "Icon", icon, new Vector2(0, 10), 120);
                label.text = bowl[i] == null ? "+" : (icon != null ? string.Empty : bowl[i].DisplayName);
                ((Image)bowlSlots[i].targetGraphic).color = bowl[i] != null ? UiTheme.Cream : UiTheme.Panel;
            }
            // 재료를 1개 이상 담으면 [조리 시작] 표시. 레시피에 없는 조합도 조리할 수 있다 (판정에서 실패).
            if (Step == CookStep.Ingredients) cookNowButton.gameObject.SetActive(PickedFromBowl().Count > 0);
        }

        // ----- 2. 손질 (플레이어가 직접) -----

        private void TapBoard()
        {
            if (Step != CookStep.Prep || prepProgress >= 1f) return;
            prepProgress = Mathf.Min(1f, prepProgress + prepPerTap);
            BoardTapped?.Invoke();
            SetScaleX(prepGauge, prepProgress);
            if (prepProgress >= 1f) StartCoroutine(AfterDelay(() => PrepFinished?.Invoke()));
        }

        // ----- 3. 불 조리 -----

        private void TapPan()
        {
            if (Step != CookStep.Fire || !fireRunning) return;
            if (doneness < 1f) return; // 덜 익었으면 아직 못 꺼낸다
            fireRunning = false;
            LastQuality = MeasureQuality();
            if (LastQuality < qualityInZone && assistChance > 0 && UnityEngine.Random.Range(0, 100) < assistChance)
            {
                LastQuality = LastQuality < qualityNear ? qualityNear : qualityInZone;
                firePetText.text = $"{panPet} 도움! 완성도 {LastQuality}%";
            }
            else firePetText.text = LastQuality >= qualityInZone ? "딱 좋은 타이밍!" : LastQuality >= qualityNear ? "조금 아쉬워요" : "타이밍을 놓쳤어요";
            StartCoroutine(AfterDelay(() => FireFinished?.Invoke()));
        }

        /// <summary>마커와 초록 칸(GoodZone) 사이 거리로 완성도를 정한다. 씬에서 칸을 옮겨도 그대로 따라간다.</summary>
        private int MeasureQuality()
        {
            var zone = timingTrack.Find("GoodZone") as RectTransform;
            if (zone == null) return CookingJudge.FullQuality;
            float x = timingMarker.anchoredPosition.x;
            float gap = Mathf.Abs(x - zone.anchoredPosition.x) - zone.rect.width * 0.5f;
            if (gap <= 0f) return qualityInZone;
            return gap <= nearZoneMargin ? qualityNear : qualityFar;
        }

        /// <summary>
        /// 볶기: 팬을 앞뒤로 밀고 당기며 살짝 기울이고, tossInterval마다 위로 톡 튀긴다.
        /// 펫이 있으면 빨라지고, 다 익으면 잦아들어 멈춘다. 불 단계가 아니면 제자리.
        /// </summary>
        private void UpdateStir()
        {
            var rt = (RectTransform)panButton.transform;
            if (!panHomeSaved)
            {
                panHome = rt.anchoredPosition;
                panHomeSaved = true;
            }

            bool stirring = IsStirring;
            stirAmount = Mathf.MoveTowards(stirAmount, stirring ? 1f : 0f, Time.deltaTime * 2f);
            if (stirAmount <= 0f)
            {
                rt.anchoredPosition = panHome;
                rt.localRotation = Quaternion.identity;
                return;
            }

            float speed = panPetFire ? 1.6f : 1f; // 불 펫이 도우면 팬을 더 빨리 흔든다
            stirTime += Time.deltaTime * speed;
            float wave = Mathf.Sin(stirTime * stirSpeed * Mathf.PI * 2f);

            // 토스: 간격의 앞 30% 동안 위로 들렸다 내려온다 (손목을 꺾듯 더 기울인다)
            float tossPhase = Mathf.Repeat(stirTime, tossInterval) / tossInterval;
            float toss = tossPhase < 0.3f ? Mathf.Sin(tossPhase / 0.3f * Mathf.PI) : 0f;

            rt.anchoredPosition = panHome + new Vector2(wave * stirSwing, toss * tossHeight) * stirAmount;
            rt.localRotation = Quaternion.Euler(0, 0, (wave * stirTilt + toss * 8f) * stirAmount);
        }

        // ----- 공통 -----

        private IEnumerator AfterDelay(Action action)
        {
            yield return new WaitForSeconds(stepDelay);
            action();
        }

        private static void SetScaleX(RectTransform rt, float x) => rt.localScale = new Vector3(x, 1f, 1f);
    }
}
