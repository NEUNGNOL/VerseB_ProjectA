using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>손님(주민) NPC 정의.</summary>
    [CreateAssetMenu(menuName = "ProjectA/Master/Customer NPC", fileName = "npc_")]
    public class CustomerNPCData : MasterDataEntry
    {
        [Tooltip("Race ID")] public string raceId;
        [Tooltip("선호 Recipe ID 목록")] public List<string> preferredRecipeIds = new List<string>();
        [Min(1f)] public float patienceSeconds = 30f;
        [Range(0f, 1f)] public float tipRate = 0.1f;
        public bool isResident;
        public Sprite portrait;
    }
}
