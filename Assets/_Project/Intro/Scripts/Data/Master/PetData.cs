using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>펫 종류 정의.</summary>
    [CreateAssetMenu(menuName = "ProjectA/Master/Pet", fileName = "pet_")]
    public class PetData : MasterDataEntry
    {
        public Rarity rarity;
        public PetWorkType workType;
        [Min(1)] public int maxLevel = 10;
        [Min(0)] public int baseWorkPower = 1;
        public Sprite icon;
    }
}
