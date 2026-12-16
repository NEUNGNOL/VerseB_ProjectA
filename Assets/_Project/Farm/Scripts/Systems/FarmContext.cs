using System;
using System.Collections.Generic;
using System.Linq;
using ProjectA.Data.Save;
using ProjectA.Save;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 시스템이 함께 쓰는 데이터 묶음 (모든 페이지 공용 하나).
    /// - 공용 저장(SaveData: 코인·씨앗·재료·펫 목록)과 농장 저장(FarmSaveData: 밭 상태)을 같이 들고 있다.
    /// - Commit: 두 데이터를 바꾼 뒤 한 번에 저장하고, 실패하면 둘 다 바꾸기 전으로 되돌린다 (코인·씨앗·수확물 중복/유실 방지).
    /// </summary>
    public class FarmContext
    {
        /// <summary>PetState.assignment 값: 농장에 배치됨</summary>
        public const string FarmAssignment = "farm";

        public SaveService Save { get; }
        public SaveData Main => Save.Data;
        public FarmSaveData Farm { get; }
        public FarmDatabase Db { get; }
        public SeedDatabase Seeds { get; }
        public string LastError { get; private set; }
        public long Now => clock();

        /// <summary>저장에 성공한 변경이 있을 때 (UI 갱신용)</summary>
        public event Action Changed;

        private readonly IFarmSaveStore store;
        private readonly Func<long> clock;

        public FarmContext(SaveService save, IFarmSaveStore store, FarmDatabase db, SeedDatabase seeds, Func<long> clock = null)
        {
            Save = save;
            this.store = store;
            Db = db;
            Seeds = seeds;
            this.clock = clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Farm = Load(store);
            SyncFields();
        }

        private static FarmSaveData Load(IFarmSaveStore store)
        {
            FarmSaveData data = null;
            string raw = store?.Read();
            if (!string.IsNullOrEmpty(raw))
            {
                try { data = JsonUtility.FromJson<FarmSaveData>(raw); }
                catch (Exception e) { Debug.LogWarning("[Farm] 농장 저장 데이터를 읽지 못해 새로 만듭니다: " + e.Message); }
            }
            data ??= new FarmSaveData();
            data.EnsureDefaults();
            return data;
        }

        /// <summary>Master에 있는 밭마다 저장 칸이 있게 한다 (새로 추가된 밭은 초기 해금 값으로).</summary>
        public void SyncFields()
        {
            if (Db == null) return;
            foreach (var (_, def) in Db.AllFields())
                if (Farm.Get(def.fieldId) == null)
                    Farm.fields.Add(new FieldSave { fieldId = def.fieldId, unlocked = def.initiallyUnlocked });
        }

        /// <summary>
        /// mutate가 true를 돌려주면 저장한다. mutate가 false이거나 저장이 실패하면 공용·농장 데이터를 모두 되돌린다.
        /// </summary>
        public bool Commit(Func<bool> mutate)
        {
            LastError = null;
            if (Main == null) { LastError = "저장 데이터가 없어요."; return false; }
            string mainBefore = JsonUtility.ToJson(Main);
            string farmBefore = JsonUtility.ToJson(Farm);
            bool ok;
            try { ok = mutate(); }
            catch (Exception e) { Debug.LogException(e); ok = false; LastError = e.Message; }
            if (!ok) { Restore(mainBefore, farmBefore); return false; }

            store?.Stage(JsonUtility.ToJson(Farm));
            if (!Save.Save())
            {
                LastError = Save.LastError ?? "저장에 실패했어요.";
                Restore(mainBefore, farmBefore);
                store?.Stage(farmBefore);
                return false;
            }
            Changed?.Invoke();
            return true;
        }

        private void Restore(string mainJson, string farmJson)
        {
            JsonUtility.FromJsonOverwrite(mainJson, Main);
            Main.EnsureDefaults();
            JsonUtility.FromJsonOverwrite(farmJson, Farm);
            Farm.EnsureDefaults();
        }

        /// <summary>저장 없이 UI만 다시 그리게 한다 (시간이 지나 완료된 밭 등).</summary>
        public void NotifyChanged() => Changed?.Invoke();

        // ---------------------------------------------------------------- 밭
        public FieldSave Field(string fieldId) => Farm.Get(fieldId);

        public bool IsUnlocked(string fieldId) => Farm.Get(fieldId)?.unlocked == true;

        /// <summary>해금된 밭 수 = 배치할 수 있는 펫 수 (농장 전체 별도 제한 없음).</summary>
        public int UnlockedFieldCount => Db == null ? 0 : Db.AllFields().Count(x => IsUnlocked(x.field.fieldId));

        public int PlacedPetCount => Farm.fields.Count(f => f.HasPet && Db != null && Db.TryGetField(f.fieldId, out _, out _));

        // ---------------------------------------------------------------- 펫
        public IEnumerable<PetState> OwnedPets => Main.pets.Where(p => p != null && !string.IsNullOrEmpty(p.instanceId));

        public PetState GetPet(string instanceId) =>
            string.IsNullOrEmpty(instanceId) ? null : Main.pets.Find(p => p != null && p.instanceId == instanceId);

        public FarmPetProfile Profile(PetState pet) => pet == null || Db == null ? null : Db.GetPet(pet.petId);

        /// <summary>화면에 보여 줄 펫 정보 (가챠 데이터 기준 + 농장 프로필). 모르는 펫이면 null.</summary>
        public FarmPetInfo PetInfo(PetState pet) => pet == null || Db == null ? null : Db.GetPetInfo(pet.petId);

        /// <summary>펫 이름 (모르는 펫이면 petId).</summary>
        public string PetName(PetState pet) => PetInfo(pet)?.DisplayName ?? pet?.petId;

        /// <summary>농장이 아닌 곳(레스토랑 등)에 배치된 펫인지</summary>
        public static bool IsAssignedElsewhere(PetState pet) =>
            pet != null && !string.IsNullOrEmpty(pet.assignment) && pet.assignment != FarmAssignment;

        /// <summary>펫 종류(petId)의 새 개체를 만든다 (같은 종류 여러 마리 구분).</summary>
        public PetState GrantPet(string petId)
        {
            int n = 1;
            string id;
            do id = $"{petId}_{n++:00}"; while (GetPet(id) != null);
            var pet = new PetState { instanceId = id, petId = petId, level = 1 };
            Main.pets.Add(pet);
            return pet;
        }

        // ---------------------------------------------------------------- 인벤토리 (씨앗·수확물, 공용 inventory.items)
        public int ItemCount(string itemId) => SeedInventory.GetCount(Main, itemId);

        public void AddItem(string itemId, int amount)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return;
            var stack = Main.inventory.items.Find(s => s != null && s.itemId == itemId);
            if (stack == null) Main.inventory.items.Add(stack = new ItemStack { itemId = itemId, count = 0 });
            stack.count = (int)Math.Min((long)stack.count + amount, int.MaxValue);
        }

        public bool TakeItem(string itemId, int amount)
        {
            if (amount <= 0 || ItemCount(itemId) < amount) return false;
            int left = amount;
            foreach (var s in Main.inventory.items)
            {
                if (s == null || s.itemId != itemId || s.count <= 0) continue;
                int take = Math.Min(s.count, left);
                s.count -= take;
                left -= take;
                if (left == 0) break;
            }
            Main.inventory.items.RemoveAll(s => s != null && s.itemId == itemId && s.count <= 0);
            return true;
        }
    }
}
