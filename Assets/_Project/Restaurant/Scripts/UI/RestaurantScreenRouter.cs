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

        [Header("데이터")]
        [SerializeField] private List<RecipeData> recipes = new List<RecipeData>();
        [Tooltip("일차별 손님 · 주문 유형 풀. 비워 두면 아래 손님 목록이 매일 오고 모든 주문 유형이 열린다")]
        [SerializeField] private DayScheduleData daySchedule;
        [SerializeField] private List<CustomerData> customers = new List<CustomerData>();
        [Tooltip("느낌형 주문이 열리는 발견 요리 수 (시스템 디자인 1-3 '요리 수가 늘어난 뒤'. 기획 확정 전 임시값)")]
        [SerializeField, Min(0)] private int feelingUnlockRecipeCount = 3;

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

        [Header("저장 (비워 두면 저장 안 함)")]
        [SerializeField] private SaveSystem saveSystem;

        [Header("연출 시간")]
        [SerializeField] private float plateShowTime = 1.8f;  // 완성 화면을 보여준 뒤 자동 서빙
        [SerializeField] private float servedShowTime = 0.8f; // 서빙 결과를 조리 화면에서 잠깐 보여준 뒤 손님 반응으로

        private UiScreen current;
        public bool IsCooking => current == UiScreen.Cook;
        private int day = 1;
        private int gold;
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
            settlementScreen.NextDayPressed += OnNextDay;
            settlementScreen.LobbyPressed += OnLobby;

            // 씬에 스케줄을 연결하지 않았으면 기본 스케줄(테스트 데이터 생성이 만드는 Resources 에셋)을 쓴다.
            if (daySchedule == null) daySchedule = Resources.Load<DayScheduleData>(DefaultSchedulePath);

            isGameWarehouse = useGameWarehouse && GameWarehouse.TryOpen(out warehouse);

            if (saveSystem == null)
            {
                ApplyTestStartDay();
                header.SetGold(gold);
                ShowPrep();
                return;
            }
            prepScreen.gameObject.SetActive(false);
            saveSystem.Load(data =>
            {
                ApplySave(data);
                ApplyTestStartDay();
                header.SetGold(gold);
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
            day++;
            if (saveSystem != null) saveSystem.Save(CaptureSave());
            ShowPrep();
        }

        /// <summary>하루 정산 후 [로비로]: [다음 날]처럼 하루를 끝내고 저장한 뒤 로비로 간다.</summary>
        private void OnLobby()
        {
            if (leaving) return;
            leaving = true;
            day++;
            if (saveSystem == null) { settlementScreen.GoToLobby(); return; }
            saveSystem.Save(CaptureSave(), _ => settlementScreen.GoToLobby());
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
                var recipe = recipes.Find(r => r != null && r.Id == id);
                if (recipe != null) discovered.Add(recipe);
            }
            prepScreen.ApplyPlacements(data.petPlacements);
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
            WarehouseStockPanel.Show(prepScreen.transform, ingredients, warehouse, TrayCount(), trayCapacity, isGameWarehouse);
        }

        /// <summary>열린 트레이 수만큼 재료를 앞에서부터 하나씩 배정한다.</summary>
        private int TrayCount() => Mathf.Min(prepScreen.OpenSlotCount(KitchenSlotKind.Tray), ingredients.Count);

        private void BeginBusiness()
        {
            // 열린 트레이 수만큼 재료를 하나씩 배정하고, 영업 시작 때 한 번 채운다 (창고에서 빠진다).
            int trayCount = TrayCount();
            trays = new KitchenTrays(warehouse, ingredients.GetRange(0, trayCount), trayCapacity);
            for (int i = 0; i < trayCount; i++)
            {
                trays.SetPet(i, prepScreen.PetAt(KitchenSlotKind.Tray, i) != null);
            }
            trays.RefillAll();

            pendingSummary = null;
            // 랜덤: 영업마다 새로 뽑는다. 고정 시드를 켜면 (시드 + 일차)로 매번 같은 결과.
            var rng = useFixedSeed ? new System.Random(unchecked(fixedSeed * 397 + day)) : new System.Random();
            var plan = daySchedule != null ? daySchedule.GetPlan(day, rng) : null;
            ICustomerSource source = plan != null ? new DayPlanCustomerSource(plan) : new FixedCustomerSource(customers);
            // 이름형은 마을 인지도(RecipeFame.nameKnown)가 생기기 전까지 열리지 않는다.
            // 종족 금기(taboo)는 종족 데이터가 생기면 연결한다.
            var context = new OrderContext(plan != null ? plan.OrderTypePool : DayPlan.AllTypes,
                () => discovered.Count, feelingUnlockRecipeCount, _ => false, rng);
            session = new DaySession(source, recipes, trays, rewardRules, context);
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
        }

        // ---------- B. 조리 ----------

        private void BeginCooking()
        {
            Go(UiScreen.Cook);
            cookStartTime = Time.time;
            cookScreen.Open(session.CurrentOrder, trays, prepScreen.PetAt(KitchenSlotKind.Pan));
        }

        private void OnIngredientsConfirmed(List<IngredientAmount> amounts)
        {
            picked = amounts;
            // 국물 요리(수프·스튜)가 될 재료면 웍, 아니면 프라이팬
            var recipe = CookingJudge.FindRecipe(amounts, recipes);
            cookScreen.SetCookware(recipe != null && recipe.HasTags(DishTag.Soup));
            cookScreen.ShowStep(CookStep.Prep);
        }

        private void OnFireFinished()
        {
            var recipe = CookingJudge.FindRecipe(picked, recipes);
            bool isNew = recipe != null && discovered.Add(recipe);
            cookScreen.ShowPlate(recipe, Time.time - cookStartTime, isNew);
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
            yield return new WaitForSeconds(plateShowTime);
            serveRoutine = null;

            var customer = session.CurrentCustomer;
            var status = session.Serve(picked, cookScreen.LastQuality, out var record);
            if (status != ServeStatus.Served)
            {
                // 그릇에는 트레이에 있는 만큼만 담겨서 보통은 오지 않는다.
                cookScreen.ShowServed("재료가 부족해요.");
                yield break;
            }

            gold += record.Price + record.Tip;
            header.SetGold(gold);
            string headline = $"{ReactionText.GradeName(record.Grade)}!  +{record.Price + record.Tip}G";
            string line = ReactionText.Get(record.Grade, customer.Species);
            if (customer.Species == Species.Human) line = $"\"{line}\""; // 펫은 (행동 묘사) 그대로
            cookScreen.ShowServed(headline);

            yield return new WaitForSeconds(servedShowTime);

            // 카운터로 돌아와 손님 반응 → 퇴장 → 다음 손님 등장 (또는 정산)
            Go(UiScreen.Order);
            orderScreen.PlayReaction(customer, record.Grade, headline, line, () =>
            {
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
            settlementScreen.Show(day, pendingSummary ?? session.GetSummary());
        }

        private void LogDayStart(DayPlan plan, ICustomerSource source)
        {
            var names = new List<string>();
            foreach (var c in source.GetCustomersForToday()) if (c != null) names.Add(c.DisplayName);
            string pool = plan != null ? string.Join(", ", plan.OrderTypePool) : "전체";
            string repeat = plan != null && plan.SourceDay != day ? $"({plan.SourceDay}일차 설정 반복) " : string.Empty;
            string seed = useFixedSeed ? $"고정 시드 {fixedSeed}" : "랜덤";
            Debug.Log($"[Restaurant] {day}일차 {repeat}· 스케줄 {(plan != null ? "연결됨" : "없음(기본 손님 목록)")} · {seed} · " +
                      $"손님: {string.Join(", ", names)} · 주문 유형 풀: {pool} · 창고: {(isGameWarehouse ? "게임 세이브" : "테스트 재고")}");
        }

        /// <summary>트레이에 남은 재료를 창고에 돌려놓는다 (영업 종료·씬 나가기·앱 종료).</summary>
        private void ReturnTraysToWarehouse()
        {
            if (trays == null) return;
            trays.ReturnAll();
            trays = null;
        }

        private void OnDestroy() => ReturnTraysToWarehouse();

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
