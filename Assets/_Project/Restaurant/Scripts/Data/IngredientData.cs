using UnityEngine;

namespace Farm.Data
{
    [CreateAssetMenu(menuName = "Farm/Ingredient", fileName = "Ingredient_")]
    public class IngredientData : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private Element element;
        [Tooltip("창고(게임 세이브 inventory)의 아이템 ID. 예: ing_potato. 비워 두면 \"ing_\" + id를 쓴다.")]
        [SerializeField] private string inventoryItemId;

        public string Id => id;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public Element Element => element;

        /// <summary>창고에서 이 재료를 찾는 아이템 ID. 씨앗 데이터의 작물 ID(cropId)와 같아야 수확물이 이어진다.</summary>
        public string InventoryItemId
        {
            get
            {
                if (!string.IsNullOrEmpty(inventoryItemId)) return inventoryItemId;
                if (string.IsNullOrEmpty(id)) return string.Empty;
                return id.StartsWith("ing_") ? id : "ing_" + id;
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(string newId, string newName, Element newElement)
        {
            id = newId;
            displayName = newName;
            element = newElement;
        }

        /// <summary>시트 가져오기용. 빈 값이면 기본 규칙("ing_" + id)을 쓴다.</summary>
        public void EditorSetInventoryItemId(string itemId)
        {
            inventoryItemId = itemId ?? string.Empty;
        }

        /// <summary>시트 내보내기용: 직접 적어 둔 창고 아이템 ID (기본 규칙이면 빈 값).</summary>
        public string EditorRawInventoryItemId => inventoryItemId ?? string.Empty;
#endif
    }
}
