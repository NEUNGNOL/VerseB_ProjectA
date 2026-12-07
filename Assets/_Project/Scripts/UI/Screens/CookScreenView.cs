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
    /// 이번 버전은 화면 뼈대라 손질·불 조리는 탭으로 끝내는 임시 조작이다 (미니게임은 다음 단계).
    /// </summary>
    public class CookScreenView : MonoBehaviour
    {
        [Serializable]
        private class TrayItem
        {
            public Button button;
            public TMP_Text nameText;
            public TMP_Text countText;
            public IngredientData ingredient;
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
        [SerializeField] private TMP_Text prepPetText;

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
        [SerializeField] private float petAutoTime = 1.0f;

        /// <summary>그릇이 다 차서(또는 "이대로 조리") 재료가 정해졌을 때.</summary>
        public event Action<List<IngredientAmount>> IngredientsConfirmed;
        public event Action PrepFinished;
        public event Action FireFinished;
        public event Action RetryPressed;

        public CookStep Step { get; private set; }

        private readonly List<TrayItem> trayItems = new List<TrayItem>();
        private readonly IngredientData[] bowl = new IngredientData[2];
        private IIngredientStock stock;
        private IReadOnlyList<RecipeData> recipes;
        private float prepProgress;
        private bool fireRunning;
        private float fireTime;
        private string boardPet, panPet;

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
            UiFactory.Label(trayTemplate.transform, "Count", "×0", 22, new Vector2(0, -60), new Vector2(160, 40), UiTheme.Header);

            var locked = UiFactory.Box(trayRoot, "TrayLocked", Vector2.zero, new Vector2(180, 200), UiTheme.Locked, true, true);
            UiFactory.Label(locked.transform, "Text", "잠김", 26, Vector2.zero, new Vector2(160, 40), UiTheme.Grey);

            UiFactory.Tag(root, "TrayNote", "트레이 탭 → 그릇에 담기", new Vector2(-660, -130), 300);
            trayPetText = UiFactory.Tag(root, "TrayPet", "펫: 비면 자동 보충", new Vector2(-660, -180), 300);

            // 그릇
            var bowlImg = UiFactory.Box(root, "Bowl", new Vector2(420, 40), new Vector2(520, 320), Color.white, true, true);
            UiFactory.Label(bowlImg.transform, "Title", "그릇", 30, new Vector2(0, 120), new Vector2(200, 50), UiTheme.Text);
            for (int i = 0; i < 2; i++)
            {
                bowlSlots[i] = UiFactory.CreateButton(bowlImg.transform, $"BowlSlot{i + 1}", "+", new Vector2(-110 + i * 220, -20),
                    new Vector2(170, 170), UiTheme.Panel, UiTheme.Text, 30, true, true);
            }
            UiFactory.Tag(root, "BowlNote", "모든 칸이 차면 자동 이동 · 칸 탭 = 빼기", new Vector2(420, -170), 420);
            cookNowButton = UiFactory.CreateButton(root, "CookNowButton", "이대로 조리 (임시)", new Vector2(420, -250),
                new Vector2(300, 60), UiTheme.Orange, UiTheme.TextLight, 24);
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
            UiFactory.Tag(board.transform, "HowTo", "탭해서 썰기", new Vector2(-300, 180), 200);
            var knife = UiFactory.Box(root, "Knife", new Vector2(520, 60), new Vector2(50, 440), UiTheme.Grey, true, true);
            knife.raycastTarget = false;
            prepGauge = UiFactory.Gauge(root, "PrepGauge", new Vector2(-120, -250), new Vector2(900, 30), UiTheme.Green);
            UiFactory.Tag(root, "GaugeNote", "게이지 100% → 자동 이동", new Vector2(-420, -310), 300);
            prepPetText = UiFactory.Label(root, "PetText", "", 40, new Vector2(620, 300), new Vector2(400, 80), UiTheme.Pink);
        }

        private void BuildFireStation(Transform root)
        {
            var pan = UiFactory.Circle(root, "Pan", new Vector2(-420, 40), 440, UiTheme.Pan, true);
            panButton = pan.gameObject.AddComponent<Button>();
            panButton.targetGraphic = pan;
            var handle = UiFactory.Box(root, "Handle", new Vector2(-90, 40), new Vector2(260, 50), UiTheme.Header, true);
            handle.raycastTarget = false;
            UiFactory.Tag(root, "PanNote", "타이밍에 맞춰 팬 탭 → 자동 이동", new Vector2(-420, -250), 360);

            var panel = UiFactory.Box(root, "TimingPanel", new Vector2(480, 60), new Vector2(560, 440), Color.white, true, true);
            timingTrack = UiFactory.Box(panel.transform, "TimingTrack", new Vector2(-40, 130), new Vector2(400, 34), UiTheme.Grey).rectTransform;
            UiFactory.Box(timingTrack, "GoodZone", new Vector2(60, 0), new Vector2(90, 34), UiTheme.Green);
            timingMarker = UiFactory.Box(timingTrack, "Marker", Vector2.zero, new Vector2(10, 56), UiTheme.Line, false).rectTransform;
            UiFactory.Tag(panel.transform, "TimingNote", "타이밍 바", new Vector2(-120, 60), 140);

            var gaugeBg = UiFactory.Box(panel.transform, "Doneness", new Vector2(220, -20), new Vector2(40, 320), UiTheme.Grey);
            var fill = UiFactory.Box(gaugeBg.transform, "Fill", Vector2.zero, Vector2.zero, new Color(0.85f, 0.2f, 0.2f));
            donenessGauge = fill.rectTransform;
            donenessGauge.anchorMin = Vector2.zero;
            donenessGauge.anchorMax = Vector2.one;
            donenessGauge.offsetMin = donenessGauge.offsetMax = Vector2.zero;
            donenessGauge.pivot = new Vector2(0.5f, 0f);
            donenessGauge.localScale = new Vector3(1f, 0f, 1f);
            UiFactory.Tag(panel.transform, "DonenessNote", "익힘 게이지", new Vector2(60, -160), 160);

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
            UiFactory.Tag(root, "ServeNote", "연출 후 자동 서빙", new Vector2(420, -30), 220);
            plateReactionText = UiFactory.Label(root, "Reaction", "", 28, new Vector2(420, -140), new Vector2(560, 120), UiTheme.Header);
            retryButton = UiFactory.CreateButton(root, "RetryButton", "다시 조리", new Vector2(-380, -280), new Vector2(240, 64),
                UiTheme.Panel, UiTheme.Text, 26, false, true);
        }

        // ---------- 런타임 ----------

        private void Awake()
        {
            trayTemplate.gameObject.SetActive(false);
            noteButton.onClick.AddListener(() => notePopup.SetActive(!notePopup.activeSelf));
            for (int i = 0; i < bowlSlots.Length; i++)
            {
                int captured = i;
                bowlSlots[i].onClick.AddListener(() => RemoveFromBowl(captured));
            }
            cookNowButton.onClick.AddListener(ConfirmIngredients);
            boardButton.onClick.AddListener(TapBoard);
            panButton.onClick.AddListener(TapPan);
            retryButton.onClick.AddListener(() => RetryPressed?.Invoke());
        }

        /// <summary>조리 화면 진입. 트레이에 쓸 재료 목록과 창고를 받는다.</summary>
        public void Open(Order order, IReadOnlyList<IngredientData> ingredients, IReadOnlyList<RecipeData> recipeList,
            IIngredientStock ingredientStock, string trayPet, string boardPetName, string panPetName)
        {
            gameObject.SetActive(true);
            stock = ingredientStock;
            recipes = recipeList;
            boardPet = boardPetName;
            panPet = panPetName;
            noteText.text = $"{order.Customer.DisplayName}\n{OrderTexts.Bubble(order)}";
            notePopup.SetActive(false);
            trayPetText.text = trayPet != null ? $"{trayPet}: 비면 자동 보충" : "펫 없음: 직접 채우기";
            BuildTray(ingredients);
            ShowStep(CookStep.Ingredients);
        }

        public void Hide() => gameObject.SetActive(false);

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
                    prepPetText.text = boardPet != null ? $"{boardPet} 탁탁탁!" : string.Empty;
                    if (boardPet != null) StartCoroutine(PetAutoComplete(() => PrepFinished?.Invoke()));
                    break;
                case CookStep.Fire:
                    fireTime = 0f;
                    fireRunning = panPet == null;
                    donenessGauge.localScale = new Vector3(1f, 0f, 1f);
                    firePetText.text = panPet != null ? $"{panPet} 화르륵!" : string.Empty;
                    if (panPet != null) StartCoroutine(PetAutoComplete(() => FireFinished?.Invoke()));
                    break;
            }
        }

        /// <summary>완성 단계 표시. reaction은 서빙 후 채운다.</summary>
        public void ShowPlate(RecipeData recipe, float seconds, bool isNew)
        {
            ShowStep(CookStep.Plate);
            dishText.text = recipe != null ? recipe.DisplayName : "정체불명의 요리";
            int s = Mathf.FloorToInt(seconds);
            statsText.text = $"조리 {s / 60}:{s % 60:00}\n완성도 --%";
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
            if (Step != CookStep.Fire || !fireRunning) return;
            fireTime += Time.deltaTime;
            float half = timingTrack.rect.width * 0.5f;
            float x = Mathf.PingPong(fireTime * markerSpeed, 1f) * 2f * half - half;
            timingMarker.anchoredPosition = new Vector2(x, 0f);
            donenessGauge.localScale = new Vector3(1f, Mathf.Clamp01(fireTime / 4f), 1f);
        }

        // ----- 1. 재료 -----

        private void BuildTray(IReadOnlyList<IngredientData> ingredients)
        {
            foreach (var item in trayItems) Destroy(item.button.gameObject);
            trayItems.Clear();

            foreach (var ing in ingredients)
            {
                var button = Instantiate(trayTemplate, trayRoot);
                button.gameObject.SetActive(true);
                button.transform.SetSiblingIndex(trayItems.Count + 1); // 템플릿(0) 다음, 잠김 칸 앞
                var texts = button.GetComponentsInChildren<TMP_Text>(true);
                var item = new TrayItem { button = button, ingredient = ing, nameText = texts[0], countText = texts[1] };
                item.nameText.text = ing.DisplayName;
                var captured = ing;
                button.onClick.AddListener(() => AddToBowl(captured));
                trayItems.Add(item);
            }
        }

        private void AddToBowl(IngredientData ingredient)
        {
            if (Step != CookStep.Ingredients) return;
            if (Available(ingredient) <= 0) return;
            for (int i = 0; i < bowl.Length; i++)
            {
                if (bowl[i] != null) continue;
                bowl[i] = ingredient;
                RefreshIngredients();
                if (bowl[bowl.Length - 1] != null) ConfirmIngredients(); // 모든 칸이 차면 자동 이동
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

        private int Available(IngredientData ingredient)
        {
            int inBowl = 0;
            foreach (var b in bowl) if (b == ingredient) inBowl++;
            return stock.GetCount(ingredient) - inBowl;
        }

        private void RefreshIngredients()
        {
            foreach (var item in trayItems)
            {
                int left = Available(item.ingredient);
                item.countText.text = $"×{left}";
                item.button.interactable = left > 0;
            }
            for (int i = 0; i < bowlSlots.Length; i++)
            {
                var label = bowlSlots[i].GetComponentInChildren<TMP_Text>();
                label.text = bowl[i] != null ? bowl[i].DisplayName : "+";
                ((Image)bowlSlots[i].targetGraphic).color = bowl[i] != null ? UiTheme.Cream : UiTheme.Panel;
            }
            // 그릇이 덜 찼어도 지금 담은 재료가 레시피와 맞으면 "이대로 조리" 허용 (1재료 요리용 임시 버튼)
            var picked = PickedFromBowl();
            cookNowButton.gameObject.SetActive(picked.Count > 0 && bowl[bowl.Length - 1] == null
                                               && CookingJudge.FindRecipe(picked, recipes) != null);
        }

        // ----- 2. 손질 -----

        private void TapBoard()
        {
            if (Step != CookStep.Prep || boardPet != null || prepProgress >= 1f) return;
            prepProgress = Mathf.Min(1f, prepProgress + prepPerTap);
            SetScaleX(prepGauge, prepProgress);
            if (prepProgress >= 1f) StartCoroutine(AfterDelay(() => PrepFinished?.Invoke()));
        }

        // ----- 3. 불 조리 -----

        private void TapPan()
        {
            if (Step != CookStep.Fire || !fireRunning) return;
            fireRunning = false; // 지금은 어느 타이밍이든 완료 (판정은 다음 단계)
            StartCoroutine(AfterDelay(() => FireFinished?.Invoke()));
        }

        // ----- 공통 -----

        private IEnumerator AfterDelay(Action action)
        {
            yield return new WaitForSeconds(stepDelay);
            action();
        }

        private IEnumerator PetAutoComplete(Action action)
        {
            yield return new WaitForSeconds(petAutoTime);
            action();
        }

        private static void SetScaleX(RectTransform rt, float x) => rt.localScale = new Vector3(x, 1f, 1f);
    }
}
