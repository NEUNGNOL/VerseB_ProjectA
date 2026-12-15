using System;
using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>
    /// 손님 데이터와 오늘의 서빙 기록으로 주문을 만든다 (노션 1-3).
    ///
    /// context.Random이 없으면(테스트·기존 동작) 손님 데이터 그대로 주문한다:
    ///   유형은 OrderTypeRules.Resolve, 원하는 재료는 손님 데이터의 값.
    /// context.Random이 있으면 날마다 주문이 달라진다:
    ///   - 펫 손님: 그림형 고정 (특징 그림은 손님 데이터 고정), 원하는 재료만 랜덤
    ///   - 사람 손님: 지금 쓸 수 있는 유형 중 랜덤 (재료형 + 풀에 있고 조건이 되는 소문형·이름형 + 열린 느낌형)
    ///   - 소문형: 오늘·어제 다른 손님이 맛있게 먹은 요리 (RumorBoard)
    ///   - 이름형: 이름이 마을에 퍼진 요리 (IOrderContext.IsNameKnown, RecipeFameTracker)
    ///   - 원하는 재료: 선호 재료 중 랜덤, 싫어하는 재료와 금기(IsTaboo)는 제외
    /// 손님 데이터에 대사가 없는 유형은 기본 대사로 만든다.
    /// </summary>
    public static class OrderGenerator
    {
        public const string DefaultIngredientLine = "{ingredient}(이)가 들어간 거였으면 좋겠어요.";
        public const string DefaultRumorLine = "{customer} 님이 먹었다는 그 {ingredient} 어쩌고요!";

        /// <summary>느낌형 기본 대사에 쓰는 요리 특징 (익힌 요리는 너무 흔해서 뺀다).</summary>
        private static readonly DishTag[] FeelingTags = { DishTag.Warm, DishTag.Red, DishTag.Soup, DishTag.Grilled };

        public static Order Create(CustomerData customer, IReadOnlyList<ServiceRecord> history,
            IReadOnlyList<RecipeData> recipes) =>
            Create(customer, history, recipes, OrderContext.Unrestricted);

        public static Order Create(CustomerData customer, IReadOnlyList<ServiceRecord> history,
            IReadOnlyList<RecipeData> recipes, IOrderContext context)
        {
            context ??= OrderContext.Unrestricted;
            var rng = context.Random;
            var wanted = rng != null ? PickWanted(customer, context, rng) : customer.WantedIngredient;
            if (wanted != null && context.IsTaboo(customer, wanted)) wanted = null;
            if (wanted == null && recipes != null && (customer.WantedIngredient != null || rng != null))
                foreach (var option in recipes)
                    if (option != null && !HasAvoided(customer, option, context))
                    {
                        wanted = FirstIngredient(option);
                        if (wanted != null) break;
                    }
            var type = rng != null && customer.Species != Species.Pet
                ? PickHumanType(customer, wanted, history, recipes, context, rng)
                : OrderTypeRules.Resolve(customer, context);

            switch (type)
            {
                case OrderType.Rumor:
                    var heard = RumorBoard.Find(customer, wanted, history, context.YesterdayDishes);
                    if (heard != null && heard.Recipe != null && !HasAvoided(customer, heard.Recipe, context) &&
                        (recipes == null || new List<RecipeData>(recipes).Contains(heard.Recipe)))
                    {
                        // UnityEngine.Object는 ?? 대신 == null로 검사해야 안전하다.
                        var hint = wanted != null ? wanted : FirstIngredient(heard.Recipe);
                        var template = customer.OrderType == OrderType.Rumor && !string.IsNullOrEmpty(customer.OrderLine)
                            ? customer.OrderLine
                            : DefaultRumorLine;
                        return new Order(customer, OrderType.Rumor, hint,
                            DishTag.None, heard.Recipe, Fill(template, heard.CustomerName, hint));
                    }
                    // 들은 소문이 없으면 재료형으로 주문한다.
                    return IngredientOrder(customer, wanted, context);

                case OrderType.Name:
                    var named = PickNamedRecipe(customer, wanted, recipes, context, rng);
                    if (named != null)
                    {
                        // 원하는 재료가 그 요리에 없으면 요리의 첫 재료로 바꾼다 (재료만 맞으면 '괜찮음' 판정용).
                        var nameHint = wanted != null && named.Contains(wanted) ? wanted : FirstIngredient(named);
                        return new Order(customer, OrderType.Name, nameHint,
                            DishTag.None, named, $"{named.DisplayName} 주세요!");
                    }
                    return IngredientOrder(customer, wanted, context);

                case OrderType.Picture:
                    return new Order(customer, OrderType.Picture, wanted,
                        customer.WantedTags, null, string.Empty);

                case OrderType.Feeling:
                    var allowed = new List<RecipeData>();
                    if (recipes != null)
                        foreach (var dish in recipes)
                            if (dish != null && !HasAvoided(customer, dish, context)) allowed.Add(dish);
                    return FeelingOrder(customer, allowed, rng, wanted, context);

                default:
                    return IngredientOrder(customer, wanted, context);
            }
        }

        // ---------- 랜덤 ----------

        /// <summary>원하는 재료: 선호 재료(+손님 데이터의 원하는 재료) 중 랜덤. 싫어하는 재료·금기는 뺀다.</summary>
        public static IngredientData PickWanted(CustomerData customer, IOrderContext context, Random rng)
        {
            var candidates = new List<IngredientData>();
            void Consider(IngredientData ing)
            {
                if (ing == null || candidates.Contains(ing)) return;
                foreach (var d in customer.DislikedIngredients) if (d == ing) return;
                if (context.IsTaboo(customer, ing)) return;
                candidates.Add(ing);
            }
            Consider(customer.WantedIngredient);
            foreach (var ing in customer.LikedIngredients) Consider(ing);
            return candidates.Count > 0 ? candidates[rng.Next(candidates.Count)] : null;
        }

        /// <summary>사람 손님의 주문 유형: 지금 실제로 만들 수 있는 유형 중 랜덤.</summary>
        private static OrderType PickHumanType(CustomerData customer, IngredientData wanted,
            IReadOnlyList<ServiceRecord> history, IReadOnlyList<RecipeData> recipes, IOrderContext context, Random rng)
        {
            var candidates = new List<OrderType> { OrderType.Ingredient };
            if (context.DiscoveredRecipeCount >= context.FeelingUnlockRecipeCount) candidates.Add(OrderType.Feeling);
            if (context.IsInPool(OrderType.Rumor)
                && RumorBoard.Find(customer, wanted, history, context.YesterdayDishes) != null)
                candidates.Add(OrderType.Rumor);
            if (context.IsInPool(OrderType.Name) && PickNamedRecipe(customer, wanted, recipes, context, null) != null)
                candidates.Add(OrderType.Name);
            return candidates[rng.Next(candidates.Count)];
        }

        // ---------- 유형별 ----------

        private static Order IngredientOrder(CustomerData customer, IngredientData wanted, IOrderContext context)
        {
            if (wanted == null)
                foreach (var liked in customer.LikedIngredients)
                    if (liked != null && !context.IsTaboo(customer, liked)) { wanted = liked; break; }
            // 손님 대사가 재료를 직접 적었으면(예: "감자 하나…") 손님 데이터의 그 재료일 때만 쓴다.
            var line = customer.OrderLine;
            bool useOwnLine = customer.OrderType == OrderType.Ingredient && !string.IsNullOrEmpty(line)
                && (line.Contains("{ingredient}") || wanted == customer.WantedIngredient);

            var text = Fill(useOwnLine ? line : DefaultIngredientLine, string.Empty, wanted);
            return new Order(customer, OrderType.Ingredient, wanted, DishTag.None, null, text);
        }

        /// <summary>
        /// 느낌형: 손님 데이터에 특징(태그)이 있으면 그대로, 없으면 메뉴 중 한 요리의 특징으로 기본 대사를 만든다.
        /// </summary>
        private static Order FeelingOrder(CustomerData customer, IReadOnlyList<RecipeData> recipes, Random rng, IngredientData wanted, IOrderContext context)
        {
            if (customer.WantedTags != DishTag.None)
            {
                var line = !string.IsNullOrEmpty(customer.OrderLine) ? customer.OrderLine : FeelingLine(customer.WantedTags);
                return new Order(customer, OrderType.Feeling, wanted, customer.WantedTags, null, line);
            }

            var tags = RandomFeelingTags(recipes, rng ?? new Random(0));
            if (tags == DishTag.None) return IngredientOrder(customer, wanted, context);
            return new Order(customer, OrderType.Feeling, null, tags, null, FeelingLine(tags));
        }

        /// <summary>메뉴 중 특징이 있는 요리 하나를 골라 그 특징을 최대 2개 쓴다.</summary>
        private static DishTag RandomFeelingTags(IReadOnlyList<RecipeData> recipes, Random rng)
        {
            var pool = new List<DishTag>();
            if (recipes != null)
            {
                var withTags = new List<RecipeData>();
                foreach (var r in recipes)
                {
                    if (r == null) continue;
                    foreach (var t in FeelingTags) if (r.HasTags(t)) { withTags.Add(r); break; }
                }
                if (withTags.Count > 0)
                {
                    var pick = withTags[rng.Next(withTags.Count)];
                    foreach (var t in FeelingTags) if (pick.HasTags(t)) pool.Add(t);
                }
            }
            var result = DishTag.None;
            for (int i = 0; i < 2 && pool.Count > 0; i++)
            {
                int k = rng.Next(pool.Count);
                result |= pool[k];
                pool.RemoveAt(k);
            }
            return result;
        }

        /// <summary>특징 → 말투. 예: 따뜻함 + 빨강 → "속이 뜨끈해지는 빨간 거, 그런 것도 되나요?"</summary>
        public static string FeelingLine(DishTag tags)
        {
            var parts = new List<string>();
            if ((tags & DishTag.Warm) != 0) parts.Add("속이 뜨끈해지는");
            if ((tags & DishTag.Grilled) != 0) parts.Add("노릇하게 구운");
            if ((tags & DishTag.Soup) != 0) parts.Add("국물 있는");
            if ((tags & DishTag.Red) != 0) parts.Add("빨간");
            return parts.Count > 0 ? $"{string.Join(" ", parts)} 거, 그런 것도 되나요?" : "뭔가 맛있는 거 없을까요?";
        }

        // ---------- 공통 ----------

        private static IngredientData FirstIngredient(RecipeData recipe)
            => recipe != null && recipe.Ingredients.Count > 0 ? recipe.Ingredients[0].Ingredient : null;

        /// <summary>
        /// 이름형 요리: 이름이 마을에 퍼진 요리 중에서 고른다. 원하는 재료가 든 요리를 먼저 보고,
        /// 없으면 싫어하는 재료·금기가 없는 퍼진 요리 중에서 고른다. rng가 없으면 첫 번째.
        /// </summary>
        private static RecipeData PickNamedRecipe(CustomerData customer, IngredientData wanted,
            IReadOnlyList<RecipeData> recipes, IOrderContext context, Random rng)
        {
            if (recipes == null) return null;
            var withWanted = new List<RecipeData>();
            var others = new List<RecipeData>();
            foreach (var r in recipes)
            {
                if (r == null || !context.IsNameKnown(r) || HasAvoided(customer, r, context)) continue;
                if (wanted != null && r.Contains(wanted)) withWanted.Add(r);
                else others.Add(r);
            }
            var pool = withWanted.Count > 0 ? withWanted : others;
            if (pool.Count == 0) return null;
            return rng != null ? pool[rng.Next(pool.Count)] : pool[0];
        }

        private static bool HasAvoided(CustomerData customer, RecipeData recipe, IOrderContext context)
        {
            if (customer == null) return false;
            foreach (var a in recipe.Ingredients)
            {
                if (a.Ingredient == null) continue;
                foreach (var d in customer.DislikedIngredients) if (d == a.Ingredient) return true;
                if (context.IsTaboo(customer, a.Ingredient)) return true;
            }
            return false;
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
    public static class SeasonalMenu
    {
        public static RecipeData Choose(IReadOnlyList<RecipeData> choices, IIngredientStock stock,
            int day, ICollection<IngredientData> assigned)
        {
            if (stock == null || choices == null) return null;
            for (int i = 0; i < choices.Count; i++)
            {
                var recipe = choices[(Math.Max(1, day) - 1 + i) % choices.Count];
                if (recipe == null || recipe.Ingredients.Count != 1) continue;
                var item = recipe.Ingredients[0];
                if (item.Ingredient != null && item.Count > 0 && !assigned.Contains(item.Ingredient)
                    && stock.GetCount(item.Ingredient) >= item.Count) return recipe;
            }
            return null;
        }
    }
}
