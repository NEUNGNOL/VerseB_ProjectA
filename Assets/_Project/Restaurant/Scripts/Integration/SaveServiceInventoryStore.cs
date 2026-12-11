using System.Collections.Generic;
using Farm.Restaurant;
using ProjectA.Core;
using ProjectA.Data.Save;
using ProjectA.Save;

namespace Farm.Integration
{
    /// <summary>
    /// 게임 세이브(ProjectA SaveService)의 inventory.items를 읽고 바꾼다.
    /// 레스토랑 코드에서 게임 세이브 타입을 직접 쓰는 곳은 이 파일뿐이다.
    ///
    /// SaveService에는 아이템을 빼는 함수가 없어서 여기서 직접 처리한다:
    /// 개수 변경 → 0이 된 칸 삭제 → SaveService.Save() → 실패하면 바꾸기 전으로 되돌림 (Purchase와 같은 방식).
    /// 알려진 한계: SaveService의 변경 알림(Notify)이 private이라 부를 수 없다.
    /// 그래서 같은 씬에 떠 있는 다른 화면은 다시 열기 전까지 예전 개수를 보여 줄 수 있다.
    /// 나중에 SaveService에 아이템 빼기 함수가 생기면 TryApply 안만 그 함수로 바꾸면 된다.
    /// </summary>
    public class SaveServiceInventoryStore : IInventoryStore
    {
        private readonly SaveService save;

        public SaveServiceInventoryStore(SaveService save)
        {
            this.save = save;
        }

        public bool IsAvailable => save != null && save.Data != null && !save.IsWriteBlocked;

        public int GetCount(string itemId) => save != null ? save.GetItemCount(itemId) : 0;

        public bool TryApply(IReadOnlyDictionary<string, int> deltas)
        {
            if (!IsAvailable || deltas == null) return false;
            if (deltas.Count == 0) return true;

            var items = save.Data.inventory.items;
            foreach (var pair in deltas)
            {
                if (string.IsNullOrEmpty(pair.Key)) return false;
                if ((long)GetCount(pair.Key) + pair.Value < 0) return false;
            }

            // 되돌리기용 백업: 칸 목록과 칸별 개수
            var listBefore = new List<ItemStack>(items);
            var countBefore = new Dictionary<ItemStack, int>();
            foreach (var s in items) countBefore[s] = s.count;

            foreach (var pair in deltas)
            {
                if (pair.Value == 0) continue;
                var stack = items.Find(s => s.itemId == pair.Key);
                if (stack == null)
                {
                    stack = new ItemStack { itemId = pair.Key, count = 0 };
                    items.Add(stack);
                }
                long next = (long)stack.count + pair.Value;
                stack.count = next > int.MaxValue ? int.MaxValue : (int)next;
            }
            items.RemoveAll(s => s.count <= 0 && deltas.ContainsKey(s.itemId));

            if (save.Save()) return true;

            items.Clear();
            items.AddRange(listBefore);
            foreach (var pair in countBefore) pair.Key.count = pair.Value;
            return false;
        }
    }

    /// <summary>레스토랑이 쓸 창고를 고른다.</summary>
    public static class GameWarehouse
    {
        /// <summary>
        /// 게임 세이브가 있으면 그 창고를 연다. 아직 안 불러왔으면 여기서 불러온다 (읽기만).
        /// 세이브가 없거나(처음 실행) 손상됐으면 false → 호출한 쪽에서 대체 창고를 쓴다.
        /// </summary>
        public static bool TryOpen(out IWarehouse warehouse)
        {
            warehouse = null;
            var save = GameSession.GetOrCreateSave();
            if (save.Status == SaveLoadStatus.NotLoaded) save.Load();
            if (save.Status != SaveLoadStatus.Loaded) return false;

            var store = new SaveServiceInventoryStore(save);
            if (!store.IsAvailable) return false;
            warehouse = new InventoryWarehouse(store);
            return true;
        }
    }
}
