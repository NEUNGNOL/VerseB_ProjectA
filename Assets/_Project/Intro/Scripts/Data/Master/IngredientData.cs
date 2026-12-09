using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>재료/작물 정의.</summary>
    [CreateAssetMenu(menuName = "ProjectA/Master/Ingredient", fileName = "ing_")]
    public class IngredientData : MasterDataEntry
    {
        public IngredientCategory category;
        [Tooltip("작물이면 true (농장에서 재배 가능)")] public bool isCrop;
        [Min(0)] public int growDays = 1;
        [Min(0)] public int seedPrice;
        [Min(0)] public int sellPrice;
        public Sprite icon;
    }
}
