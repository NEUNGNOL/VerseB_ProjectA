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

            var saveService = new SaveService(new LocalSaveStore());
            Context = new GameContext(saveService, router, toast, modal, settings, profileEdit,
                masterDatabase, prologueData, appearanceData);

            modal.Initialize();
            settings.Initialize(Context);
            profileEdit.Initialize(Context);
            router.Initialize(Context);
        }

        private void Start()
        {
            router.Show(ScreenId.Title);
        }
    }
}
