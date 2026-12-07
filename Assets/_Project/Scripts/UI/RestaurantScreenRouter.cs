using System.Collections;
using System.Collections.Generic;
using Farm.Data;
using Farm.Restaurant;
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
        [SerializeField] private List<CustomerData> customers = new List<CustomerData>();
        [SerializeField] private List<IngredientAmount> startingStock = new List<IngredientAmount>();
        [SerializeField] private RewardRules rewardRules = RewardRules.Default;

        [Header("화면")]
        [SerializeField] private HeaderBarView header;
        [SerializeField] private PrepScreenView prepScreen;
        [SerializeField] private OrderScreenView orderScreen;
        [SerializeField] private CookScreenView cookScreen;
        [SerializeField] private SettlementScreenView settlementScreen;

        [Header("연출 시간")]
        [SerializeField] private float plateShowTime = 1.8f;  // 완성 화면을 보여준 뒤 자동 서빙
        [SerializeField] private float reactionTime = 1.6f;   // 서빙 후 반응을 보여준 뒤 다음 손님

        private UiScreen current;
        public bool IsCooking => current == UiScreen.Cook;
        private int day = 1;
        private int gold;
        private InMemoryIngredientStock stock;
        private DaySession session;
        private DaySummary pendingSummary;
        private List<IngredientAmount> picked;
        private float cookStartTime;
        private string lastReaction = string.Empty;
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

            stock = new InMemoryIngredientStock();
            foreach (var a in startingStock) stock.Add(a.Ingredient, a.Count);

            prepScreen.StartPressed += BeginBusiness;
            orderScreen.OkPressed += BeginCooking;
            cookScreen.IngredientsConfirmed += OnIngredientsConfirmed;
            cookScreen.PrepFinished += () => cookScreen.ShowStep(CookStep.Fire);
            cookScreen.FireFinished += OnFireFinished;
            cookScreen.RetryPressed += OnRetry;
            settlementScreen.NextDayPressed += () => { day++; ShowPrep(); };

            header.SetGold(gold);
            ShowPrep();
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
        }

        private void BeginBusiness()
        {
            // 창고 연동 전까지는 매일 시작 재고로 다시 채운다.
            stock = new InMemoryIngredientStock();
            foreach (var a in startingStock) stock.Add(a.Ingredient, a.Count);

            pendingSummary = null;
            lastReaction = string.Empty;
            session = new DaySession(new FixedCustomerSource(customers), recipes, stock, rewardRules);
            session.DayEnded += s => pendingSummary = s;
            session.Begin(); // 첫 주문이 만들어진다
            if (session.IsFinished) { ShowSettlement(); return; }
            ShowOrder();
        }

        // ---------- A. 주문 ----------

        private void ShowOrder()
        {
            Go(UiScreen.Order);
            header.ShowBusiness(day, Clock(session.CustomerIndex), "--%");
            orderScreen.Show(session.CurrentOrder, lastReaction);
        }

        // ---------- B. 조리 ----------

        private void BeginCooking()
        {
            Go(UiScreen.Cook);
            cookStartTime = Time.time;
            cookScreen.Open(session.CurrentOrder, ingredients, recipes, stock,
                prepScreen.PetAt(KitchenSlotKind.Tray),
                prepScreen.PetAt(KitchenSlotKind.Board),
                prepScreen.PetAt(KitchenSlotKind.Pan));
        }

        private void OnIngredientsConfirmed(List<IngredientAmount> amounts)
        {
            picked = amounts;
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
            stock.TryConsume(picked);
            picked = null;
            cookScreen.ShowStep(CookStep.Ingredients);
        }

        private IEnumerator AutoServe()
        {
            yield return new WaitForSeconds(plateShowTime);
            serveRoutine = null;

            var customer = session.CurrentCustomer;
            var status = session.Serve(picked, out var record);
            if (status != ServeStatus.Served)
            {
                // 트레이가 재고만큼만 담게 해서 보통은 오지 않는다.
                cookScreen.ShowServed("재료가 부족해요.");
                yield break;
            }

            gold += record.Price + record.Tip;
            header.SetGold(gold);
            lastReaction = $"{customer.DisplayName}: {ReactionText.Get(record.Grade, customer.Species)}";
            cookScreen.ShowServed($"{ReactionText.GradeName(record.Grade)}!  +{record.Price + record.Tip}G\n" +
                                  ReactionText.Get(record.Grade, customer.Species));

            yield return new WaitForSeconds(reactionTime);
            if (session.IsFinished) ShowSettlement();
            else ShowOrder();
        }

        // ---------- 정산 ----------

        private void ShowSettlement()
        {
            Go(UiScreen.Settlement);
            settlementScreen.Show(day, pendingSummary ?? session.GetSummary());
        }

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
