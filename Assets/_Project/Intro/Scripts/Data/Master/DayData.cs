using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>일차별 영업 구성(방문 손님, 해금 요소 등).</summary>
    [CreateAssetMenu(menuName = "ProjectA/Master/Day Data", fileName = "day_")]
    public class DayData : MasterDataEntry
    {
        [Min(1)] public int dayNumber = 1;
        [Tooltip("이 날 방문하는 CustomerNPC ID 목록")]
        public List<string> customerNpcIds = new List<string>();
        [Tooltip("이 날 해금되는 Recipe ID 목록")]
        public List<string> unlockRecipeIds = new List<string>();
        [Min(0)] public int targetGold;
    }
}
