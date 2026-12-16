using System;
using System.Collections.Generic;

namespace ProjectA.Data.Save
{
    public enum Gender { None = 0, Male = 1, Female = 2 }

    /// <summary>
    /// 플레이어 진행 상태 전체. JsonUtility로 직렬화되므로 Dictionary/프로퍼티 대신 public 필드와 List만 사용한다.
    /// Master 데이터는 ID(string)로만 참조한다.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>현재 저장 데이터 버전. 구조가 바뀌면 올리고 SaveMigrator에 변환을 추가한다.</summary>
        public const int CurrentVersion = 1;

        public int saveVersion = CurrentVersion;
        public int currentDay = 1;
        public bool prologueCompleted;
        public bool profileComplete;
        public long createdUnixTime;
        public long lastSavedUnixTime;

        public PlayerState player = new PlayerState();
        public InventoryState inventory = new InventoryState();
        public List<KnowledgeState> knowledge = new List<KnowledgeState>();
        public List<PetState> pets = new List<PetState>();
        public List<KitchenPlacement> kitchenPlacements = new List<KitchenPlacement>();
        public List<RecipeFame> recipeFame = new List<RecipeFame>();
        public List<FarmPlotState> farmPlots = new List<FarmPlotState>();
        public List<ResidentState> residents = new List<ResidentState>();

        /// <summary>획득한 캐릭터 ID 목록(CharacterData ID). 지식팩토리가 채운다. 가데이터는 여기에 쓰지 않는다.</summary>
        public List<string> ownedCharacterIds = new List<string>();
        /// <summary>로비에 세운 캐릭터 ID. 비어 있으면 기본 캐릭터.</summary>
        public string lobbyCharacterId = "";

        /// <summary>
        /// 새 게임 때 펫 관리 칸에 넣어 주는 시작 펫 (노션 '컨텐츠 리스트 - 펫': 화롱 · 포포 · 모찌).
        /// ID는 가챠 펫 데이터(Assets/_Project/Gacha/Data/Pets)의 ID와 같다.
        /// </summary>
        public static readonly string[] StarterPetIds = { "pet_hwarong", "pet_popo", "pet_mochi" };

        /// <summary>시작 펫을 pets 목록에 추가한다.</summary>
        public static void AddStarterPets(SaveData data)
        {
            if (data == null) return;
            data.pets ??= new List<PetState>();
            foreach (var petId in StarterPetIds)
                data.pets.Add(new PetState { instanceId = Guid.NewGuid().ToString("N"), petId = petId });
        }

        /// <summary>
        /// 처음 캐릭터를 만들 때 창고에 넣어 주는 작물. 농사로 작물을 모으기 전에도 레스토랑을 열 수 있게 한다.
        /// ID는 재료(IngredientData)의 창고 아이템 ID와 같다.
        /// </summary>
        public static readonly (string itemId, int count)[] StarterItems = { ("ing_tomato", 20), ("ing_potato", 20) };

        /// <summary>시작 작물을 inventory에 더한다 (이미 있으면 개수를 더한다).</summary>
        public static void AddStarterItems(SaveData data)
        {
            if (data == null) return;
            data.inventory ??= new InventoryState();
            data.inventory.items ??= new List<ItemStack>();
            foreach (var (itemId, count) in StarterItems)
            {
                var stack = data.inventory.items.Find(s => s.itemId == itemId);
                if (stack != null) stack.count += count;
                else data.inventory.items.Add(new ItemStack { itemId = itemId, count = count });
            }
        }

        public static SaveData CreateNew()
        {
            var data = new SaveData { createdUnixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds() };
            for (int i = 0; i < data.player.slots.farmPlotSlots; i++)
                data.farmPlots.Add(new FarmPlotState { plotIndex = i });
            AddStarterPets(data);
            return data;
        }

        /// <summary>역직렬화 후 누락된 참조형 필드를 채운다(구버전/부분 손상 방어).</summary>
        public void EnsureDefaults()
        {
            player ??= new PlayerState();
            player.slots ??= new PlayerSlots();
            inventory ??= new InventoryState();
            inventory.items ??= new List<ItemStack>();
            knowledge ??= new List<KnowledgeState>();
            pets ??= new List<PetState>();
            kitchenPlacements ??= new List<KitchenPlacement>();
            recipeFame ??= new List<RecipeFame>();
            farmPlots ??= new List<FarmPlotState>();
            residents ??= new List<ResidentState>();
            ownedCharacterIds ??= new List<string>();
            lobbyCharacterId ??= "";
            if (currentDay < 1) currentDay = 1;
            if (player.masteryLevel < 1) player.masteryLevel = 1;
            // 처음 열려 있는 펫 칸은 9칸 (노션 '시스템 디자인 - 펫 관리'). 8칸이던 예전 세이브도 9칸으로 맞춘다.
            if (player.slots.petSlots < PlayerSlots.DefaultPetSlots) player.slots.petSlots = PlayerSlots.DefaultPetSlots;
        }
    }

    [Serializable]
    public class PlayerState
    {
        public string nickname = "";
        public Gender gender = Gender.None;
        /// <summary>숙련도 레벨(플레이어 레벨).</summary>
        public int masteryLevel = 1;
        public int exp;
        /// <summary>새 게임 시작 코인. 이미 있는 세이브의 코인은 바뀌지 않는다.</summary>
        public const int StartingGold = 1000;
        public int gold = StartingGold;
        public PlayerSlots slots = new PlayerSlots();

        /// <summary>다음 레벨까지 필요한 경험치.</summary>
        public static int ExpToNextLevel(int level) => 100 * Math.Max(1, level);
    }

    [Serializable]
    public class PlayerSlots
    {
        public int farmPlotSlots = 4;
        /// <summary>처음 열려 있는 펫 관리 칸 수 (노션 '시스템 디자인 - 펫 관리': 9개 세트 한 페이지).</summary>
        public const int DefaultPetSlots = 9;

        public int petSlots = DefaultPetSlots;
        public int kitchenStationSlots = 2;
        public int recipeSlots = 12;
        public int inventorySlots = 30;
    }

    [Serializable]
    public class InventoryState
    {
        public List<ItemStack> items = new List<ItemStack>();
    }

    [Serializable]
    public class ItemStack
    {
        public string itemId;
        public int count;
    }

    [Serializable]
    public class KnowledgeState
    {
        public string knowledgeId;
        public bool unlocked;
        public int progress;
        /// <summary>지식 팩토리 단계 보상을 받았는지.</summary>
        public bool rewardClaimed;
    }

    [Serializable]
    public class PetState
    {
        /// <summary>펫 개체 고유 ID (같은 종류 여러 마리 구분).</summary>
        public string instanceId;
        /// <summary>PetData ID.</summary>
        public string petId;
        public int level = 1;
        public int exp;
        public int affection;
        /// <summary>배치 위치 (예: "farm", "kitchen", ""=대기).</summary>
        public string assignment = "";
        public bool IsWorking => !string.IsNullOrEmpty(assignment);
    }

    [Serializable]
    public class KitchenPlacement
    {
        public int slotIndex;
        public string stationId;
    }

    [Serializable]
    public class RecipeFame
    {
        public string recipeId;
        public int fame;
        public int timesServed;
    }

    public enum FarmPlotStatus { Empty = 0, Growing = 1, Harvestable = 2 }

    [Serializable]
    public class FarmPlotState
    {
        public int plotIndex;
        public string ingredientId = "";
        public int plantedDay;
        public float growthProgress;
        public FarmPlotStatus status = FarmPlotStatus.Empty;
    }

    [Serializable]
    public class ResidentState
    {
        /// <summary>CustomerNPCData ID.</summary>
        public string residentId;
        public int affinity;
        public int visitCount;
    }
}
