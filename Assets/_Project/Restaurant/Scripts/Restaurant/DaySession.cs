using System;
using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>서빙 한 번의 기록. 정산 화면과 소문형 주문에 쓴다.</summary>
    public class ServiceRecord
    {
        public CustomerData Customer { get; }
        public Order Order { get; }
        public RecipeData Recipe { get; }
        public JudgeGrade Grade { get; }
        public int Price { get; }
        public int Tip { get; }
        public int Quality { get; }

        public ServiceRecord(CustomerData customer, Order order, JudgeResult result)
        {
            Customer = customer;
            Order = order;
            Recipe = result.Recipe;
            Grade = result.Grade;
            Price = result.Price;
            Tip = result.Tip;
            Quality = result.Quality;
        }
    }

    public class DaySummary
    {
        public IReadOnlyList<ServiceRecord> Records { get; }
        public int Sales { get; }
        public int Tips { get; }
        public int Total => Sales + Tips;
        /// <summary>평균 완성도(%). 받은 손님이 없으면 -1.</summary>
        public int AverageQuality { get; }

        public DaySummary(IReadOnlyList<ServiceRecord> records)
        {
            Records = records;
            int qualitySum = 0;
            foreach (var r in records)
            {
                Sales += r.Price;
                Tips += r.Tip;
                qualitySum += r.Quality;
            }
            AverageQuality = records.Count > 0
                ? (int)Math.Round(qualitySum / (double)records.Count, MidpointRounding.AwayFromZero)
                : -1;
        }

        public int CountOf(JudgeGrade grade)
        {
            int n = 0;
            foreach (var r in Records) if (r.Grade == grade) n++;
            return n;
        }
    }

    public enum ServeStatus
    {
        Served,
        NotEnoughIngredients,
        NoCustomer
    }

    /// <summary>
    /// 하루 영업 (노션 1-1 영업 → 정산). 손님을 순서대로 받고, 서빙마다 재고를 빼고 판정·기록한다.
    /// UI와 분리돼 있어 EditMode 테스트로 돌릴 수 있다.
    /// </summary>
    public class DaySession
    {
        private readonly IReadOnlyList<CustomerData> customers;
        private readonly IReadOnlyList<RecipeData> recipes;
        private readonly IIngredientStock stock;
        private readonly RewardRules rules;
        private readonly IOrderContext orderContext;
        private readonly List<ServiceRecord> records = new List<ServiceRecord>();
        private int index = -1;

        public event Action<Order> OrderPlaced;
        public event Action<ServiceRecord> Served;
        public event Action<DaySummary> DayEnded;

        public Order CurrentOrder { get; private set; }
        public CustomerData CurrentCustomer => CurrentOrder?.Customer;
        public IReadOnlyList<ServiceRecord> Records => records;
        public bool IsFinished { get; private set; }
        public int CustomerCount => customers.Count;
        public int CustomerIndex => index;

        public DaySession(ICustomerSource source, IReadOnlyList<RecipeData> recipes,
            IIngredientStock stock, RewardRules rules)
            : this(source, recipes, stock, rules, OrderContext.Unrestricted)
        {
        }

        /// <summary>orderContext: 오늘 주문 유형 풀 · 발견 요리 수 등 (주문 유형 등장 조건).</summary>
        public DaySession(ICustomerSource source, IReadOnlyList<RecipeData> recipes,
            IIngredientStock stock, RewardRules rules, IOrderContext orderContext)
        {
            this.orderContext = orderContext ?? OrderContext.Unrestricted;
            customers = source.GetCustomersForToday();
            this.recipes = recipes;
            this.stock = stock;
            this.rules = rules;
        }

        /// <summary>영업 시작. 첫 손님 주문을 띄운다.</summary>
        public void Begin()
        {
            index = -1;
            records.Clear();
            IsFinished = false;
            NextCustomer();
        }

        /// <summary>담은 재료로 조리 → 자동 서빙 → 평가 → 다음 손님.</summary>
        public ServeStatus Serve(IReadOnlyList<IngredientAmount> picked, out ServiceRecord record) =>
            Serve(picked, CookingJudge.FullQuality, out record);

        /// <summary>완성도(0~100%)를 함께 넘겨 판정한다.</summary>
        public ServeStatus Serve(IReadOnlyList<IngredientAmount> picked, int quality, out ServiceRecord record)
        {
            record = null;
            if (CurrentOrder == null) return ServeStatus.NoCustomer;
            if (!stock.TryConsume(picked)) return ServeStatus.NotEnoughIngredients;

            var result = CookingJudge.Judge(CurrentOrder, picked, recipes, rules, quality, orderContext);
            record = new ServiceRecord(CurrentCustomer, CurrentOrder, result);
            records.Add(record);
            Served?.Invoke(record);
            NextCustomer();
            return ServeStatus.Served;
        }

        /// <summary>남은 손님을 받지 않고 영업을 끝낸다.</summary>
        public void EndDay()
        {
            if (IsFinished) return;
            IsFinished = true;
            CurrentOrder = null;
            DayEnded?.Invoke(new DaySummary(records.ToArray()));
        }

        public DaySummary GetSummary() => new DaySummary(records.ToArray());

        private void NextCustomer()
        {
            index++;
            if (index >= customers.Count)
            {
                EndDay();
                return;
            }
            CurrentOrder = OrderGenerator.Create(customers[index], records, recipes, orderContext);
            OrderPlaced?.Invoke(CurrentOrder);
        }
    }
}
