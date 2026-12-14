namespace ProjectA.Knowledge
{
    public enum DetailLayoutType { Illustration, TextOnly }

    /// <summary>실행 중에만 쓰는 화면 상태. 저장하지 않는다.</summary>
    public class KnowledgeFactoryRuntime
    {
        public string SelectedRaceId;
        public string SelectedKnowledgeId;
        public DetailLayoutType DetailLayout;
        public bool UnlockPopupOpen;
        public bool IllustrationPreviewOpen;
        public bool RewardPopupOpen;

        public bool AnyPopupOpen => UnlockPopupOpen || IllustrationPreviewOpen || RewardPopupOpen;
    }
}
