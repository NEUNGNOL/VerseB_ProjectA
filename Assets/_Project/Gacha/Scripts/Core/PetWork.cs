using System;
using System.Collections.Generic;

namespace Gacha.Core
{
    public static class PetWorkProgress
    {
        public const int Step = 10;
        public static int Tier(int level) => Math.Max(0, Math.Min(level, PetLevelTable.MaxLevel)) / Step;
    }

    /// <summary>펫 배치 위치 (세이브 PetState.assignment 값). 비어 있으면 대기 중.</summary>
    public static class PetPlaces
    {
        public const string Farm = "farm";
        public const string Kitchen = "kitchen";
    }

    /// <summary>
    /// 일한 펫이 받는 경험치 (노션 메인 시스템 3-4, 3-5).
    /// - 레스토랑: 맡은 일(조리, 재료 채우기) 1회당 5
    /// - 농장: 작물 1개 수확당 10
    /// - 좋아하는 일이면 +20%, 싫어하는 일이면 −20%
    /// </summary>
    public static class PetWorkExp
    {
        public const int PerRestaurantTask = 5;
        public const int PerFarmHarvest = 10;
        public const int LikedBonusPercent = 20;
        public const int DislikedPenaltyPercent = 20;

        /// <summary>일 1회 경험치에 좋아하는 일 · 싫어하는 일 보정을 붙인 값.</summary>
        public static int PerTask(int baseExp, PetWork work, PetWork likes, PetWork dislikes)
        {
            if (baseExp <= 0) return 0;
            int percent = 100;
            if (work != PetWork.None && work == likes) percent += LikedBonusPercent;
            else if (work != PetWork.None && work == dislikes) percent -= DislikedPenaltyPercent;
            return (int)Math.Round(baseExp * percent / 100.0, MidpointRounding.AwayFromZero);
        }

        /// <summary>같은 일을 times번 했을 때 경험치.</summary>
        public static int For(int baseExp, PetWork work, int times, PetWork likes, PetWork dislikes)
        {
            if (times <= 0) return 0;
            long total = (long)PerTask(baseExp, work, likes, dislikes) * times;
            return total > int.MaxValue ? int.MaxValue : (int)total;
        }
    }

    /// <summary>펫 배치 · 일한 경험치를 저장하는 창구. 게임 세이브용 구현은 SaveServiceGachaStore.</summary>
    public interface IPetWorkStore : IPetRoster
    {
        /// <summary>여러 펫의 배치를 한 번에 바꾸고 저장한다 (instanceId → 새 배치, ""는 배치 해제). 실패하면 아무것도 안 바뀐다.</summary>
        bool TrySetAssignments(IReadOnlyDictionary<string, string> changes);

        /// <summary>여러 펫에 경험치를 한 번에 더하고 저장한다 (instanceId → 더할 양). 실패하면 아무것도 안 바뀐다.</summary>
        bool TryAddExp(IReadOnlyDictionary<string, int> amounts);
    }

    /// <summary>
    /// 배치 · 일한 경험치 규칙.
    /// - 펫은 농장과 주방 중 한 곳에만 배치한다 (노션 4장). 다른 곳에 배치된 펫은 건드리지 않는다.
    /// - 최대 레벨 펫은 경험치를 더 쌓지 않는다 (PetGrowthService.AddExp와 같음).
    /// </summary>
    public sealed class PetWorkService
    {
        private readonly IPetWorkStore store;

        public PetWorkService(IPetWorkStore store)
        {
            this.store = store;
        }

        public bool IsAvailable => store != null && store.IsAvailable;

        /// <summary>
        /// place에 배치된 펫을 instanceIds로 맞춘다: 목록에 있으면 place로, 목록에 없는데 place에 있던 펫은 해제.
        /// 다른 곳(예: 농장)에 배치된 펫은 바꾸지 않는다. 바뀐 것이 없으면 저장하지 않고 true.
        /// </summary>
        public bool SyncPlace(string place, IEnumerable<string> instanceIds)
        {
            if (!IsAvailable || string.IsNullOrEmpty(place)) return false;
            var wanted = new HashSet<string>();
            if (instanceIds != null)
                foreach (var id in instanceIds) if (!string.IsNullOrEmpty(id)) wanted.Add(id);

            var changes = new Dictionary<string, string>();
            foreach (var pet in store.OwnedPets)
            {
                if (string.IsNullOrEmpty(pet.InstanceId)) continue;
                bool want = wanted.Contains(pet.InstanceId);
                if (want && string.IsNullOrEmpty(pet.Assignment)) changes[pet.InstanceId] = place;
                else if (!want && pet.Assignment == place) changes[pet.InstanceId] = "";
            }
            return changes.Count == 0 || store.TrySetAssignments(changes);
        }

        /// <summary>경험치를 한 번에 더한다. 없는 펫 · 최대 레벨 펫 · 0 이하는 건너뛴다. 더할 것이 없으면 true.</summary>
        public bool AddExp(IReadOnlyDictionary<string, int> amounts)
        {
            if (!IsAvailable) return false;
            if (amounts == null) return true;
            var owned = new Dictionary<string, OwnedPet>();
            foreach (var p in store.OwnedPets) if (!string.IsNullOrEmpty(p.InstanceId)) owned[p.InstanceId] = p;

            var apply = new Dictionary<string, int>();
            foreach (var pair in amounts)
            {
                if (pair.Value <= 0 || pair.Key == null || !owned.TryGetValue(pair.Key, out var pet)) continue;
                if (pet.Level >= PetLevelTable.MaxLevel) continue;
                apply[pair.Key] = pair.Value;
            }
            return apply.Count == 0 || store.TryAddExp(apply);
        }
    }
}
