using System;
using ProjectA.Data.Save;

namespace ProjectA.Save
{
    public enum SaveLoadStatus { NotLoaded, NoData, Loaded, Corrupted }

    public enum PurchaseResult { Success, InvalidRequest, NotEnoughGold, SaveFailed }

    /// <summary>
    /// 저장 데이터의 유일한 소유자. UI는 이 서비스를 통해서만 진행 상태를 읽고 바꾼다.
    /// 값이 바뀌면 DataChanged 이벤트로 알린다(UI는 이벤트 기반으로 갱신).
    /// 손상된 데이터를 불러온 경우 쓰기를 차단하여 자동으로 덮어쓰지 않는다.
    /// </summary>
    public class SaveService
    {
        private readonly ISaveStore store;
        private string corruptedRaw;

        public SaveData Data { get; private set; }
        public SaveLoadStatus Status { get; private set; } = SaveLoadStatus.NotLoaded;
        public string LastError { get; private set; }

        /// <summary>손상 데이터가 감지되어 쓰기가 막힌 상태인지.</summary>
        public bool IsWriteBlocked => Status == SaveLoadStatus.Corrupted;

        public event Action<SaveData> DataChanged;

        public SaveService(ISaveStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>저장소에서 불러온다. 데이터가 없으면 메모리에 새 데이터를 준비한다(아직 쓰지 않음).</summary>
        public SaveLoadStatus Load()
        {
            LastError = null;
            corruptedRaw = null;

            if (!store.HasData())
            {
                Data = SaveData.CreateNew();
                Status = SaveLoadStatus.NoData;
                return Status;
            }

            if (!store.TryRead(out string raw, out string readError))
            {
                LastError = readError;
                Data = null;
                Status = SaveLoadStatus.Corrupted;
                return Status;
            }

            if (SaveSerializer.TryDeserialize(raw, out SaveData data, out string error))
            {
                Data = data;
                Status = SaveLoadStatus.Loaded;
            }
            else
            {
                corruptedRaw = raw;
                LastError = error;
                Data = null;
                Status = SaveLoadStatus.Corrupted;
            }
            return Status;
        }

        /// <summary>현재 데이터를 저장한다. 손상 상태이거나 데이터가 없으면 쓰지 않는다.</summary>
        public bool Save()
        {
            if (IsWriteBlocked)
            {
                LastError = "손상된 저장 데이터가 있어 저장하지 않았습니다.";
                return false;
            }
            if (Data == null)
            {
                LastError = "저장할 데이터가 없습니다.";
                return false;
            }

            Data.saveVersion = SaveData.CurrentVersion;
            Data.lastSavedUnixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string raw = SaveSerializer.Serialize(Data);
            if (!store.TryWrite(raw, out string error))
            {
                LastError = error;
                return false;
            }
            if (Status == SaveLoadStatus.NoData) Status = SaveLoadStatus.Loaded;
            LastError = null;
            return true;
        }

        /// <summary>
        /// 사용자가 명시적으로 선택했을 때만 호출: 손상 원본을 백업 키에 보관하고 새 데이터로 시작한다.
        /// </summary>
        public bool ResetCorruptedData()
        {
            if (Status != SaveLoadStatus.Corrupted) return false;
            if (corruptedRaw != null && !store.TryBackup(corruptedRaw, out string backupError))
            {
                LastError = backupError;
                return false;
            }
            store.Delete();
            corruptedRaw = null;
            Data = SaveData.CreateNew();
            Status = SaveLoadStatus.NoData;
            LastError = null;
            Notify();
            return true;
        }

        /// <summary>개발/테스트용: 저장 데이터를 완전히 삭제한다.</summary>
        public void DeleteAll()
        {
            store.Delete();
            corruptedRaw = null;
            Data = SaveData.CreateNew();
            Status = SaveLoadStatus.NoData;
            LastError = null;
            Notify();
        }

        // ---------- 진행 상태 변경 (변경 → 저장 → 이벤트) ----------

        public bool CompletePrologue()
        {
            if (Data == null) return false;
            Data.prologueCompleted = true;
            return Commit();
        }

        public bool CompleteProfile(Gender gender, string nickname)
        {
            if (Data == null || gender == Gender.None) return false;
            if (!NicknameValidator.Validate(nickname, out string normalized, out string error))
            {
                LastError = error;
                return false;
            }
            bool firstTime = !Data.profileComplete;
            Data.player.gender = gender;
            Data.player.nickname = normalized;
            Data.profileComplete = true;
            if (firstTime) SaveData.AddStarterItems(Data); // 새 게임 시작 작물 (토마토·감자 20개씩)
            return Commit();
        }

        public bool ChangeNickname(string nickname)
        {
            if (Data == null) return false;
            if (!NicknameValidator.Validate(nickname, out string normalized, out string error))
            {
                LastError = error;
                return false;
            }
            string before = Data.player.nickname;
            Data.player.nickname = normalized;
            if (Commit()) return true;
            Data.player.nickname = before; // 저장 실패 시 메모리 값도 되돌린다
            return false;
        }

        /// <summary>로비 캐릭터 ID만 바꾼다. 보유 여부 확인은 캐릭터 공급자가 한다.</summary>
        public bool SetLobbyCharacter(string characterId)
        {
            if (Data == null || string.IsNullOrEmpty(characterId)) return false;
            string before = Data.lobbyCharacterId;
            Data.lobbyCharacterId = characterId;
            if (Commit()) return true;
            Data.lobbyCharacterId = before;
            return false;
        }

        public bool AddGold(int amount)
        {
            if (Data == null || amount == 0) return false;
            long next = (long)Data.player.gold + amount;
            if (next < 0) return false;
            Data.player.gold = (int)Math.Min(next, int.MaxValue);
            return Commit();
        }

        /// <summary>인벤토리에 있는 아이템 개수. 없으면 0.</summary>
        public int GetItemCount(string itemId)
        {
            if (Data == null || string.IsNullOrEmpty(itemId)) return 0;
            var stack = Data.inventory.items.Find(s => s.itemId == itemId);
            return stack != null ? stack.count : 0;
        }

        /// <summary>
        /// 코인(gold)으로 아이템을 산다: 코인 확인 → 차감 → 인벤토리 추가 → 저장 → 이벤트.
        /// 코인이 부족하면 아무것도 바꾸지 않는다. 저장에 실패하면 메모리 값도 되돌린다.
        /// </summary>
        public PurchaseResult Purchase(string itemId, int unitPrice, int quantity)
        {
            if (Data == null || string.IsNullOrEmpty(itemId) || unitPrice < 0 || quantity <= 0)
                return PurchaseResult.InvalidRequest;
            if (IsWriteBlocked) return PurchaseResult.SaveFailed;

            long total = (long)unitPrice * quantity;
            if (total > Data.player.gold) return PurchaseResult.NotEnoughGold;

            int goldBefore = Data.player.gold;
            var items = Data.inventory.items;
            var stack = items.Find(s => s.itemId == itemId);
            bool created = stack == null;
            int countBefore = created ? 0 : stack.count;
            if (created)
            {
                stack = new ItemStack { itemId = itemId, count = 0 };
                items.Add(stack);
            }

            Data.player.gold = (int)(goldBefore - total);
            stack.count = (int)Math.Min((long)countBefore + quantity, int.MaxValue);

            if (!Save())
            {
                Data.player.gold = goldBefore;
                if (created) items.Remove(stack);
                else stack.count = countBefore;
                return PurchaseResult.SaveFailed;
            }
            Notify();
            return PurchaseResult.Success;
        }

        public bool AddExp(int amount)
        {
            if (Data == null || amount <= 0) return false;
            var p = Data.player;
            p.exp += amount;
            while (p.exp >= PlayerState.ExpToNextLevel(p.masteryLevel))
            {
                p.exp -= PlayerState.ExpToNextLevel(p.masteryLevel);
                p.masteryLevel++;
            }
            return Commit();
        }

        private bool Commit()
        {
            bool ok = Save();
            Notify();
            return ok;
        }

        private void Notify() => DataChanged?.Invoke(Data);
    }
}
