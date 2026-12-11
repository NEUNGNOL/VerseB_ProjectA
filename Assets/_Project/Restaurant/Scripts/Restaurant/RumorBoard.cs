using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>
    /// 소문으로 들은 요리 하나: 누가(손님) 무엇을(요리) 맛있게 먹었는지.
    /// 어제 것은 레스토랑 세이브에서 불러오므로 손님은 id·이름만 있을 수 있다.
    /// </summary>
    public class HeardDish
    {
        public string CustomerId { get; }
        public string CustomerName { get; }
        public RecipeData Recipe { get; }

        public HeardDish(string customerId, string customerName, RecipeData recipe)
        {
            CustomerId = customerId ?? string.Empty;
            CustomerName = customerName ?? string.Empty;
            Recipe = recipe;
        }

        public bool IsFrom(CustomerData customer) =>
            customer != null && !string.IsNullOrEmpty(CustomerId) && customer.Id == CustomerId;
    }

    /// <summary>
    /// 소문형 주문의 출처 (시스템 디자인 1-3: 다른 손님이 먹어 본 요리).
    /// 오늘 먹은 요리 + 어제 먹은 요리까지 들을 수 있다. '완벽'·'괜찮음'으로 먹은 요리만 소문이 난다.
    /// 자기가 먹은 요리는 소문이 아니라서 뺀다.
    /// </summary>
    public static class RumorBoard
    {
        public static bool Spreads(JudgeGrade grade) => grade == JudgeGrade.Perfect || grade == JudgeGrade.Okay;

        /// <summary>하루 서빙 기록 → 다음 날 들을 수 있는 소문 목록 (먹은 순서대로).</summary>
        public static List<HeardDish> FromRecords(IEnumerable<ServiceRecord> records)
        {
            var list = new List<HeardDish>();
            if (records == null) return list;
            foreach (var r in records)
            {
                if (r == null || r.Recipe == null || r.Customer == null || !Spreads(r.Grade)) continue;
                list.Add(new HeardDish(r.Customer.Id, r.Customer.DisplayName, r.Recipe));
            }
            return list;
        }

        /// <summary>
        /// 이 손님이 들은 소문 중 원하는 재료가 든 가장 최근 요리. 오늘 것을 먼저, 없으면 어제 것을 본다.
        /// wanted가 null이면 재료 상관없이 가장 최근 것.
        /// </summary>
        public static HeardDish Find(CustomerData customer, IngredientData wanted,
            IReadOnlyList<ServiceRecord> today, IReadOnlyList<HeardDish> yesterday)
        {
            if (today != null)
            {
                for (int i = today.Count - 1; i >= 0; i--)
                {
                    var r = today[i];
                    if (r == null || r.Customer == null || r.Recipe == null) continue;
                    if (r.Customer == customer || !Spreads(r.Grade)) continue;
                    if (customer != null && r.Customer.Id == customer.Id) continue;
                    if (wanted == null || r.Recipe.Contains(wanted))
                        return new HeardDish(r.Customer.Id, r.Customer.DisplayName, r.Recipe);
                }
            }
            if (yesterday != null)
            {
                for (int i = yesterday.Count - 1; i >= 0; i--)
                {
                    var h = yesterday[i];
                    if (h == null || h.Recipe == null || h.IsFrom(customer)) continue;
                    if (wanted == null || h.Recipe.Contains(wanted)) return h;
                }
            }
            return null;
        }
    }
}
