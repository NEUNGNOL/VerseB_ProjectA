using System;
using System.Collections.Generic;

namespace Farm.Save
{
    /// <summary>
    /// 플레이 진행 저장 내용. JsonUtility로 직렬화한다.
    /// 필드를 바꾸면 SaveSerializer.CurrentVersion을 올리고 Migrate에 변환을 추가한다.
    /// 창고 재고는 창고 시스템이 붙을 때 추가한다 (지금은 매일 시작 재고로 다시 채움).
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int schemaVersion = SaveSerializer.CurrentVersion;
        public string lastSavedAt = string.Empty; // ISO 8601 (UTC)
        public int day = 1;
        public int gold;
        public List<string> discoveredRecipeIds = new List<string>();
        public List<PetPlacement> petPlacements = new List<PetPlacement>();
        /// <summary>어제 다른 손님들이 맛있게 먹은 요리 (소문형 주문용, v2). 하루 정산 때 오늘 것으로 바뀐다.</summary>
        public List<RumorEntry> yesterdayDishes = new List<RumorEntry>();
    }

    /// <summary>소문 한 줄: 누가 무엇을 먹었는지. 손님 이름도 같이 둬서 손님 목록 없이 대사를 만든다.</summary>
    [Serializable]
    public class RumorEntry
    {
        public string recipeId;
        public string customerId;
        public string customerName;

        public RumorEntry() { }

        public RumorEntry(string recipeId, string customerId, string customerName)
        {
            this.recipeId = recipeId;
            this.customerId = customerId;
            this.customerName = customerName;
        }
    }

    /// <summary>주방 칸 배치. slotIndex는 영업 전 화면의 칸 순서(트레이1, 트레이2, 트레이3, 프라이팬).</summary>
    [Serializable]
    public class PetPlacement
    {
        public int slotIndex;
        public string petName;

        public PetPlacement() { }

        public PetPlacement(int slotIndex, string petName)
        {
            this.slotIndex = slotIndex;
            this.petName = petName;
        }
    }
}
