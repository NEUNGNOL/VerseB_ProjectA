using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>
    /// 창고 재고. 실제 창고는 농장 쪽 담당이라 M2는 이 인터페이스로만 접근한다.
    /// </summary>
    public interface IIngredientStock
    {
        int GetCount(IngredientData ingredient);

        /// <summary>담은 재료를 한 번에 뺀다. 하나라도 모자라면 아무것도 빼지 않고 false.</summary>
        bool TryConsume(IReadOnlyList<IngredientAmount> amounts);
    }

    /// <summary>테스트·개발용 메모리 재고.</summary>
    public class InMemoryIngredientStock : IIngredientStock
    {
        private readonly Dictionary<IngredientData, int> counts = new Dictionary<IngredientData, int>();

        public void Add(IngredientData ingredient, int count)
        {
            if (ingredient == null || count <= 0) return;
            counts.TryGetValue(ingredient, out var current);
            counts[ingredient] = current + count;
        }

        public int GetCount(IngredientData ingredient)
        {
            return ingredient != null && counts.TryGetValue(ingredient, out var c) ? c : 0;
        }

        public bool TryConsume(IReadOnlyList<IngredientAmount> amounts)
        {
            var need = new Dictionary<IngredientData, int>();
            foreach (var a in amounts)
            {
                if (a.Ingredient == null || a.Count <= 0) continue;
                need.TryGetValue(a.Ingredient, out var n);
                need[a.Ingredient] = n + a.Count;
            }
            foreach (var pair in need)
            {
                if (GetCount(pair.Key) < pair.Value) return false;
            }
            foreach (var pair in need)
            {
                counts[pair.Key] -= pair.Value;
            }
            return true;
        }
    }
}
