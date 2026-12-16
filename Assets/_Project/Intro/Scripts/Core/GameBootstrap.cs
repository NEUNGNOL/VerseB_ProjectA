using ProjectA.Data.Master;
using ProjectA.Save;
using ProjectA.UI;
using UnityEngine;

namespace ProjectA.Core
{
    /// <summary>
    /// Entry 씬의 시작점. 저장 서비스와 화면들을 초기화하고 타이틀 화면을 띄운다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private ScreenRouter router;
        [SerializeField] private ToastView toast;
        [SerializeField] private ModalPopup modal;
        [SerializeField] private SettingsPopup settings;
        [SerializeField] private ProfileEditPopup profileEdit;

        [Header("Data")]
        [SerializeField] private MasterDatabase masterDatabase;
        [SerializeField] private PrologueData prologueData;
        [SerializeField] private CharacterAppearanceData appearanceData;

        [Header("Web")]
        [Tooltip("모바일 브라우저 발열/배터리를 위해 60fps로 제한")]
        [SerializeField] private int targetFrameRate = 60;

        public GameContext Context { get; private set; }

        private void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            Input.multiTouchEnabled = false; // UI 전용 단계: 멀티터치로 인한 중복 클릭 방지

            // 농장 씬 등 다른 씬과 같은 저장 서비스를 쓰도록 세션에서 가져온다.
            var saveService = GameSession.GetOrCreateSave();
            Context = new GameContext(saveService, router, toast, modal, settings, profileEdit,
                masterDatabase, prologueData, appearanceData);

            modal.Initialize();
            settings.Initialize(Context);
            profileEdit.Initialize(Context);
            router.Initialize(Context);
        }

        private void Start()
        {
            // 다른 씬(농장 등)에서 돌아온 경우에는 타이틀을 건너뛰고 로비로 간다.
            bool backFromOtherScene = GameSession.ConsumeLobbyRequest();
            bool openSeedShop = GameSession.ConsumeSeedShopRequest(); // 레스토랑 정산 [씨앗 상점]
            bool loaded = Context.Save.Status == SaveLoadStatus.Loaded || Context.Save.Status == SaveLoadStatus.NoData;
            if (backFromOtherScene && loaded && Context.ResolveEntryScreen() == ScreenId.Lobby)
                router.Show(openSeedShop ? ScreenId.SeedShop : ScreenId.Lobby);
            else
                router.Show(ScreenId.Title);
        }
    }
}
