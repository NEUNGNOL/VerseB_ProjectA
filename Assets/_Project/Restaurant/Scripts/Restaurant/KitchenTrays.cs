using System;
using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>
    /// 주방 재료 트레이 (노션 1-6). 트레이 하나에 재료 한 종류, 용량만큼 창고에서 꺼내 담는다.
    /// - 펫이 있는 트레이: 비면 창고에서 자동 보충
    /// - 펫이 없는 트레이: 플레이어가 탭해서 직접 채운다
    /// - 창고까지 비면 펫도 채울 수 없다
    /// 조리 중 재료는 창고가 아니라 이 트레이에서 빠지므로, DaySession에는 이 객체를 재고로 넘긴다.
    /// 트레이에 담는 순간 창고에서 빠진다. 영업이 끝나면 ReturnAll로 남은 재료를 창고에 돌려놓는다.
    /// </summary>
    public class KitchenTrays : IIngredientStock
    {
        public class Tray
        {
            public IngredientData Ingredient { get; }
            public int Amount { get; internal set; }
            public bool HasPet { get; internal set; }
            internal int Accuracy = 100;
            internal bool NeedsManualRefill;

            internal Tray(IngredientData ingredient) { Ingredient = ingredient; }
        }

        private readonly IWarehouse warehouse;
        private readonly List<Tray> trays = new List<Tray>();

        public int Capacity { get; }
        public IReadOnlyList<Tray> Trays => trays;
        public IWarehouse Warehouse => warehouse;

        /// <summary>트레이 내용이 바뀔 때마다 (UI 갱신용).</summary>
        public event Action Changed;

        /// <summary>펫이 빈 트레이를 자동으로 채웠을 때 (트레이 번호). 펫 '재료 채우기' 경험치용.</summary>
        public event Action<int> PetRefilled;

        public KitchenTrays(IWarehouse warehouse, IEnumerable<IngredientData> trayIngredients, int capacity)
        {
            this.warehouse = warehouse;
            Capacity = Math.Max(1, capacity);
            foreach (var ing in trayIngredients)
            {
                if (ing != null) trays.Add(new Tray(ing));
            }
        }

        public void SetPet(int index, bool hasPet, int accuracy = 100)
        {
            if (index < 0 || index >= trays.Count) return;
            var tray = trays[index];
            tray.HasPet = hasPet;
            tray.Accuracy = Math.Max(0, Math.Min(100, accuracy));
            tray.NeedsManualRefill = false;
            // Initial stocking at shift start is guaranteed.
            if (hasPet && tray.Amount == 0 && Refill(index) > 0) PetRefilled?.Invoke(index);
        }

        /// <summary>트레이 하나를 용량까지 창고에서 채운다. 실제로 채운 개수를 돌려준다.</summary>
        public int Refill(int index)
        {
            if (index < 0 || index >= trays.Count) return 0;
            var tray = trays[index];
            int want = Capacity - tray.Amount;
            int take = Math.Min(want, warehouse.GetCount(tray.Ingredient));
            if (take <= 0) return 0;
            if (!warehouse.TryConsume(new[] { new IngredientAmount(tray.Ingredient, take) })) return 0;
            tray.NeedsManualRefill = false;
            tray.Amount += take;
            Changed?.Invoke();
            return take;
        }

        public void RefillAll()
        {
            for (int i = 0; i < trays.Count; i++) Refill(i);
        }

        /// <summary>
        /// 트레이에 남은 재료를 모두 창고에 돌려놓는다 (영업 종료·씬 나가기).
        /// 돌려놓지 못한 트레이(저장 실패 등)는 그대로 두고, 돌려놓은 개수의 합을 돌려준다.
        /// </summary>
        public int ReturnAll()
        {
            int returned = 0;
            foreach (var t in trays)
            {
                if (t.Amount <= 0) continue;
                if (!warehouse.Add(t.Ingredient, t.Amount)) continue;
                returned += t.Amount;
                t.Amount = 0;
            }
            if (returned > 0) Changed?.Invoke();
            return returned;
        }

        /// <summary>펫이 있는 빈 트레이를 채운다.</summary>
        public void AutoRefill()
        {
            for (int i = 0; i < trays.Count; i++)
            {
                var tray = trays[i];
                if (!tray.HasPet || tray.Amount != 0 || tray.NeedsManualRefill || warehouse.GetCount(tray.Ingredient) <= 0) continue;
                if (tray.Accuracy < 100 && UnityEngine.Random.Range(0, 100) >= tray.Accuracy)
                {
                    // Roll once per emptying, never on every unrelated purchase.
                    tray.NeedsManualRefill = true;
                    continue;
                }
                if (Refill(i) > 0) PetRefilled?.Invoke(i);
            }
        }

        public int GetCount(IngredientData ingredient)
        {
            int n = 0;
            foreach (var t in trays) if (t.Ingredient == ingredient) n += t.Amount;
            return n;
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
                int left = pair.Value;
                foreach (var t in trays)
                {
                    if (left == 0) break;
                    if (t.Ingredient != pair.Key) continue;
                    int use = Math.Min(left, t.Amount);
                    t.Amount -= use;
                    left -= use;
                }
            }
            Changed?.Invoke();
            AutoRefill();
            return true;
        }
    }
}
