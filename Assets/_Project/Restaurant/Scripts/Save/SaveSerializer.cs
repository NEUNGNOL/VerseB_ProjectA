using UnityEngine;

namespace Farm.Save
{
    /// <summary>SaveData ↔ JSON. 버전이 다르면 Migrate로 맞춘다.</summary>
    public static class SaveSerializer
    {
        public const int CurrentVersion = 2;

        public static string ToJson(SaveData data) => JsonUtility.ToJson(data);

        /// <summary>빈 문자열·깨진 JSON이면 null (= 저장 없음으로 처리).</summary>
        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Save] 저장 데이터를 읽지 못했어요: {e.Message}");
                return null;
            }
            return data == null ? null : Migrate(data);
        }

        private static SaveData Migrate(SaveData data)
        {
            if (data.schemaVersion > CurrentVersion)
            {
                // 더 새 버전 게임이 만든 저장. 아는 필드만 읽고 그대로 진행한다.
                Debug.LogWarning($"[Save] 더 새 버전의 저장이에요 (v{data.schemaVersion} > v{CurrentVersion}).");
            }
            // v1 → v2: 어제 소문(yesterdayDishes) 추가. 예전 저장에는 없으니 빈 목록으로 시작한다.
            if (data.schemaVersion < 2)
            {
                data.yesterdayDishes = new System.Collections.Generic.List<RumorEntry>();
                data.schemaVersion = 2;
            }
            if (data.day < 1) data.day = 1;
            if (data.discoveredRecipeIds == null) data.discoveredRecipeIds = new System.Collections.Generic.List<string>();
            if (data.petPlacements == null) data.petPlacements = new System.Collections.Generic.List<PetPlacement>();
            if (data.yesterdayDishes == null) data.yesterdayDishes = new System.Collections.Generic.List<RumorEntry>();
            return data;
        }
    }
}
