using System.Collections.Generic;
using UnityEngine;

namespace Farm.Data
{
    [CreateAssetMenu(menuName = "Farm/Recipe", fileName = "Recipe_")]
    public class RecipeData : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private List<IngredientAmount> ingredients = new List<IngredientAmount>();
        [SerializeField] private DishTag tags;
        [SerializeField, Min(0)] private int price;

        public string Id => id;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public IReadOnlyList<IngredientAmount> Ingredients => ingredients;
        public DishTag Tags => tags;
        public int Price => price;

        public bool HasTags(DishTag required) => (tags & required) == required;

        public bool Contains(IngredientData ingredient)
        {
            foreach (var amount in ingredients)
            {
                if (amount.Ingredient == ingredient) return true;
            }
            return false;
        }

        /// <summary>
        /// 담은 재료(종류+수량)가 이 레시피와 정확히 같은지 본다. 순서는 상관없다.
        /// 같은 재료가 여러 줄로 나뉘어 있어도 합쳐서 비교한다.
        /// </summary>
        public bool Matches(IReadOnlyList<IngredientAmount> picked)
        {
            if (picked == null) return false;
            var need = Sum(ingredients);
            var have = Sum(picked);
            if (need.Count != have.Count) return false;
            foreach (var pair in need)
            {
                if (!have.TryGetValue(pair.Key, out var count) || count != pair.Value) return false;
            }
            return true;
        }

        private static Dictionary<IngredientData, int> Sum(IReadOnlyList<IngredientAmount> list)
        {
            var result = new Dictionary<IngredientData, int>();
            foreach (var amount in list)
            {
                if (amount.Ingredient == null || amount.Count <= 0) continue;
                result.TryGetValue(amount.Ingredient, out var current);
                result[amount.Ingredient] = current + amount.Count;
            }
            return result;
        }

#if UNITY_EDITOR
        public void EditorSetup(string newId, string newName, DishTag newTags, int newPrice,
            params IngredientAmount[] newIngredients)
        {
            id = newId;
            displayName = newName;
            tags = newTags;
            price = newPrice;
            ingredients = new List<IngredientAmount>(newIngredients);
        }
#endif
    }
}
