using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>주방 조리 기구 정의.</summary>
    [CreateAssetMenu(menuName = "ProjectA/Master/Station", fileName = "st_")]
    public class StationData : MasterDataEntry
    {
        public StationType stationType;
        [Min(0)] public int price;
        public Vector2Int size = Vector2Int.one;
        public Sprite icon;
    }
}
