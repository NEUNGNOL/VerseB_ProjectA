using System;
using System.Collections.Generic;
using Farm.Restaurant;
using ProjectA.Core;
using ProjectA.Data.Save;
using ProjectA.Save;

namespace Farm.Integration
{
    /// <summary>
    /// 게임 세이브(ProjectA SaveService)의 inventory.items를 읽고 바꾼다.
    /// (같은 파일 아래쪽: recipeFame = 마을 인지도, GameWallet = 코인)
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

    /// <summary>
    /// 게임 세이브의 recipeFame(마을 인지도)을 읽고 바꾼다. 판매 수는 timesServed에 쌓는다.
    /// fame 필드는 다른 시스템 몫일 수 있어서 건드리지 않는다.
    /// 저장에 실패하면 바꾸기 전으로 되돌린다 (창고와 같은 방식).
    /// </summary>
    public class SaveServiceRecipeFameStore : IRecipeFameStore
    {
        private readonly SaveService save;

        public SaveServiceRecipeFameStore(SaveService save)
        {
            this.save = save;
        }

        public bool IsAvailable => save != null && save.Data != null && !save.IsWriteBlocked;

        public int GetSales(string recipeId)
        {
            if (!IsAvailable || string.IsNullOrEmpty(recipeId) || save.Data.recipeFame == null) return 0;
            var entry = save.Data.recipeFame.Find(f => f != null && f.recipeId == recipeId);
            return entry != null ? entry.timesServed : 0;
        }

        public bool TryAddSales(IReadOnlyDictionary<string, int> sales)
        {
            if (!IsAvailable || sales == null) return false;
            foreach (var pair in sales)
            {
                if (string.IsNullOrEmpty(pair.Key) || pair.Value < 0) return false;
            }
            if (sales.Count == 0) return true;

            if (save.Data.recipeFame == null) save.Data.recipeFame = new List<RecipeFame>();
            var list = save.Data.recipeFame;
            var listBefore = new List<RecipeFame>(list);
            var countBefore = new Dictionary<RecipeFame, int>();
            foreach (var f in list) if (f != null) countBefore[f] = f.timesServed;

            foreach (var pair in sales)
            {
                if (pair.Value == 0) continue;
                var entry = list.Find(f => f != null && f.recipeId == pair.Key);
                if (entry == null)
                {
                    entry = new RecipeFame { recipeId = pair.Key };
                    list.Add(entry);
                }
                long next = (long)entry.timesServed + pair.Value;
                entry.timesServed = next > int.MaxValue ? int.MaxValue : (int)next;
            }

            if (save.Save()) return true;

            list.Clear();
            list.AddRange(listBefore);
            foreach (var pair in countBefore) pair.Key.timesServed = pair.Value;
            return false;
        }

        /// <summary>개발용: 판매 수를 모두 지운다 (에디터 메뉴 "마을 인지도 초기화").</summary>
        public bool TryClearAll()
        {
            if (!IsAvailable) return false;
            if (save.Data.recipeFame == null) save.Data.recipeFame = new List<RecipeFame>();
            var before = new List<RecipeFame>(save.Data.recipeFame);
            save.Data.recipeFame.Clear();
            if (save.Save()) return true;
            save.Data.recipeFame.AddRange(before);
            return false;
        }
    }

    /// <summary>레스토랑이 쓸 마을 인지도 저장소를 고른다.</summary>
    public static class GameRecipeFame
    {
        /// <summary>게임 세이브가 불러와져 있으면 그 recipeFame을 연다. 없거나 손상됐으면 false.</summary>
        public static bool TryOpen(out SaveServiceRecipeFameStore store)
        {
            store = null;
            var save = GameSession.GetOrCreateSave();
            if (save.Status == SaveLoadStatus.NotLoaded) save.Load();
            if (save.Status != SaveLoadStatus.Loaded) return false;

            var s = new SaveServiceRecipeFameStore(save);
            if (!s.IsAvailable) return false;
            store = s;
            return true;
        }

        public static string LastError => GameSession.GetOrCreateSave().LastError;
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

    /// <summary>
    /// 게임 공용 코인(player.gold). 농장·씨앗 상점·로비와 같은 값을 쓴다.
    /// 다른 곳(테스트 골드 메뉴 등)에서 코인이 바뀌어도 GoldChanged로 알려 준다.
    /// 다 쓰면 Dispose로 이벤트 연결을 끊는다.
    /// </summary>
    public class GameWallet : IDisposable
    {
        private readonly SaveService save;

        /// <summary>코인이 바뀔 때마다 새 값으로 불린다.</summary>
        public event Action<int> GoldChanged;

        private GameWallet(SaveService save)
        {
            this.save = save;
            save.DataChanged += OnDataChanged;
        }

        public int Gold => save.Data != null ? save.Data.player.gold : 0;

        /// <summary>코인을 더한다 (음수면 뺀다). 저장까지 성공하면 true.</summary>
        public bool Add(int amount) => amount == 0 || save.AddGold(amount);

        public string LastError => save.LastError;

        /// <summary>게임 세이브가 불러와져 있으면 그 코인을 연다. 없거나 손상됐으면 false.</summary>
        public static bool TryOpen(out GameWallet wallet)
        {
            wallet = null;
            var save = GameSession.GetOrCreateSave();
            if (save.Status == SaveLoadStatus.NotLoaded) save.Load();
            if (save.Status != SaveLoadStatus.Loaded || save.Data == null || save.IsWriteBlocked) return false;
            wallet = new GameWallet(save);
            return true;
        }

        public void Dispose()
        {
            save.DataChanged -= OnDataChanged;
            GoldChanged = null;
        }

        private void OnDataChanged(SaveData data) => GoldChanged?.Invoke(Gold);
    }
}
