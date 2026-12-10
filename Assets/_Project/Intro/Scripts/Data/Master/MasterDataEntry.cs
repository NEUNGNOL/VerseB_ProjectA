using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>
    /// 기획자가 사전에 설정하는 고정 데이터의 공통 베이스.
    /// 모든 콘텐츠는 고유 ID(string)로 참조하며, 런타임에서 값을 수정하지 않는다.
    /// </summary>
    public abstract class MasterDataEntry : ScriptableObject
    {
        [Tooltip("고유 ID. 저장 데이터/다른 마스터 데이터는 이 값으로만 참조한다. (예: ing_tomato)")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [TextArea] [SerializeField] private string description;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;

#if UNITY_EDITOR
        /// <summary>에디터 도구에서 초기값을 채울 때만 사용한다.</summary>
        public void EditorInitialize(string newId, string newDisplayName, string newDescription = "")
        {
            id = newId;
            displayName = newDisplayName;
            description = newDescription;
        }
#endif
    }

    /// <summary>재료 ID + 수량 쌍.</summary>
    [System.Serializable]
    public struct IngredientAmount
    {
        public string ingredientId;
        public int amount;
    }
}
