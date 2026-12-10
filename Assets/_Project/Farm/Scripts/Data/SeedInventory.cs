using System.Collections.Generic;
using ProjectA.Data.Save;

namespace ProjectA.Farm
{
    /// <summary>보유 씨앗 한 종류 (Master 데이터 + 저장 데이터의 수량).</summary>
    public readonly struct OwnedSeed
    {
        /// <summary>Master 데이터. 데이터에서 지워진 씨앗이면 null.</summary>
        public readonly SeedData seed;
        public readonly string id;
        public readonly int count;

        public OwnedSeed(SeedData seed, string id, int count)
        {
            this.seed = seed;
            this.id = id;
            this.count = count;
        }
    }

    /// <summary>
    /// 씨앗 인벤토리 읽기 (씨앗 상점·씨앗 창고 공용).
    /// 보유 수량은 Save 데이터(inventory.items)에 씨앗 ID로만 있고, 상점 구매(SaveService.Purchase)가 같은 곳에 더한다.
    /// 이름·이미지·속성은 Master 데이터(SeedDatabase)에서 가져온다. 별도 인벤토리 사본을 만들지 않는다.
    /// </summary>
    public static class SeedInventory
    {
        /// <summary>씨앗 아이템 ID 접두어. 데이터에 없는 아이템 중 이걸로 시작하면 지워진 씨앗으로 본다.</summary>
        public const string SeedIdPrefix = "seed_";

        /// <summary>씨앗 하나의 보유 수량 (같은 ID 칸이 여러 개면 합산).</summary>
        public static int GetCount(SaveData data, string seedId)
        {
            if (data == null || string.IsNullOrEmpty(seedId)) return 0;
            int count = 0;
            foreach (var s in data.inventory.items)
                if (s != null && s.itemId == seedId && s.count > 0) count += s.count;
            return count;
        }

        /// <summary>
        /// 보유한 씨앗만 (수량 0은 제외). 순서는 Master 데이터의 표시 순서.
        /// 상점에서 숨긴 씨앗도 가지고 있으면 포함하고, Master 데이터에서 지운 씨앗(seed_로 시작)은 seed=null로 뒤에 붙인다.
        /// </summary>
        public static List<OwnedSeed> Collect(SaveData data, SeedDatabase database)
        {
            var result = new List<OwnedSeed>();
            if (data == null) return result;
            var counted = new HashSet<string>();
            if (database != null)
            {
                foreach (var seed in database.GetAllSorted())
                {
                    if (!counted.Add(seed.Id)) continue;
                    int count = GetCount(data, seed.Id);
                    if (count > 0) result.Add(new OwnedSeed(seed, seed.Id, count));
                }
            }
            foreach (var s in data.inventory.items)
            {
                if (s == null || s.count <= 0 || string.IsNullOrEmpty(s.itemId)) continue;
                if (counted.Contains(s.itemId) || !s.itemId.StartsWith(SeedIdPrefix)) continue;
                counted.Add(s.itemId);
                result.Add(new OwnedSeed(null, s.itemId, GetCount(data, s.itemId)));
            }
            return result;
        }

        /// <summary>보유 씨앗 전체 개수와 종류 수.</summary>
        public static int CountSeeds(SaveData data, SeedDatabase database, out int kinds)
        {
            var list = Collect(data, database);
            kinds = list.Count;
            int total = 0;
            foreach (var x in list) total += x.count;
            return total;
        }
    }
}
