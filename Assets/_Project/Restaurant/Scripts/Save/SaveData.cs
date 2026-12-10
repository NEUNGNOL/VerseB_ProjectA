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
