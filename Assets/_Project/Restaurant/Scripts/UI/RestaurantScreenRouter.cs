using System.Collections;
using System.Collections.Generic;
using Farm.Data;
using Farm.Integration;
using Farm.Restaurant;
using Farm.Save;
using UnityEngine;

namespace Farm.UI
{
    /// <summary>
    /// 레스토랑 화면 흐름 (스케치 v7):
    /// 0. 영업 전 펫 배치 → A. 주문 → B. 조리 1~4 (자동 이동) → 자동 서빙 → A 복귀 … → 정산 → 다음 날.
    /// 주문 생성·판정·정산은 DaySession이 하고, 여기서는 화면 전환만 맡는다.
    /// </summary>
    public class RestaurantScreenRouter : MonoBehaviour
    {
        private enum UiScreen { Prep, Order, Cook, Settlement }

        [Tooltip("손님 노트와 같은 종족 금기 설정. 비우면 종족 판정 생략")]
        [SerializeField] private ScriptableObject raceTabooSource;
        [Tooltip("테스트용 제철 요리. 재료 1종을 쓰는 레시피만 등록. 빈 목록이면 기존 메뉴만 사용")]
        [SerializeField] private List<RecipeData> seasonalRecipes = new List<RecipeData>();
        private readonly List<RecipeData> todayMenu = new List<RecipeData>();
        private readonly List<IngredientData> todayTrays = new List<IngredientData>();

        [Header("데이터")]
        [SerializeField] private List<RecipeData> recipes = new List<RecipeData>();
        [Tooltip("일차별 손님 · 주문 유형 풀. 비워 두면 아래 손님 목록이 매일 오고 모든 주문 유형이 열린다")]
        [SerializeField] private DayScheduleData daySchedule;
        [SerializeField] private List<CustomerData> customers = new List<CustomerData>();
        [Tooltip("느낌형 주문이 열리는 발견 요리 수 (시스템 디자인 1-3 '요리 수가 늘어난 뒤'. 기획 확정 전 임시값)")]
        [SerializeField, Min(0)] private int feelingUnlockRecipeCount = 3;
        [Tooltip("요리 이름이 마을에 퍼지는 누적 판매 수 ('완벽'·'괜찮음'만 셈). 퍼지면 다음 날부터 이름형 주문이 나온다")]
        [SerializeField, Min(1)] private int nameKnownSales = RecipeFameTracker.DefaultNameKnownSales;

        [Header("테스트")]
        [Tooltip("켜면 랜덤 결과가 매번 같다 (시드 + 일차). 끄면 영업을 시작할 때마다 새로 뽑는다")]
        [SerializeField] private bool useFixedSeed;
        [SerializeField] private int fixedSeed = 1234;
        [Tooltip("0보다 크면 세이브와 상관없이 이 일차부터 시작한다 (테스트용)")]
        [SerializeField, Min(0)] private int testStartDay;
        [Tooltip("게임 세이브가 없을 때(레스토랑 씬만 바로 플레이) 쓰는 테스트 재고. 매일 다시 채운다.")]
        [SerializeField] private List<IngredientAmount> startingStock = new List<IngredientAmount>();
        [Tooltip("켜면 게임 세이브의 창고를 쓴다 (농장과 같은 재고). 끄면 항상 테스트 재고를 쓴다.")]
        [SerializeField] private bool useGameWarehouse = true;
        [SerializeField] private RewardRules rewardRules = RewardRules.Default;
        [Tooltip("재료 트레이 하나의 용량")]
        [SerializeField, Min(1)] private int trayCapacity = 5;

        [Header("화면")]
        [SerializeField] private HeaderBarView header;
        [SerializeField] private PrepScreenView prepScreen;
        [SerializeField] private OrderScreenView orderScreen;
        [SerializeField] private CookScreenView cookScreen;
        [SerializeField] private SettlementScreenView settlementScreen;

        [Header("펫 (가챠 펫 연결)")]
        [Tooltip("가챠 펫 DB (Assets/_Project/Gacha/Data/GachaDatabase.asset). 게임 세이브가 있으면 보유 펫을 영업 준비 화면에 보여 준다. " +
                 "비어 있거나 세이브가 없으면 영업 준비 화면의 임시 펫 목록을 쓴다. 메뉴: Tools > Farm > 레스토랑에 가챠 펫 DB 연결")]
        [SerializeField] private ScriptableObject petDatabase;
        [Header("주방 특기 테스트 밸런스")]
        [SerializeField, Range(0, 100)] private int specialtyAccuracy = 90;
        [Tooltip("재료 채우기 특기 10레벨당 자동 보충 확률 증가 (%p)")]
        [SerializeField, Range(0, 10)] private int refillBonus = 3;
        [Tooltip("조리 특기 10레벨당 익힘 속도 증가 (%)")]
        [SerializeField, Range(0, 30)] private int cookingSpeedBonus = 5;

        [Header("저장 (비워 두면 저장 안 함)")]
        [SerializeField] private SaveSystem saveSystem;

        [Header("연출 시간")]
#pragma warning disable 0414
        [SerializeField] private float plateShowTime = 1.8f;  // (사용 안 함) 예전 자동 서빙 대기 시간. 지금은 [서빙하기] 버튼
#pragma warning restore 0414
        [SerializeField] private float servedShowTime = 0.8f; // 서빙 결과를 조리 화면에서 잠깐 보여준 뒤 손님 반응으로

        /// <summary>지금 카운터에서 응대 중인 손님. 없으면 null (손님 노트용).</summary>
        public CustomerData CurrentGuest { get; private set; }
        public event System.Action<CustomerData> CurrentGuestChanged;

        private UiScreen current;
        public bool IsCooking => current == UiScreen.Cook;
        private int day = 1;
        private int gold;                            // 게임 세이브가 없을 때만 쓰는 레스토랑 코인 (테스트용)
        private GameWallet wallet;                   // 게임 공용 코인 (player.gold). 있으면 이쪽만 쓴다
        private IWarehouse warehouse;                // 창고: 게임 세이브 창고, 없으면 테스트 재고
        private bool isGameWarehouse;
        private KitchenTrays trays;                  // 주방 재료 트레이 (조리는 여기서 꺼낸다)
        private DaySession session;
        private DaySummary pendingSummary;
        private List<IngredientAmount> picked;
        private float cookStartTime;
        private Coroutine serveRoutine;
        private readonly List<IngredientData> ingredients = new List<IngredientData>();
        private readonly HashSet<RecipeData> discovered = new HashSet<RecipeData>();
        private RecipeFameTracker fame;              // 마을 인지도: 게임 세이브 recipeFame, 없으면 이번 실행에서만
        private bool isGameFame;
        private List<HeardDish> yesterdayDishes = new List<HeardDish>(); // 어제 소문 (레스토랑 세이브)
        private bool dayCommitted;                   // 오늘 정산을 인지도·소문에 반영했는지
        private GamePetRoster roster;                // 게임 세이브 펫 (없으면 임시 펫 목록)

        private void Start()
        {
            foreach (var r in recipes)
            {
                foreach (var a in r.Ingredients)
                {
                    if (a.Ingredient != null && !ingredients.Contains(a.Ingredient)) ingredients.Add(a.Ingredient);
                }
            }

            orderScreen.SetMenu(recipes);
            // 예전 씬에는 완성도 기준값이 저장돼 있지 않아 0으로 들어올 수 있다 → 기본값 사용
            if (rewardRules.tipQuality == 0 && rewardRules.downgradeBelow == 0)
            {
                rewardRules.tipQuality = RewardRules.Default.tipQuality;
                rewardRules.downgradeBelow = RewardRules.Default.downgradeBelow;
            }
            prepScreen.StartPressed += BeginBusiness;
            orderScreen.OkPressed += BeginCooking;
            cookScreen.IngredientsConfirmed += OnIngredientsConfirmed;
            cookScreen.PrepFinished += () => cookScreen.ShowStep(CookStep.Fire);
            cookScreen.FireFinished += OnFireFinished;
            cookScreen.RetryPressed += OnRetry;
            cookScreen.ServePressed += OnServePressed;
            settlementScreen.NextDayPressed += OnNextDay;
            settlementScreen.LobbyPressed += OnLobby;
            settlementScreen.SeedShopPressed += OnSeedShop;
            SetupPauseMenu();
            SetupAudio();
            OpenPetRoster();

            // 씬에 스케줄을 연결하지 않았으면 기본 스케줄(테스트 데이터 생성이 만드는 Resources 에셋)을 쓴다.
            if (daySchedule == null) daySchedule = Resources.Load<DayScheduleData>(DefaultSchedulePath);

            isGameWarehouse = useGameWarehouse && GameWarehouse.TryOpen(out warehouse);
            isGameFame = GameRecipeFame.TryOpen(out var fameStore);
            OpenWallet();
            fame = new RecipeFameTracker(isGameFame ? (IRecipeFameStore)fameStore : new InMemoryRecipeFameStore(), nameKnownSales);

            if (saveSystem == null)
            {
                SyncKitchenPets();
                ApplyTestStartDay();
                RefreshGold();
                ShowPrep();
                return;
            }
            prepScreen.gameObject.SetActive(false);
            saveSystem.Load(data =>
            {
                ApplySave(data);
                SyncKitchenPets(); // 저장된 배치를 게임 세이브에 맞춘다 (돌려보낸 펫 · 농장으로 간 펫은 빠짐)
                ApplyTestStartDay();
                RefreshGold();
                ShowPrep();
            });
        }

        // ---------- 저장 ----------

        /// <summary>Resources 아래 기본 스케줄 경로.</summary>
        public const string DefaultSchedulePath = "Restaurant/DaySchedule";

        private bool leaving;

        /// <summary>하루 정산 후 [다음 날]: 날짜를 넘기고 자동 저장.</summary>
        private void OnNextDay()
        {
            CommitDay();
            day++;
            if (saveSystem != null) saveSystem.Save(CaptureSave());
            ShowPrep();
        }

        /// <summary>하루 정산 후 [씨앗 상점]: [로비로]처럼 하루를 끝내고 저장한 뒤 로비의 씨앗 상점을 연다.</summary>
        private void OnSeedShop()
        {
            if (leaving) return;
            leaving = true;
            CommitDay();
            day++;
            if (saveSystem == null) { settlementScreen.GoToSeedShop(); return; }
            saveSystem.Save(CaptureSave(), _ => settlementScreen.GoToSeedShop());
        }

        /// <summary>하루 정산 후 [로비로]: [다음 날]처럼 하루를 끝내고 저장한 뒤 로비로 간다.</summary>
        private void OnLobby()
        {
            if (leaving) return;
            leaving = true;
            CommitDay();
            day++;
            if (saveSystem == null) { settlementScreen.GoToLobby(); return; }
            saveSystem.Save(CaptureSave(), _ => settlementScreen.GoToLobby());
        }

        /// <summary>
        /// 하루 정산 반영: 오늘 판매를 마을 인지도에 더하고(게임 세이브), 오늘 먹은 요리를 내일의 소문으로 넘긴다.
        /// [다음 날]·[로비로]에서 한 번만 부른다. 정산 화면에서 그냥 나가면 그날은 반영하지 않는다.
        /// </summary>
        private void CommitDay()
        {
            if (dayCommitted || session == null) return;
            dayCommitted = true;
            var records = (pendingSummary ?? session.GetSummary()).Records;
            roster?.CommitWorkExp();

            var result = fame.RecordDay(records);
            if (!result.Saved) Debug.LogWarning($"[Restaurant] 마을 인지도를 저장하지 못했어요: {GameRecipeFame.LastError}");
            var sold = new List<string>();
            foreach (var pair in result.Sales) sold.Add($"{pair.Key.DisplayName} +{pair.Value}({fame.GetSales(pair.Key)}/{fame.NameKnownSales})");
            if (sold.Count > 0) Debug.Log($"[Restaurant] {day}일차 판매 반영 · {string.Join(", ", sold)}");
            foreach (var r in result.NewlyKnown) Debug.Log($"[Restaurant] '{r.DisplayName}' 이름이 마을에 퍼졌어요! 내일부터 이름형 주문이 나와요.");

            yesterdayDishes = RumorBoard.FromRecords(records);
        }

        // ---------- 펫 (가챠 펫 연결) ----------

        private void OpenPetRoster()
        {
            if (!GamePetRoster.TryOpen(petDatabase, out roster))
            {
                Debug.Log(petDatabase == null
                    ? "[Restaurant] 가챠 펫 DB가 연결되지 않아 임시 펫 목록을 써요 (Tools > Farm > 레스토랑에 가챠 펫 DB 연결)"
                    : "[Restaurant] 게임 세이브가 없어 임시 펫 목록을 써요");
                return;
            }
            prepScreen.SetPets(roster.BuildPetInfos(specialtyAccuracy, refillBonus, cookingSpeedBonus));
            prepScreen.PlacementChanged += SyncKitchenPets;
        }

        /// <summary>주방에 배치된 펫을 게임 세이브 assignment("kitchen")에 저장한다 → 펫 관리 화면 '일하는 중'.</summary>
        private void SyncKitchenPets()
        {
            if (roster != null) roster.SyncKitchen(prepScreen.PlacedInstanceIds());
        }

        private void OnPetRefilled(int trayIndex)
        {
            roster?.RecordRefill(prepScreen.PetInfoAt(KitchenSlotKind.Tray, trayIndex)?.instanceId);
        }

        // ---------- 일시정지 ----------

        private PauseMenuView pauseMenu;

        /// <summary>상단 II 버튼 → 일시정지 메뉴 (계속하기 / 로비로 가기).</summary>
        private void SetupPauseMenu()
        {
            if (header == null || header.PauseButton == null) return;
            var canvas = header.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            pauseMenu = PauseMenuView.Ensure(canvas.rootCanvas.transform);
            pauseMenu.ResumePressed += pauseMenu.Close;
            pauseMenu.ResumePressed += () => audioPlayer?.SetPaused(false);
            pauseMenu.LobbyPressed += OnPauseLobby;
            header.PauseButton.onClick.AddListener(OnPausePressed);
        }

        private void OnPausePressed()
        {
            if (leaving || pauseMenu == null || pauseMenu.IsOpen) return;
            string message;
            switch (current)
            {
                case UiScreen.Prep:
                    message = "배치한 펫은 저장되고 로비로 돌아가요.";
                    break;
                case UiScreen.Settlement:
                    message = "오늘 정산을 저장하고 로비로 돌아가요.";
                    break;
                default:
                    message = "로비로 가면 남은 손님은 받지 않고\n지금까지 판 요리로 오늘을 정산해요.";
                    break;
            }
            pauseMenu.Open(message);
            audioPlayer?.SetPaused(true);
        }

        /// <summary>
        /// 일시정지 메뉴의 [로비로 가기].
        /// 영업 준비: 배치만 저장하고 로비로 (날짜는 그대로).
        /// 영업 중: 남은 손님을 받지 않고 지금까지 판 요리로 정산한 뒤, 정산 화면의 [로비로]와 똑같이 저장하고 로비로.
        /// </summary>
        private void OnPauseLobby()
        {
            if (leaving) return;
            pauseMenu.SetInteractable(false);

            if (current == UiScreen.Prep)
            {
                leaving = true;
                if (saveSystem == null) { settlementScreen.GoToLobby(); return; }
                saveSystem.Save(CaptureSave(), _ => settlementScreen.GoToLobby());
                return;
            }

            if (current != UiScreen.Settlement && session != null)
            {
                if (serveRoutine != null) StopCoroutine(serveRoutine);
                serveRoutine = null;
                session.EndDay(); // DayEnded → pendingSummary
                ReturnTraysToWarehouse();
            }
            OnLobby();
        }

        private void ApplyTestStartDay()
        {
            if (testStartDay <= 0) return;
            day = testStartDay;
            Debug.Log($"[Restaurant] 테스트 시작 일차: {day}일차부터 (라우터 testStartDay)");
        }

        private SaveData CaptureSave()
        {
            var data = new SaveData { day = day, gold = gold };
            foreach (var r in discovered) data.discoveredRecipeIds.Add(r.Id);
            data.petPlacements = prepScreen.GetPlacements();
            foreach (var h in yesterdayDishes)
            {
                if (h.Recipe != null) data.yesterdayDishes.Add(new RumorEntry(h.Recipe.Id, h.CustomerId, h.CustomerName));
            }
            return data;
        }

        private void ApplySave(SaveData data)
        {
            if (data == null) return; // 저장 없음 → 1일차부터
            day = data.day;
            gold = data.gold;
            discovered.Clear();
            foreach (var id in data.discoveredRecipeIds)
            {
                var recipe = recipes.Find(r => r != null && r.Id == id) ?? seasonalRecipes.Find(r => r != null && r.Id == id);
                if (recipe != null) discovered.Add(recipe);
            }
            prepScreen.ApplyPlacements(data.petPlacements);
            yesterdayDishes = new List<HeardDish>();
            foreach (var e in data.yesterdayDishes ?? new List<RumorEntry>())
            {
                var recipe = e != null ? recipes.Find(r => r != null && r.Id == e.recipeId) ?? seasonalRecipes.Find(r => r != null && r.Id == e.recipeId) : null;
                if (recipe != null) yesterdayDishes.Add(new HeardDish(e.customerId, e.customerName, recipe));
            }
        }

        private void Go(UiScreen next)
        {
            current = next;
            prepScreen.gameObject.SetActive(next == UiScreen.Prep);
            if (next != UiScreen.Order) orderScreen.Hide();
            if (next != UiScreen.Cook) cookScreen.Hide();
            if (next != UiScreen.Settlement) settlementScreen.Hide();
        }

        // ---------- 0. 영업 전 ----------

        private void ShowPrep()
        {
            Go(UiScreen.Prep);
            header.ShowPrep(day);
            prepScreen.Show();

            // 게임 세이브 창고가 없으면 테스트 재고로 매일 다시 채운다.
            if (!isGameWarehouse)
            {
                var stock = new InMemoryIngredientStock();
                foreach (var a in startingStock) stock.Add(a.Ingredient, a.Count);
                warehouse = stock;
            }
            PrepareMenu();
            var stockList = new List<IngredientData>(todayTrays);
            foreach (var item in ingredients)
                if (!stockList.Contains(item)) stockList.Add(item);
            WarehouseStockPanel.Show(prepScreen.transform, stockList, warehouse, todayTrays.Count, trayCapacity, isGameWarehouse);
        }

        /// <summary>열린 트레이 수만큼 재료를 앞에서부터 하나씩 배정한다.</summary>
        private int TrayCount() => Mathf.Min(prepScreen.OpenSlotCount(KitchenSlotKind.Tray), ingredients.Count);

        private void PrepareMenu()
        {
            todayMenu.Clear();
            todayMenu.AddRange(recipes);
            todayTrays.Clear();
            todayTrays.AddRange(ingredients.GetRange(0, TrayCount()));
            if (todayTrays.Count < 3)
            {
                var special = SeasonalMenu.Choose(seasonalRecipes, warehouse, day, todayTrays);
                if (special != null)
                {
                    todayTrays.Add(special.Ingredients[0].Ingredient);
                    todayMenu.Add(special);
                }
            }
            orderScreen.SetMenu(todayMenu);
        }

        private void BeginBusiness()
        {
            // 열린 트레이 수만큼 재료를 하나씩 배정하고, 영업 시작 때 한 번 채운다 (창고에서 빠진다).
            PrepareMenu();
            int trayCount = todayTrays.Count;
            trays = new KitchenTrays(warehouse, todayTrays, trayCapacity);
            for (int i = 0; i < trayCount; i++)
            {
                var helper = prepScreen.PetInfoAt(KitchenSlotKind.Tray, i);
                trays.SetPet(i, helper != null, helper?.refillAccuracy ?? 0);
            }
            trays.RefillAll();
            trays.PetRefilled += OnPetRefilled; // 영업 중 펫이 다시 채운 것만 '재료 채우기'로 센다

            pendingSummary = null;
            dayCommitted = false;
            // 랜덤: 영업마다 새로 뽑는다. 고정 시드를 켜면 (시드 + 일차)로 매번 같은 결과.
            var rng = useFixedSeed ? new System.Random(unchecked(fixedSeed * 397 + day)) : new System.Random();
            var plan = daySchedule != null ? daySchedule.GetPlan(day, rng) : null;
            ICustomerSource source = plan != null ? new DayPlanCustomerSource(plan) : new FixedCustomerSource(customers);
            // 이름형: 이름이 마을에 퍼진 요리만 (RecipeFameTracker). 소문형: 오늘 + 어제 먹은 요리.
            var raceRules = raceTabooSource as IRaceTaboo;
            var context = new OrderContext(plan != null ? plan.OrderTypePool : DayPlan.AllTypes,
                () => discovered.Count, feelingUnlockRecipeCount, fame.IsNameKnown, rng,
                taboo: (guest, item) => raceRules != null && raceRules.IsTaboo(guest, item),
                yesterdayDishes: yesterdayDishes);
            session = new DaySession(source, todayMenu, trays, rewardRules, context);
            LogDayStart(plan, source);
            session.DayEnded += s => pendingSummary = s;
            session.Begin(); // 첫 주문이 만들어진다
            if (session.IsFinished) { ShowSettlement(); return; }
            ShowOrder();
        }

        // ---------- A. 주문 ----------

        private void ShowOrder()
        {
            Go(UiScreen.Order);
            header.ShowBusiness(day, Clock(session.CustomerIndex), SatisfactionText());
            orderScreen.PresentOrder(session.CurrentOrder);
            SetCurrentGuest(session.CurrentCustomer);
        }

        private void SetCurrentGuest(CustomerData guest)
        {
            if (CurrentGuest == guest) return;
            CurrentGuest = guest;
            CurrentGuestChanged?.Invoke(guest);
        }

        // ---------- B. 조리 ----------

        private void BeginCooking()
        {
            Go(UiScreen.Cook);
            cookStartTime = Time.time;
            var panPet = prepScreen.PetInfoAt(KitchenSlotKind.Pan);
            cookScreen.Open(session.CurrentOrder, trays, panPet?.displayName, panPet != null && panPet.element == Element.Fire,
                panPet?.cookingAccuracy ?? 0, panPet?.cookingSpeedPercent ?? 0);
        }

        private void OnIngredientsConfirmed(List<IngredientAmount> amounts)
        {
            picked = amounts;
            // 국물 요리(수프·스튜)가 될 재료면 웍, 아니면 프라이팬
            var recipe = CookingJudge.FindRecipe(amounts, todayMenu);
            cookScreen.SetCookware(recipe != null && recipe.HasTags(DishTag.Soup));
            cookScreen.ShowStep(CookStep.Prep);
        }

        private void OnFireFinished()
        {
            var recipe = CookingJudge.FindRecipe(picked, todayMenu);
            bool isNew = recipe != null && discovered.Add(recipe);
            cookScreen.ShowPlate(recipe, Time.time - cookStartTime, isNew);
            // 서빙은 완성 화면의 [서빙하기] 버튼으로 (디자인 목업 v2)
        }

        private void OnServePressed()
        {
            if (serveRoutine != null) return;
            serveRoutine = StartCoroutine(AutoServe());
        }

        /// <summary>다시 조리: 이번 재료는 소모하고 재료 단계부터 다시.</summary>
        private void OnRetry()
        {
            if (serveRoutine != null) StopCoroutine(serveRoutine);
            serveRoutine = null;
            trays.TryConsume(picked);
            picked = null;
            cookScreen.ShowStep(CookStep.Ingredients);
        }

        private IEnumerator AutoServe()
        {
            yield return null;
            serveRoutine = null;

            var customer = session.CurrentCustomer;
            var status = session.Serve(picked, cookScreen.LastQuality, out var record);
            if (status != ServeStatus.Served)
            {
                // 그릇에는 트레이에 있는 만큼만 담겨서 보통은 오지 않는다.
                cookScreen.ShowServed("재료가 부족해요.");
                yield break;
            }

            EarnGold(record.Price + record.Tip);
            roster?.RecordCooking(prepScreen.PetInfoAt(KitchenSlotKind.Pan)?.instanceId);
            string headline = $"{ReactionText.GradeName(record.Grade)}!  +{record.Price + record.Tip}G";
            string line = ReactionText.Get(record.Grade, customer.Species);
            if (customer.Species == Species.Human) line = $"\"{line}\""; // 펫은 (행동 묘사) 그대로
            cookScreen.ShowServed(headline);

            yield return new WaitForSeconds(servedShowTime);

            // 카운터로 돌아와 손님 반응 → 퇴장 → 다음 손님 등장 (또는 정산)
            Go(UiScreen.Order);
            // 손님 반응 화면: 결과 카드 + [다음 손님]을 눌러야 퇴장 (그림이 없으면 예전처럼 자동)
            orderScreen.PlayResult(customer, record, line, () =>
            {
                SetCurrentGuest(null);
                if (session.IsFinished) ShowSettlement();
                else ShowOrder();
            });
        }

        /// <summary>상단 만족도 = 오늘 서빙한 요리의 평균 완성도. 아직 없으면 --%.</summary>
        private string SatisfactionText()
        {
            int avg = session != null ? session.GetSummary().AverageQuality : -1;
            return avg >= 0 ? $"{avg}%" : "--%";
        }

        // ---------- 정산 ----------

        private void ShowSettlement()
        {
            ReturnTraysToWarehouse();
            Go(UiScreen.Settlement);
            var summary = pendingSummary ?? session.GetSummary();
            settlementScreen.Show(day, summary);
            ShowRumor(summary);
        }

        /// <summary>
        /// 정산 '마을 소문' 칸: 오늘 가장 많이 판 요리 중 아직 이름이 안 퍼진 요리의 소문 진행(누적 판매 / 필요 판매).
        /// 오늘 판매는 [다음 날]에서 반영되므로 여기서는 미리 더해서 보여 준다. 다 퍼진 요리만 팔았으면 그 요리를 '퍼졌어요'로.
        /// </summary>
        private void ShowRumor(DaySummary summary)
        {
            if (fame == null) { settlementScreen.SetRumor(null, 0, 0, false); return; }
            var today = new Dictionary<RecipeData, int>();
            foreach (var r in summary.Records)
            {
                if (r.Recipe == null) continue;
                today.TryGetValue(r.Recipe, out var n);
                today[r.Recipe] = n + 1;
            }
            RecipeData pick = null, knownPick = null;
            int best = -1;
            foreach (var pair in today)
            {
                if (fame.IsNameKnown(pair.Key)) { if (knownPick == null) knownPick = pair.Key; continue; }
                if (pair.Value > best) { best = pair.Value; pick = pair.Key; }
            }
            if (pick != null)
            {
                int sales = fame.GetSales(pick) + today[pick];
                settlementScreen.SetRumor(pick, sales, fame.NameKnownSales, sales >= fame.NameKnownSales);
            }
            else settlementScreen.SetRumor(knownPick, 0, 0, knownPick != null);
        }

        private void LogDayStart(DayPlan plan, ICustomerSource source)
        {
            var names = new List<string>();
            foreach (var c in source.GetCustomersForToday()) if (c != null) names.Add(c.DisplayName);
            string pool = plan != null ? string.Join(", ", plan.OrderTypePool) : "전체";
            string repeat = plan != null && plan.SourceDay != day ? $"({plan.SourceDay}일차 설정 반복) " : string.Empty;
            string seed = useFixedSeed ? $"고정 시드 {fixedSeed}" : "랜덤";
            var known = new List<string>();
            foreach (var r in recipes) if (fame.IsNameKnown(r)) known.Add(r.DisplayName);
            var heard = new List<string>();
            foreach (var h in yesterdayDishes) heard.Add($"{h.CustomerName}:{h.Recipe.DisplayName}");
            Debug.Log($"[Restaurant] {day}일차 {repeat}· 스케줄 {(plan != null ? "연결됨" : "없음(기본 손님 목록)")} · {seed} · " +
                      $"손님: {string.Join(", ", names)} · 주문 유형 풀: {pool} · 창고: {(isGameWarehouse ? "게임 세이브" : "테스트 재고")}");
            Debug.Log($"[Restaurant] 마을 인지도({(isGameFame ? "게임 세이브" : "이번 실행만")}) · 이름 퍼진 요리: " +
                      $"{(known.Count > 0 ? string.Join(", ", known) : "없음")} · 어제 소문: {(heard.Count > 0 ? string.Join(", ", heard) : "없음")}");
        }

        /// <summary>트레이에 남은 재료를 창고에 돌려놓는다 (영업 종료·씬 나가기·앱 종료).</summary>
        private void ReturnTraysToWarehouse()
        {
            if (trays == null) return;
            trays.ReturnAll();
            trays = null;
        }

        private void OnDestroy()
        {
            ReturnTraysToWarehouse();
            wallet?.Dispose();
            wallet = null;
        }

        // ----- 코인 -----

        /// <summary>
        /// 게임 공용 코인을 연다. 농장·씨앗 상점·로비와 같은 player.gold를 쓴다.
        /// 게임 세이브가 없으면(레스토랑 씬만 바로 실행 등) 레스토랑 세이브의 코인으로 대신한다.
        /// </summary>
        private void OpenWallet()
        {
            if (!GameWallet.TryOpen(out wallet)) return;
            wallet.GoldChanged += header.SetGold; // 테스트 골드 메뉴 등 다른 곳에서 바뀌어도 바로 반영
        }

        private void RefreshGold() => header.SetGold(wallet != null ? wallet.Gold : gold);

        private void EarnGold(int amount)
        {
            if (wallet != null)
            {
                if (!wallet.Add(amount)) Debug.LogWarning($"[Restaurant] 코인을 저장하지 못했어요: {wallet.LastError}");
            }
            else
            {
                gold += amount;
            }
            RefreshGold();
        }

        // ----- 소리 -----

        private RestaurantAudio audioPlayer;

        /// <summary>배경음 시작 + 칼질·볶기 소리 연결. 씬에 AudioSource를 따로 두지 않는다.</summary>
        private void SetupAudio()
        {
            audioPlayer = RestaurantAudio.Create(transform);
            if (audioPlayer == null) return;
            cookScreen.BoardTapped += audioPlayer.PlayChop;
        }

        private void Update()
        {
            if (audioPlayer != null) audioPlayer.SetStirring(cookScreen.IsStirring);
        }

        private void OnApplicationQuit() => ReturnTraysToWarehouse();

        /// <summary>임시 시계: 오전 11시부터 손님 한 명당 20분.</summary>
        private static string Clock(int customerIndex)
        {
            int minutes = 11 * 60 + customerIndex * 20;
            int h = minutes / 60, m = minutes % 60;
            string ampm = h < 12 ? "오전" : "오후";
            int h12 = h > 12 ? h - 12 : h;
            return $"{ampm} {h12}:{m:00}";
        }
    }
}
