using Gacha.Core;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 수확 경험치 (노션 메인 시스템 3-4, 3-5). 가챠 쪽 PetWorkExp 규칙을 농장 데이터로 부르는 창구.
    /// - 작물 1개 수확당 10
    /// - 그 작물의 농사 일이 펫의 좋아하는 일이면 +20% (1개당 12), 싫어하는 일이면 −20% (1개당 8)
    /// - 최대 레벨(30) 펫은 0
    /// 저장은 하지 않는다. 수확 저장(FarmProductionService)에서 이 값을 같은 저장 묶음으로 더하면 된다.
    /// </summary>
    public static class FarmHarvestExp
    {
        public static int For(int harvestCount, PetWork cropWork, PetWork likes, PetWork dislikes, int petLevel)
        {
            if (harvestCount <= 0 || petLevel >= PetLevelTable.MaxLevel) return 0;
            return PetWorkExp.For(PetWorkExp.PerFarmHarvest, cropWork, harvestCount, likes, dislikes);
        }

        /// <summary>씨앗·펫 정보로 계산. 펫 정보가 없으면 보정 없이 1개당 10.</summary>
        public static int For(int harvestCount, SeedData seed, FarmPetInfo pet, int petLevel)
        {
            var work = seed != null ? seed.FarmWork : PetWork.None;
            return For(harvestCount, work, pet?.Likes ?? PetWork.None, pet?.Dislikes ?? PetWork.None, petLevel);
        }

        /// <summary>수확 팝업 문구. 예: "쑤 경험치 +30". 0 이하면 빈 문자열.</summary>
        public static string PopupText(string petName, int exp) =>
            exp <= 0 ? "" : $"{petName} 경험치 +{exp}";
    }
}
