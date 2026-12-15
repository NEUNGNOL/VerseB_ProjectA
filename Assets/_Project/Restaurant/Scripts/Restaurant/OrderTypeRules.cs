using System;
using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>주문을 만들 때 필요한 오늘의 상황.</summary>
    public interface IOrderContext
    {
        /// <summary>오늘 주문 유형 풀에 있는지.</summary>
        bool IsInPool(OrderType type);

        /// <summary>지금까지 발견한(처음 만든) 요리 수. 느낌형 개방에 쓴다.</summary>
        int DiscoveredRecipeCount { get; }

        /// <summary>느낌형이 열리는 발견 요리 수.</summary>
        int FeelingUnlockRecipeCount { get; }

        /// <summary>요리 이름이 마을에 퍼졌는지 (RecipeFame.nameKnown). 이름형 개방에 쓴다.</summary>
        bool IsNameKnown(RecipeData recipe);

        /// <summary>이 손님이 절대 원하지 않는 재료인지 (종족 금기 자리. 종족 데이터가 생기면 연결).</summary>
        bool IsTaboo(CustomerData customer, IngredientData ingredient);

        /// <summary>주문 랜덤용. null이면 손님 데이터 그대로 주문한다 (테스트·기존 동작).</summary>
        Random Random { get; }

        /// <summary>어제 다른 손님들이 맛있게 먹은 요리 (소문형). 없으면 빈 목록.</summary>
        IReadOnlyList<HeardDish> YesterdayDishes { get; }
    }

    /// <summary>IOrderContext 기본 구현. 값은 함수로 받아서 영업 중 바뀌는 값(발견 요리 수)도 그때그때 읽는다.</summary>
    public class OrderContext : IOrderContext
    {
        private readonly HashSet<OrderType> pool;
        private readonly Func<int> discovered;
        private readonly Func<RecipeData, bool> nameKnown;
        private readonly Func<CustomerData, IngredientData, bool> taboo;

        public int FeelingUnlockRecipeCount { get; }
        public int DiscoveredRecipeCount => discovered != null ? discovered() : 0;
        public Random Random { get; }
        public IReadOnlyList<HeardDish> YesterdayDishes { get; }

        public OrderContext(IEnumerable<OrderType> pool, Func<int> discoveredRecipeCount,
            int feelingUnlockRecipeCount, Func<RecipeData, bool> nameKnown = null,
            Random random = null, Func<CustomerData, IngredientData, bool> taboo = null,
            IReadOnlyList<HeardDish> yesterdayDishes = null)
        {
            Random = random;
            YesterdayDishes = yesterdayDishes ?? Array.Empty<HeardDish>();
            this.taboo = taboo;
            this.pool = new HashSet<OrderType>(pool ?? DayPlan.AllTypes);
            discovered = discoveredRecipeCount;
            FeelingUnlockRecipeCount = Math.Max(0, feelingUnlockRecipeCount);
            this.nameKnown = nameKnown;
        }

        public bool IsInPool(OrderType type) => pool.Contains(type);

        public bool IsNameKnown(RecipeData recipe) => recipe != null && nameKnown != null && nameKnown(recipe);

        public bool IsTaboo(CustomerData customer, IngredientData ingredient) =>
            taboo != null && customer != null && ingredient != null && taboo(customer, ingredient);

        /// <summary>제한 없음: 모든 유형이 바로 열린다 (기존 동작, 테스트용).</summary>
        public static OrderContext Unrestricted { get; } =
            new OrderContext(DayPlan.AllTypes, () => 0, 0, _ => true);
    }

    /// <summary>
    /// 주문 유형 등장 조건 (시스템 디자인 1-3 + 데이터 아키텍처 DayData.orderTypePool).
    /// 조건이 안 되면 재료형으로 주문한다.
    /// - 재료형: 처음부터
    /// - 그림형: 펫 손님이고 풀에 있을 때 (사람 손님은 재료형)
    /// - 느낌형: 발견한 요리가 N개 이상일 때만 (풀과 상관없음)
    /// - 소문형: 풀에 있을 때 (오늘·어제 들은 소문이 없으면 OrderGenerator가 재료형으로 바꾼다)
    /// - 이름형: 풀에 있을 때 (이름이 퍼진 요리가 없으면 OrderGenerator가 재료형으로 바꾼다)
    /// </summary>
    public static class OrderTypeRules
    {
        public static OrderType Resolve(CustomerData customer, IOrderContext context)
        {
            if (customer == null) return OrderType.Ingredient;
            context ??= OrderContext.Unrestricted;

            switch (customer.OrderType)
            {
                case OrderType.Picture:
                    return customer.Species == Species.Pet && context.IsInPool(OrderType.Picture)
                        ? OrderType.Picture
                        : OrderType.Ingredient;
                case OrderType.Feeling:
                    return context.DiscoveredRecipeCount >= context.FeelingUnlockRecipeCount
                        ? OrderType.Feeling
                        : OrderType.Ingredient;
                case OrderType.Rumor:
                case OrderType.Name:
                    return context.IsInPool(customer.OrderType) ? customer.OrderType : OrderType.Ingredient;
                default:
                    return OrderType.Ingredient;
            }
        }
    }
}
