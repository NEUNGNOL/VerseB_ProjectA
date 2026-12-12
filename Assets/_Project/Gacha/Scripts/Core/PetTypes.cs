namespace Gacha.Core
{
    /// <summary>펫 등급 (노션 '컨텐츠 리스트 - 펫' 1. 뽑기 확률). 에셋에 숫자로 저장되므로 번호를 바꾸지 않는다.</summary>
    public enum PetGrade
    {
        Normal = 0, // 노멀
        Rare = 1,   // 희귀
        Mythic = 2, // 신화
    }

    /// <summary>
    /// 펫 속성. 번호를 레스토랑 Farm.Data.Element와 똑같이 맞춰 두었다
    /// → 레스토랑에서 (Element)(int)petElement 로 바로 바꿀 수 있다. 새 값은 맨 뒤에 붙인다.
    /// </summary>
    public enum PetElement
    {
        None = 0,
        Fire = 1,  // 불
        Water = 2, // 물
        Earth = 3, // 대지
        Wind = 4,  // 바람
        Light = 5, // 빛
    }

    /// <summary>펫이 하는 일: 작물 농사 8종 + 주방 2종 (노션 '컨텐츠 리스트 - 펫' 일 종류). 새 값은 맨 뒤에 붙인다.</summary>
    public enum PetWork
    {
        None = 0,
        PotatoFarming = 1,     // 감자 농사
        CarrotFarming = 2,     // 당근 농사
        WheatFarming = 3,      // 밀 농사
        TomatoFarming = 4,     // 토마토 농사
        MushroomFarming = 5,   // 숲 버섯 농사
        CabbageFarming = 6,    // 양배추 농사
        HoneyAppleFarming = 7, // 꿀사과 농사
        FireChiliFarming = 8,  // 화염 고추 농사
        Cooking = 9,           // 조리 (프라이팬)
        Refilling = 10,        // 재료 채우기 (재료 트레이)
    }

    /// <summary>화면에 보여 줄 한국어 이름.</summary>
    public static class PetText
    {
        public static string Grade(PetGrade grade)
        {
            switch (grade)
            {
                case PetGrade.Normal: return "노멀";
                case PetGrade.Rare: return "희귀";
                case PetGrade.Mythic: return "신화";
                default: return "-";
            }
        }

        public static string Element(PetElement element)
        {
            switch (element)
            {
                case PetElement.Fire: return "불";
                case PetElement.Water: return "물";
                case PetElement.Earth: return "대지";
                case PetElement.Wind: return "바람";
                case PetElement.Light: return "빛";
                default: return "-";
            }
        }

        public static string Work(PetWork work)
        {
            switch (work)
            {
                case PetWork.PotatoFarming: return "감자 농사";
                case PetWork.CarrotFarming: return "당근 농사";
                case PetWork.WheatFarming: return "밀 농사";
                case PetWork.TomatoFarming: return "토마토 농사";
                case PetWork.MushroomFarming: return "숲 버섯 농사";
                case PetWork.CabbageFarming: return "양배추 농사";
                case PetWork.HoneyAppleFarming: return "꿀사과 농사";
                case PetWork.FireChiliFarming: return "화염 고추 농사";
                case PetWork.Cooking: return "조리";
                case PetWork.Refilling: return "재료 채우기";
                default: return "-";
            }
        }

        /// <summary>받침이 있으면 withBatchim(을·은·이), 없으면 without(를·는·가). 예: Josa("몽실", "을", "를") = "을".</summary>
        public static string Josa(string word, string withBatchim, string without)
        {
            if (string.IsNullOrEmpty(word)) return without;
            char last = word[word.Length - 1];
            if (last < 0xAC00 || last > 0xD7A3) return without;
            return (last - 0xAC00) % 28 != 0 ? withBatchim : without;
        }
    }
}
