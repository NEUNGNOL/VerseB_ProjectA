using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>지식 팩토리에서 연구하는 지식 정의.</summary>
    [CreateAssetMenu(menuName = "ProjectA/Master/Knowledge", fileName = "know_")]
    public class KnowledgeData : MasterDataEntry
    {
        public KnowledgeCategory category;
        [Min(0)] public int researchCost;
        [Tooltip("선행 Knowledge ID 목록")] public List<string> prerequisiteIds = new List<string>();
        [Tooltip("해금되는 Recipe ID 목록")] public List<string> unlockRecipeIds = new List<string>();
    }
}
