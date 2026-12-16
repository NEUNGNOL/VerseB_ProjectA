using System.Collections.Generic;
using Farm.Data;
using Farm.UI;
using Gacha.Core;
using Gacha.Integration;
using UnityEngine;

namespace Farm.Integration
{
    /// <summary>
    /// 레스토랑 ↔ 가챠 펫 (게임 세이브의 pets) 연결. 레스토랑 코드에서 가챠 타입을 직접 쓰는 곳은 이 파일뿐이다.
    /// - 영업 준비 화면 펫 카드: 보유 펫 (이름 · 그림 · 속성 · 레벨). 농장에 배치된 펫은 '농장 배치 중'.
    /// - 주방에 배치한 펫은 세이브 assignment = "kitchen" → 펫 관리 화면에 '일하는 중 · 주방', 돌려보내기 막힘.
    /// - 일한 경험치 (노션 메인 시스템 3-4): 조리 · 재료 채우기 1회당 5, 좋아하는 일 +20%, 싫어하는 일 −20%.
    ///   하루 정산을 반영할 때(다음 날 · 로비로) 한 번에 저장한다.
    /// </summary>
    public class GamePetRoster
    {
        private readonly GachaDatabase database;
        private readonly SaveServiceGachaStore store;
        private readonly PetWorkService work;
        private readonly Dictionary<string, string> petIdOf = new Dictionary<string, string>();
        private readonly Dictionary<string, Dictionary<PetWork, int>> tasks = new Dictionary<string, Dictionary<PetWork, int>>();

        private GamePetRoster(GachaDatabase database, SaveServiceGachaStore store)
        {
            this.database = database;
            this.store = store;
            work = new PetWorkService(store);
        }

        /// <summary>게임 세이브와 펫 DB가 있으면 연다. 없으면 false (레스토랑 씬만 바로 플레이할 때 → 임시 펫 목록).</summary>
        /// <param name="databaseAsset">GachaDatabase 에셋 (라우터는 가챠 타입을 몰라도 되게 ScriptableObject로 받는다).</param>
        public static bool TryOpen(ScriptableObject databaseAsset, out GamePetRoster roster)
        {
            roster = null;
            var database = databaseAsset as GachaDatabase;
            if (database == null) return false;
            if (!GachaStoreFactory.TryOpen(out var store)) return false;
            roster = new GamePetRoster(database, store);
            return true;
        }

        public static string LastError => GachaStoreFactory.LastError;

        /// <summary>영업 준비 화면에 넣을 펫 목록 (얻은 순서).</summary>
        public List<PrepScreenView.PetInfo> BuildPetInfos(int specialtyAccuracy, int refillBonus, int cookingSpeedBonus)
        {
            var list = new List<PrepScreenView.PetInfo>();
            petIdOf.Clear();
            foreach (var pet in store.OwnedPets)
            {
                var def = database.Get(pet.PetId);
                if (def == null || string.IsNullOrEmpty(pet.InstanceId)) continue; // DB에서 빠진 펫은 보여 주지 않는다
                petIdOf[pet.InstanceId] = pet.PetId;
                int accuracy = database.RestaurantAccuracyOf(def.Grade);
                int tier = PetWorkProgress.Tier(pet.Level);
                bool cooks = false, refills = false;
                foreach (var task in def.GoodAt)
                {
                    cooks |= task == PetWork.Cooking;
                    refills |= task == PetWork.Refilling;
                }
                int expert = Mathf.Max(accuracy, specialtyAccuracy);
                list.Add(new PrepScreenView.PetInfo
                {
                    instanceId = pet.InstanceId,
                    displayName = def.DisplayName,
                    element = (Element)(int)def.MainElement, // 번호를 같게 맞춰 둠 (PetElement 주석)
                    level = pet.Level,
                    cookingAccuracy = cooks ? expert : accuracy,
                    refillAccuracy = refills ? Mathf.Min(100, expert + tier * refillBonus) : accuracy,
                    cookingSpeedPercent = cooks ? tier * cookingSpeedBonus : 0,
                    icon = def.Icon,
                    atFarm = pet.Assignment == PetPlaces.Farm,
                });
            }
            return list;
        }

        /// <summary>주방에 배치된 펫을 세이브에 맞춘다 (배치가 바뀔 때마다).</summary>
        public bool SyncKitchen(IEnumerable<string> instanceIds)
        {
            bool ok = work.SyncPlace(PetPlaces.Kitchen, instanceIds);
            if (!ok) Debug.LogWarning($"[Restaurant] 주방 배치를 게임 세이브에 저장하지 못했어요: {LastError}");
            return ok;
        }

        /// <summary>조리 1회 (프라이팬 펫).</summary>
        public void RecordCooking(string instanceId) => Record(instanceId, PetWork.Cooking);

        /// <summary>재료 채우기 1회 (트레이 펫).</summary>
        public void RecordRefill(string instanceId) => Record(instanceId, PetWork.Refilling);

        private void Record(string instanceId, PetWork job)
        {
            if (string.IsNullOrEmpty(instanceId)) return;
            if (!tasks.TryGetValue(instanceId, out var byWork)) tasks[instanceId] = byWork = new Dictionary<PetWork, int>();
            byWork.TryGetValue(job, out var n);
            byWork[job] = n + 1;
        }

        /// <summary>오늘 일한 만큼 경험치를 더하고 저장한다. 저장에 실패하면 기록을 남겨 다음에 다시 시도한다.</summary>
        public bool CommitWorkExp()
        {
            if (tasks.Count == 0) return true;
            var amounts = new Dictionary<string, int>();
            var lines = new List<string>();
            foreach (var pair in tasks)
            {
                var def = petIdOf.TryGetValue(pair.Key, out var petId) ? database.Get(petId) : null;
                if (def == null) continue;
                int total = 0;
                foreach (var w in pair.Value)
                    total += PetWorkExp.For(PetWorkExp.PerRestaurantTask, w.Key, w.Value, def.Likes, def.Dislikes);
                if (total <= 0) continue;
                amounts[pair.Key] = total;
                lines.Add($"{def.DisplayName} +{total}");
            }
            bool ok = work.AddExp(amounts);
            if (ok)
            {
                tasks.Clear();
                if (lines.Count > 0) RestaurantLog.Info($"[Restaurant] 일한 펫 경험치 · {string.Join(", ", lines)}");
            }
            else Debug.LogWarning($"[Restaurant] 펫 경험치를 저장하지 못했어요: {LastError}");
            return ok;
        }
    }
}
