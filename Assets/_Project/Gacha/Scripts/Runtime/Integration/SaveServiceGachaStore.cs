using System;
using System.Collections.Generic;
using Gacha.Core;
using ProjectA.Core;
using ProjectA.Data.Save;
using ProjectA.Save;

namespace Gacha.Integration
{
    /// <summary>
    /// 게임 세이브(ProjectA SaveService)로 가챠 티켓과 펫을 읽고 바꾼다.
    /// 가챠 코드에서 팀 세이브 타입을 직접 쓰는 곳은 이 파일뿐이다.
    ///
    /// - 티켓: SaveData.inventory.items 의 itemId "ticket_gacha"
    /// - 보유 펫: SaveData.pets (PetState 1개 = 펫 1마리, instanceId로 같은 펫 여러 마리 구분)
    /// - 펫 관리 칸 수: SaveData.player.slots.petSlots
    /// - 숲으로 돌려보내기: SaveData.pets 에서 1마리 제거 (IPetRoster)
    /// - 펫 관리: PetState.level · exp, SaveData.player.gold(코인), 칸 해금 (IPetManageStore)
    /// - 광고 보상 하루 횟수: SaveData.adRewards (IAdRewardStore)
    ///
    /// SaveService에는 아이템 빼기·펫 추가 함수가 없어서 여기서 직접 바꾼다:
    /// 값 변경 → SaveService.Save() → 실패하면 바꾸기 전으로 되돌림 (레스토랑 SaveServiceInventoryStore와 같은 방식).
    /// 알려진 한계: SaveService의 변경 알림(Notify)이 private이라 부를 수 없다.
    /// 가챠는 별도 씬이라 로비는 돌아올 때 새로 읽으므로 문제없다.
    /// </summary>
    public class SaveServiceGachaStore : IGachaStore, IPetManageStore, IPetWorkStore, IAdRewardStore
    {
        private readonly SaveService save;
        private readonly Func<string> newInstanceId;

        public SaveServiceGachaStore(SaveService save, Func<string> newInstanceId = null)
        {
            this.save = save;
            this.newInstanceId = newInstanceId ?? (() => Guid.NewGuid().ToString("N"));
        }

        public bool IsAvailable => save != null && save.Data != null && !save.IsWriteBlocked;

        public int TicketCount => IsAvailable ? save.GetItemCount(GachaIds.TicketItemId) : 0;

        public int FreePetSlots
        {
            get
            {
                if (!IsAvailable) return 0;
                var data = save.Data;
                int owned = data.pets != null ? data.pets.Count : 0;
                return Math.Max(0, PetSlots - owned);
            }
        }

        public bool TryCommit(int ticketCost, IReadOnlyList<string> petIds)
        {
            if (!IsAvailable || petIds == null || ticketCost < 0) return false;
            foreach (var id in petIds) if (string.IsNullOrEmpty(id)) return false;
            if (TicketCount < ticketCost) return false;
            if (FreePetSlots < petIds.Count) return false;

            var data = save.Data;
            if (data.pets == null) data.pets = new List<PetState>();
            var items = data.inventory.items;

            // 되돌리기용 백업
            int petCountBefore = data.pets.Count;
            var ticket = items.Find(s => s != null && s.itemId == GachaIds.TicketItemId);
            int ticketBefore = ticket != null ? ticket.count : 0;
            int ticketIndex = ticket != null ? items.IndexOf(ticket) : -1;

            if (ticketCost > 0)
            {
                ticket.count -= ticketCost;
                if (ticket.count <= 0) items.Remove(ticket);
            }
            foreach (var id in petIds)
                data.pets.Add(new PetState { instanceId = newInstanceId(), petId = id, level = 1, assignment = "" });

            if (save.Save()) return true;

            data.pets.RemoveRange(petCountBefore, data.pets.Count - petCountBefore);
            if (ticket != null)
            {
                ticket.count = ticketBefore;
                if (!items.Contains(ticket)) items.Insert(Math.Min(ticketIndex, items.Count), ticket);
            }
            return false;
        }

        public bool TryAddTickets(int amount)
        {
            if (!IsAvailable || amount <= 0) return false;
            var items = save.Data.inventory.items;
            var ticket = items.Find(s => s != null && s.itemId == GachaIds.TicketItemId);
            bool created = ticket == null;
            int before = created ? 0 : ticket.count;
            if (created)
            {
                ticket = new ItemStack { itemId = GachaIds.TicketItemId, count = 0 };
                items.Add(ticket);
            }
            ticket.count = (int)Math.Min((long)before + amount, int.MaxValue);

            if (save.Save()) return true;

            if (created) items.Remove(ticket);
            else ticket.count = before;
            return false;
        }

        public int AdRewardsToday(string placementId, int today)
        {
            var state = FindAdState(placementId);
            return state != null ? AdRewardRules.CountToday(state.dayKey, state.count, today) : 0;
        }

        /// <summary>
        /// 광고 보상: 티켓 +tickets, 오늘 횟수 +1을 한 번의 Save()로 저장한다.
        /// 저장에 실패하면 티켓 · 횟수를 모두 바꾸기 전으로 되돌린다.
        /// </summary>
        public bool TryClaimAdReward(string placementId, int today, int tickets, int dailyLimit)
        {
            if (!IsAvailable || string.IsNullOrEmpty(placementId) || today <= 0 || tickets <= 0 || dailyLimit <= 0)
                return false;

            var data = save.Data;
            if (data.adRewards == null) data.adRewards = new List<AdRewardState>();
            var state = FindAdState(placementId);
            int watched = state != null ? AdRewardRules.CountToday(state.dayKey, state.count, today) : 0;
            if (watched >= dailyLimit) return false;

            var items = data.inventory.items;
            var ticket = items.Find(s => s != null && s.itemId == GachaIds.TicketItemId);

            // 되돌리기용 백업
            bool stateCreated = state == null;
            int dayBefore = stateCreated ? 0 : state.dayKey;
            int countBefore = stateCreated ? 0 : state.count;
            bool ticketCreated = ticket == null;
            int ticketBefore = ticketCreated ? 0 : ticket.count;

            if (stateCreated)
            {
                state = new AdRewardState { placementId = placementId };
                data.adRewards.Add(state);
            }
            if (ticketCreated)
            {
                ticket = new ItemStack { itemId = GachaIds.TicketItemId, count = 0 };
                items.Add(ticket);
            }
            ticket.count = (int)Math.Min((long)ticketBefore + tickets, int.MaxValue);
            state.dayKey = AdRewardRules.NextStoredDay(dayBefore, today);
            state.count = watched + 1;

            if (save.Save()) return true;

            if (stateCreated) data.adRewards.Remove(state);
            else
            {
                state.dayKey = dayBefore;
                state.count = countBefore;
            }
            if (ticketCreated) items.Remove(ticket);
            else ticket.count = ticketBefore;
            return false;
        }

        /// <summary>개발용: 광고 보상 하루 횟수를 모두 지운다 (에디터 메뉴).</summary>
        public bool TryResetAdRewards()
        {
            if (!IsAvailable) return false;
            var data = save.Data;
            if (data.adRewards == null) data.adRewards = new List<AdRewardState>();
            var before = new List<AdRewardState>(data.adRewards);
            data.adRewards.Clear();
            if (save.Save()) return true;
            data.adRewards.AddRange(before);
            return false;
        }

        private AdRewardState FindAdState(string placementId)
        {
            if (!IsAvailable || string.IsNullOrEmpty(placementId) || save.Data.adRewards == null) return null;
            return save.Data.adRewards.Find(a => a != null && a.placementId == placementId);
        }

        public int PetSlots
        {
            get
            {
                if (!IsAvailable) return 0;
                var data = save.Data;
                return data.player != null && data.player.slots != null ? data.player.slots.petSlots : 0;
            }
        }

        public IReadOnlyList<OwnedPet> OwnedPets
        {
            get
            {
                var list = new List<OwnedPet>();
                if (!IsAvailable || save.Data.pets == null) return list;
                foreach (var p in save.Data.pets)
                    if (p != null) list.Add(new OwnedPet(p.instanceId, p.petId, p.level, p.assignment, p.exp));
                return list;
            }
        }

        /// <summary>숲으로 돌려보내기: 펫 1마리를 빼고 저장한다. 저장에 실패하면 같은 자리에 되돌린다.</summary>
        public bool TryRemovePet(string instanceId)
        {
            if (!IsAvailable || string.IsNullOrEmpty(instanceId) || save.Data.pets == null) return false;
            var pets = save.Data.pets;
            int index = pets.FindIndex(p => p != null && p.instanceId == instanceId);
            if (index < 0) return false;

            var removed = pets[index];
            pets.RemoveAt(index);
            if (save.Save()) return true;

            pets.Insert(Math.Min(index, pets.Count), removed);
            return false;
        }

        public int Gold => IsAvailable && save.Data.player != null ? save.Data.player.gold : 0;

        public bool TrySetGrowth(string instanceId, int level, int exp)
        {
            if (!IsAvailable || string.IsNullOrEmpty(instanceId) || save.Data.pets == null) return false;
            var pet = save.Data.pets.Find(p => p != null && p.instanceId == instanceId);
            if (pet == null) return false;

            int levelBefore = pet.level, expBefore = pet.exp;
            pet.level = Math.Max(1, level);
            pet.exp = Math.Max(0, exp);
            if (save.Save()) return true;

            pet.level = levelBefore;
            pet.exp = expBefore;
            return false;
        }

        public bool TryUnlockSlot(int cost)
        {
            if (!IsAvailable || cost < 0) return false;
            var data = save.Data;
            if (data.player == null || data.player.slots == null || data.player.gold < cost) return false;

            data.player.gold -= cost;
            data.player.slots.petSlots += 1;
            if (save.Save()) return true;

            data.player.gold += cost;
            data.player.slots.petSlots -= 1;
            return false;
        }

        /// <summary>배치를 한 번에 바꾼다 (레스토랑 · 농장 배치). 저장에 실패하면 모두 되돌린다.</summary>
        public bool TrySetAssignments(IReadOnlyDictionary<string, string> changes)
        {
            if (!IsAvailable || changes == null || save.Data.pets == null) return false;
            if (changes.Count == 0) return true;
            var before = new Dictionary<PetState, string>();
            foreach (var p in save.Data.pets)
            {
                if (p == null || p.instanceId == null || !changes.TryGetValue(p.instanceId, out var place)) continue;
                before[p] = p.assignment;
                p.assignment = place ?? "";
            }
            if (before.Count == 0) return false;
            if (save.Save()) return true;
            foreach (var pair in before) pair.Key.assignment = pair.Value;
            return false;
        }

        /// <summary>여러 펫에 경험치를 한 번에 더한다 (일한 경험치). 저장에 실패하면 모두 되돌린다.</summary>
        public bool TryAddExp(IReadOnlyDictionary<string, int> amounts)
        {
            if (!IsAvailable || amounts == null || save.Data.pets == null) return false;
            if (amounts.Count == 0) return true;
            var before = new Dictionary<PetState, int>();
            foreach (var p in save.Data.pets)
            {
                if (p == null || p.instanceId == null || !amounts.TryGetValue(p.instanceId, out var add) || add <= 0) continue;
                before[p] = p.exp;
                long exp = (long)p.exp + add;
                p.exp = exp > int.MaxValue ? int.MaxValue : (int)exp;
            }
            if (before.Count == 0) return false;
            if (save.Save()) return true;
            foreach (var pair in before) pair.Key.exp = pair.Value;
            return false;
        }

        /// <summary>개발용: 모든 펫에 경험치를 더한다 (에디터 메뉴). 최대 레벨 펫은 건너뛴다.</summary>
        public bool TryAddExpToAll(int amount)
        {
            if (!IsAvailable || amount <= 0 || save.Data.pets == null) return false;
            var before = new List<int>();
            foreach (var p in save.Data.pets) before.Add(p != null ? p.exp : 0);
            foreach (var p in save.Data.pets)
                if (p != null && p.level < PetLevelTable.MaxLevel) p.exp += amount;
            if (save.Save()) return true;
            for (int i = 0; i < save.Data.pets.Count; i++)
                if (save.Data.pets[i] != null) save.Data.pets[i].exp = before[i];
            return false;
        }

        /// <summary>개발용: 골드를 더한다 (에디터 메뉴).</summary>
        public bool TryAddGold(int amount)
        {
            return IsAvailable && amount > 0 && save.AddGold(amount);
        }

        /// <summary>개발용: 보유 펫을 모두 지운다 (에디터 메뉴 "펫 비우기").</summary>
        public bool TryClearPets()
        {
            if (!IsAvailable) return false;
            var data = save.Data;
            if (data.pets == null) data.pets = new List<PetState>();
            var before = new List<PetState>(data.pets);
            data.pets.Clear();
            if (save.Save()) return true;
            data.pets.AddRange(before);
            return false;
        }

        /// <summary>개발용: 시작 펫이 없는 예전 세이브에 시작 펫을 넣는다. 이미 펫이 있으면 아무것도 안 한다.</summary>
        public bool TryGrantStarterPets()
        {
            if (!IsAvailable) return false;
            var data = save.Data;
            if (data.pets == null) data.pets = new List<PetState>();
            if (data.pets.Count > 0) return false;
            SaveData.AddStarterPets(data);
            if (save.Save()) return true;
            data.pets.Clear();
            return false;
        }
    }

    /// <summary>가챠 씬이 쓸 저장소를 고르고, 팀 세션(GameSession)에 필요한 것만 대신 부른다.</summary>
    public static class GachaStoreFactory
    {
        /// <summary>
        /// 게임 세이브가 있으면 연다. 아직 안 불러왔으면 여기서 불러온다.
        /// 세이브가 없거나(캐릭터를 만들기 전) 손상됐으면 false.
        /// </summary>
        public static bool TryOpen(out SaveServiceGachaStore store)
        {
            store = null;
            var save = GameSession.GetOrCreateSave();
            if (save.Status == SaveLoadStatus.NotLoaded) save.Load();
            if (save.Status != SaveLoadStatus.Loaded) return false;

            var s = new SaveServiceGachaStore(save);
            if (!s.IsAvailable) return false;
            store = s;
            return true;
        }

        public static string LastError => GameSession.GetOrCreateSave().LastError;

        /// <summary>Entry 씬을 열면 타이틀 대신 로비로 가게 한다 (뒤로 가기 버튼).</summary>
        public static void RequestLobbyOnNextEntry() => GameSession.RequestLobbyOnNextEntry();
    }
}
