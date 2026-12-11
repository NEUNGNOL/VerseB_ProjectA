using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>
    /// 손님 데이터와 오늘의 서빙 기록으로 주문을 만든다 (노션 1-3).
    /// 먼저 OrderTypeRules로 오늘 쓸 수 있는 유형을 정하고, 조건이 안 되면 재료형으로 만든다.
    /// 이름형은 손님이 원하는 재료가 든 요리를 고른 뒤, 그 요리 이름이 마을에 퍼졌을 때(IsNameKnown)만 쓴다.
    /// </summary>
    public static class OrderGenerator
    {
        public static Order Create(CustomerData customer, IReadOnlyList<ServiceRecord> history,
            IReadOnlyList<RecipeData> recipes) =>
            Create(customer, history, recipes, OrderContext.Unrestricted);

        public static Order Create(CustomerData customer, IReadOnlyList<ServiceRecord> history,
            IReadOnlyList<RecipeData> recipes, IOrderContext context)
        {
            context ??= OrderContext.Unrestricted;
            switch (OrderTypeRules.Resolve(customer, context))
            {
                case OrderType.Rumor:
                    var heard = FindHeardRecipe(customer, history);
                    if (heard != null)
                    {
                        // UnityEngine.Object는 ?? 대신 == null로 검사해야 안전하다.
                        var hint = customer.WantedIngredient != null ? customer.WantedIngredient : FirstIngredient(heard.Recipe);
                        var line = Fill(customer.OrderLine, heard.Customer.DisplayName, hint);
                        return new Order(customer, OrderType.Rumor, hint,
                            DishTag.None, heard.Recipe, line);
                    }
                    // 들은 소문이 없으면 재료형으로 주문한다.
                    return IngredientOrder(customer);

                case OrderType.Name:
                    var named = FindRecipeWith(customer.WantedIngredient, recipes);
                    if (named != null && context.IsNameKnown(named))
                    {
                        return new Order(customer, OrderType.Name, customer.WantedIngredient,
                            DishTag.None, named, $"{named.DisplayName} 주세요!");
                    }
                    return IngredientOrder(customer);

                case OrderType.Picture:
                    return new Order(customer, OrderType.Picture, customer.WantedIngredient,
                        customer.WantedTags, null, string.Empty);

                case OrderType.Feeling:
                    return new Order(customer, OrderType.Feeling, customer.WantedIngredient,
                        customer.WantedTags, null, customer.OrderLine);

                default:
                    return IngredientOrder(customer);
            }
        }

        private static Order IngredientOrder(CustomerData customer)
        {
            // 원하는 재료가 비어 있으면 좋아하는 재료 중 첫 번째로 주문한다.
            var wanted = customer.WantedIngredient;
            if (wanted == null && customer.LikedIngredients.Count > 0) wanted = customer.LikedIngredients[0];

            var text = customer.OrderType == OrderType.Ingredient && !string.IsNullOrEmpty(customer.OrderLine)
                ? Fill(customer.OrderLine, string.Empty, wanted)
                : $"{IngredientName(wanted)}(이)가 들어간 거였으면 좋겠어요.";
            return new Order(customer, OrderType.Ingredient, wanted, DishTag.None, null, text);
        }

        private static IngredientData FirstIngredient(RecipeData recipe)
            => recipe != null && recipe.Ingredients.Count > 0 ? recipe.Ingredients[0].Ingredient : null;

        /// <summary>다른 손님이 오늘 '완벽'·'괜찮음'으로 먹은 요리 중 원하는 재료가 든 가장 최근 것.</summary>
        private static ServiceRecord FindHeardRecipe(CustomerData customer, IReadOnlyList<ServiceRecord> history)
        {
            if (history == null) return null;
            for (int i = history.Count - 1; i >= 0; i--)
            {
                var r = history[i];
                if (r.Customer == customer || r.Recipe == null) continue;
                if (r.Grade != JudgeGrade.Perfect && r.Grade != JudgeGrade.Okay) continue;
                if (customer.WantedIngredient == null || r.Recipe.Contains(customer.WantedIngredient)) return r;
            }
            return null;
        }

        private static RecipeData FindRecipeWith(IngredientData ingredient, IReadOnlyList<RecipeData> recipes)
        {
            if (recipes == null) return null;
            foreach (var r in recipes)
            {
                if (ingredient == null || r.Contains(ingredient)) return r;
            }
            return null;
        }

        private static string Fill(string template, string otherName, IngredientData ingredient)
        {
            return (template ?? string.Empty)
                .Replace("{customer}", otherName)
                .Replace("{ingredient}", IngredientName(ingredient));
        }

        private static string IngredientName(IngredientData ingredient)
            => ingredient != null ? ingredient.DisplayName : "아무거나";
    }
}
