using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>요리 레시피 정의.</summary>
    [CreateAssetMenu(menuName = "ProjectA/Master/Recipe", fileName = "rcp_")]
    public class RecipeData : MasterDataEntry
    {
        public List<IngredientAmount> ingredients = new List<IngredientAmount>();
        [Tooltip("조리에 필요한 Station ID")] public string stationId;
        [Tooltip("필요한 Knowledge ID (없으면 비움)")] public string requiredKnowledgeId;
        [Min(0f)] public float cookSeconds = 5f;
        [Min(0)] public int basePrice = 10;
        public List<string> tasteTags = new List<string>();
        public Sprite icon;
    }
}
