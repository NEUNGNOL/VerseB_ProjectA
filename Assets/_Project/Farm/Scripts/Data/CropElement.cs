namespace ProjectA.Farm
{
    /// <summary>
    /// 작물(씨앗) 속성. 씨앗 창고 카드의 속성 아이콘에 쓴다.
    /// 펫과의 속성 궁합 계산은 아직 없다 (추후 구현).
    /// 값이 저장 데이터·에셋에 숫자로 남으므로 새 속성은 항상 뒤에 추가한다 (기존 번호를 바꾸지 않는다).
    /// </summary>
    public enum CropElement
    {
        None = 0,
        Fire = 1,
        Water = 2,
        Earth = 3,
        Wind = 4,
    }
}
