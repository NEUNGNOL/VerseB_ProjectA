using System;
using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>
    /// 게임 세이브의 창고(inventory)를 쓰는 창고. 농장과 레스토랑이 같은 재고를 쓴다.
    /// 재료는 IngredientData.InventoryItemId(예: ing_potato)로 찾는다.
    /// 조리·트레이 보충으로 쓰면 창고에서 실제로 빠지고, 트레이에 남은 재료는 Add로 돌려놓는다.
    /// </summary>
    public class InventoryWarehouse : IWarehouse
    {
        private readonly IInventoryStore store;

        public event Action Changed;

        public InventoryWarehouse(IInventoryStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public int GetCount(IngredientData ingredient)
        {
            var id = ingredient != null ? ingredient.InventoryItemId : null;
            return string.IsNullOrEmpty(id) ? 0 : store.GetCount(id);
        }

        public bool TryConsume(IReadOnlyList<IngredientAmount> amounts)
        {
            var deltas = new Dictionary<string, int>();
            if (amounts != null)
            {
                foreach (var a in amounts)
                {
                    if (a.Ingredient == null || a.Count <= 0) continue;
                    var id = a.Ingredient.InventoryItemId;
                    if (string.IsNullOrEmpty(id)) return false;
                    deltas.TryGetValue(id, out var d);
                    deltas[id] = d - a.Count;
                }
            }
            if (deltas.Count == 0) return true;
            foreach (var pair in deltas)
            {
                if (store.GetCount(pair.Key) + pair.Value < 0) return false;
            }
            if (!store.TryApply(deltas)) return false;
            Changed?.Invoke();
            return true;
        }

        public bool Add(IngredientData ingredient, int count)
        {
            if (ingredient == null || count <= 0) return false;
            var id = ingredient.InventoryItemId;
            if (string.IsNullOrEmpty(id)) return false;
            if (!store.TryApply(new Dictionary<string, int> { { id, count } })) return false;
            Changed?.Invoke();
            return true;
        }
    }
}
