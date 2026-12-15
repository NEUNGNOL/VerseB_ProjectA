using System;
using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>평가 결과 (노션 1-4). Disliked는 펫의 '싫어함'이자 나중 종족 금기의 자리.</summary>
    public enum JudgeGrade
    {
        Perfect,
        Okay,
        Fail,
        Disliked
    }

    [Serializable]
    public struct RewardRules
    {
        public float tipRate;      // 완벽일 때 요리 값에 곱해 팁으로 준다
        public float failRate;     // 실패일 때 요리 값의 몇 배를 받을지 (소액)
        public int failMinimum;    // 실패·알 수 없는 요리일 때 최소 금액
        public int dislikedReward; // 싫어함(금기) 보상 (거의 0)

        public static RewardRules Default => new RewardRules
        {
            tipRate = 0.2f,
            failRate = 0.1f,
            failMinimum = 1,
            dislikedReward = 0
        };
    }

    public readonly struct JudgeResult
    {
        public JudgeGrade Grade { get; }
        /// <summary>담은 재료로 만들어진 요리. 맞는 레시피가 없으면 null.</summary>
        public RecipeData Recipe { get; }
        public int Price { get; }
        public int Tip { get; }
        public int Total => Price + Tip;

        public JudgeResult(JudgeGrade grade, RecipeData recipe, int price, int tip)
        {
            Grade = grade;
            Recipe = recipe;
            Price = price;
            Tip = tip;
        }
    }

    public static class CookingJudge
    {
        /// <summary>담은 재료와 같은 레시피를 찾는다. 없으면 null.</summary>
        public static RecipeData FindRecipe(IReadOnlyList<IngredientAmount> picked, IReadOnlyList<RecipeData> recipes)
        {
            if (recipes == null) return null;
            foreach (var r in recipes)
            {
                if (r != null && r.Matches(picked)) return r;
            }
            return null;
        }

        public static JudgeResult Judge(Order order, IReadOnlyList<IngredientAmount> picked,
            IReadOnlyList<RecipeData> recipes, RewardRules rules)
        {
            var recipe = FindRecipe(picked, recipes);
            if (recipe == null)
            {
                return new JudgeResult(JudgeGrade.Fail, null, rules.failMinimum, 0);
            }

            if (IsDisliked(order.Customer, recipe))
            {
                return new JudgeResult(JudgeGrade.Disliked, recipe, rules.dislikedReward, 0);
            }

            var grade = GradeAgainstOrder(order, recipe);
            switch (grade)
            {
                case JudgeGrade.Perfect:
                    var tip = (int)Math.Round(recipe.Price * rules.tipRate, MidpointRounding.AwayFromZero);
                    return new JudgeResult(grade, recipe, recipe.Price, tip);
                case JudgeGrade.Okay:
                    return new JudgeResult(grade, recipe, recipe.Price, 0);
                default:
                    var small = Math.Max(rules.failMinimum, (int)(recipe.Price * rules.failRate));
                    return new JudgeResult(JudgeGrade.Fail, recipe, small, 0);
            }
        }

        public static bool IsDisliked(CustomerData customer, RecipeData recipe)
        {
            if (customer == null || recipe == null) return false;
            foreach (var r in customer.DislikedRecipes)
            {
                if (r == recipe) return true;
            }
            foreach (var ing in customer.DislikedIngredients)
            {
                if (recipe.Contains(ing)) return true;
            }
            return false;
        }

        /// <summary>
        /// 주문 조건을 하나씩 세어 전부 맞으면 완벽, 일부면 괜찮음, 하나도 없으면 실패.
        /// 조건: 원하는 재료 포함, 원하는 태그 각각, (소문형·이름형) 그 요리 자체.
        /// </summary>
        public static JudgeGrade GradeAgainstOrder(Order order, RecipeData recipe)
        {
            if (order.TargetRecipe != null)
            {
                if (recipe == order.TargetRecipe) return JudgeGrade.Perfect;
                // 이름을 정확히 못 맞춰도 원하는 재료가 들었으면 괜찮음.
                return order.WantedIngredient != null && recipe.Contains(order.WantedIngredient)
                    ? JudgeGrade.Okay
                    : JudgeGrade.Fail;
            }

            int total = 0, met = 0;
            if (order.WantedIngredient != null)
            {
                total++;
                if (recipe.Contains(order.WantedIngredient)) met++;
            }
            foreach (DishTag tag in Enum.GetValues(typeof(DishTag)))
            {
                if (tag == DishTag.None || (order.WantedTags & tag) == 0) continue;
                total++;
                if (recipe.HasTags(tag)) met++;
            }

            if (total == 0) return JudgeGrade.Perfect; // 조건 없는 주문은 뭐든 좋다
            if (met == total) return JudgeGrade.Perfect;
            return met > 0 ? JudgeGrade.Okay : JudgeGrade.Fail;
        }
    }
}
