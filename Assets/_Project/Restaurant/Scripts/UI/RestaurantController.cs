using System;
using System.Collections.Generic;
using System.Text;
using Farm.Data;
using Farm.Restaurant;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// M2 테스트용 최소 화면: 주문 말풍선 → 재료 담기 → 조리(자동 서빙) → 반응 → 정산 패널.
    /// 로직은 DaySession이 하고, 여기서는 화면 갱신과 버튼 연결만 한다.
    /// </summary>
    public class RestaurantController : MonoBehaviour
    {
        [Header("데이터")]
        [SerializeField] private List<RecipeData> recipes = new List<RecipeData>();
        [SerializeField] private List<CustomerData> customers = new List<CustomerData>();
        [SerializeField] private List<IngredientAmount> startingStock = new List<IngredientAmount>();
        [SerializeField] private RewardRules rewardRules = RewardRules.Default;

        [Header("주문")]
        [SerializeField] private TMP_Text customerNameText;
        [SerializeField] private TMP_Text orderText;
        [SerializeField] private TMP_Text progressText;

        [Header("조리")]
        [SerializeField] private Transform ingredientButtonRoot;
        [SerializeField] private Button ingredientButtonTemplate;
        [SerializeField] private TMP_Text pickedText;
        [SerializeField] private TMP_Text stockText;
        [SerializeField] private Button cookButton;
        [SerializeField] private Button clearButton;
        [SerializeField] private Button endDayButton;
        [SerializeField] private TMP_Text resultText;

        [Header("정산")]
        [SerializeField] private GameObject settlementPanel;
        [SerializeField] private TMP_Text settlementText;
        [SerializeField] private Button restartButton;

        private InMemoryIngredientStock stock;
        private DaySession session;
        private readonly List<IngredientAmount> picked = new List<IngredientAmount>();
        private readonly List<IngredientData> ingredients = new List<IngredientData>();

        private void Start()
        {
            CollectIngredients();
            BuildIngredientButtons();
            cookButton.onClick.AddListener(OnCook);
            clearButton.onClick.AddListener(ClearPicked);
            endDayButton.onClick.AddListener(() => session.EndDay());
            restartButton.onClick.AddListener(StartDay);
            StartDay();
        }

        private void StartDay()
        {
            stock = new InMemoryIngredientStock();
            foreach (var a in startingStock) stock.Add(a.Ingredient, a.Count);

            session = new DaySession(new FixedCustomerSource(customers), recipes, stock, rewardRules);
            session.OrderPlaced += ShowOrder;
            session.DayEnded += ShowSettlement;

            settlementPanel.SetActive(false);
            resultText.text = string.Empty;
            ClearPicked();
            session.Begin();
        }

        // ---------- 주문 받기 ----------

        private void ShowOrder(Order order)
        {
            customerNameText.text = $"{order.Customer.DisplayName} ({TypeName(order.Type)})";
            orderText.text = order.IsPicture ? PictureText(order) : $"\"{order.DisplayText}\"";
            progressText.text = $"손님 {session.CustomerIndex + 1} / {session.CustomerCount}";
        }

        /// <summary>그림형 주문. 아이콘 스프라이트가 생기기 전까지 [그림] 텍스트로 대신한다.</summary>
        private static string PictureText(Order order)
        {
            var parts = new List<string>();
            if (order.WantedIngredient != null) parts.Add($"[{order.WantedIngredient.DisplayName} 그림]");
            if ((order.WantedTags & DishTag.Warm) != 0) parts.Add("[따뜻한 것 그림]");
            if ((order.WantedTags & DishTag.Red) != 0) parts.Add("[빨간 것 그림]");
            if ((order.WantedTags & DishTag.Soup) != 0) parts.Add("[국물 그림]");
            if (order.WantedTags == DishTag.None) parts.Add("[♥]");
            return string.Join(" + ", parts);
        }

        // ---------- 조리하기 ----------

        private void CollectIngredients()
        {
            foreach (var r in recipes)
            {
                foreach (var a in r.Ingredients)
                {
                    if (a.Ingredient != null && !ingredients.Contains(a.Ingredient)) ingredients.Add(a.Ingredient);
                }
            }
        }

        private void BuildIngredientButtons()
        {
            ingredientButtonTemplate.gameObject.SetActive(false);
            foreach (var ing in ingredients)
            {
                var button = Instantiate(ingredientButtonTemplate, ingredientButtonRoot);
                button.gameObject.SetActive(true);
                button.GetComponentInChildren<TMP_Text>().text = $"{ing.DisplayName} +1";
                var captured = ing;
                button.onClick.AddListener(() => AddPicked(captured));
            }
        }

        private void AddPicked(IngredientData ingredient)
        {
            int already = 0;
            foreach (var a in picked) if (a.Ingredient == ingredient) already += a.Count;
            if (already >= stock.GetCount(ingredient))
            {
                resultText.text = $"창고에 {ingredient.DisplayName}이(가) 부족해요.";
                return;
            }
            picked.Add(new IngredientAmount(ingredient, 1));
            RefreshCookingTexts();
        }

        private void ClearPicked()
        {
            picked.Clear();
            RefreshCookingTexts();
        }

        private void RefreshCookingTexts()
        {
            var counts = new Dictionary<IngredientData, int>();
            foreach (var a in picked)
            {
                counts.TryGetValue(a.Ingredient, out var n);
                counts[a.Ingredient] = n + a.Count;
            }
            var sb = new StringBuilder("담은 재료: ");
            if (counts.Count == 0) sb.Append("없음");
            foreach (var pair in counts) sb.Append($"{pair.Key.DisplayName} ×{pair.Value}  ");

            var preview = CookingJudge.FindRecipe(picked, recipes);
            sb.Append(preview != null ? $"→ {preview.DisplayName}" : (picked.Count > 0 ? "→ ???" : string.Empty));
            pickedText.text = sb.ToString();

            if (stock == null) return;
            var st = new StringBuilder("창고: ");
            foreach (var ing in ingredients) st.Append($"{ing.DisplayName} {stock.GetCount(ing)}  ");
            stockText.text = st.ToString();

            cookButton.interactable = picked.Count > 0;
        }

        private void OnCook()
        {
            var customer = session.CurrentCustomer;
            var status = session.Serve(picked, out var record);
            if (status == ServeStatus.NotEnoughIngredients)
            {
                resultText.text = "재료가 부족해요.";
                return;
            }
            if (status != ServeStatus.Served) return;

            var dish = record.Recipe != null ? record.Recipe.DisplayName : "정체불명의 요리";
            resultText.text =
                $"{customer.DisplayName}에게 {dish} 서빙 → {ReactionText.GradeName(record.Grade)}\n" +
                $"{ReactionText.Get(record.Grade, customer.Species)}\n" +
                $"+{record.Price}G" + (record.Tip > 0 ? $" (팁 +{record.Tip}G)" : string.Empty);
            ClearPicked();
        }

        // ---------- 정산 ----------

        private void ShowSettlement(DaySummary summary)
        {
            var sb = new StringBuilder();
            sb.AppendLine("오늘의 정산");
            sb.AppendLine();
            foreach (var r in summary.Records)
            {
                var dish = r.Recipe != null ? r.Recipe.DisplayName : "정체불명의 요리";
                sb.AppendLine($"{r.Customer.DisplayName} · {dish} · {ReactionText.GradeName(r.Grade)} · {r.Price + r.Tip}G");
            }
            sb.AppendLine();
            sb.AppendLine($"완벽 {summary.CountOf(JudgeGrade.Perfect)} / 괜찮음 {summary.CountOf(JudgeGrade.Okay)} / " +
                          $"실패 {summary.CountOf(JudgeGrade.Fail)} / 싫어함 {summary.CountOf(JudgeGrade.Disliked)}");
            sb.AppendLine($"매출 {summary.Sales}G + 팁 {summary.Tips}G = 총 {summary.Total}G");
            settlementText.text = sb.ToString();
            settlementPanel.SetActive(true);
        }

        private static string TypeName(OrderType type)
        {
            switch (type)
            {
                case OrderType.Ingredient: return "재료형";
                case OrderType.Picture: return "그림형";
                case OrderType.Feeling: return "느낌형";
                case OrderType.Rumor: return "소문형";
                case OrderType.Name: return "이름형";
                default: return type.ToString();
            }
        }
    }
}
