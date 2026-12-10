using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>이세계 종족 정의.</summary>
    [CreateAssetMenu(menuName = "ProjectA/Master/Race", fileName = "race_")]
    public class RaceData : MasterDataEntry
    {
        [Tooltip("선호 맛 태그 (예: sweet, spicy)")]
        public List<string> preferredTasteTags = new List<string>();
    }
}
