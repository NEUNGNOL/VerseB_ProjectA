using ProjectA.Data.Master;
using ProjectA.Data.Save;
using ProjectA.Lobby;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectA.UI
{
    /// <summary>메인 로비. 저장 데이터 변경 이벤트가 올 때만 갱신한다.</summary>
    public class LobbyScreen : UIScreen
    {
        [Header("프로필")]
        [SerializeField] private ImagePlaceholder portrait;
        [SerializeField] private TMP_Text nicknameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private RectTransform expFill;
        [SerializeField] private TMP_Text expText;

        [Header("재화")]
        [SerializeField] private TMP_Text goldText;

        [Header("캐릭터")]
        [Tooltip("획득 캐릭터 공급자. 지식팩토리 연동 시 이 칸의 컴포넌트만 바꾼다")]
        [SerializeField] private CharacterCollectionProvider characterProvider;
        [SerializeField] private LobbyCharacterController characterController;
        [SerializeField] private CharacterSelectionPopup characterSelection;
        [SerializeField] private TMP_Text speechNameText;
        [SerializeField] private TMP_Text speechText;

        [Header("가게 소식")]
        [SerializeField] private TMP_Text businessStatusText;
        [SerializeField] private TMP_Text harvestableText;
        [SerializeField] private TMP_Text growingText;
        [SerializeField] private TMP_Text workingPetsText;
        [SerializeField] private TMP_Text todayCustomersText;

        [Header("문구")]
        [Tooltip("캐릭터에 대사가 하나도 없을 때 나오는 대사. 캐릭터별 대사는 CharacterData 에셋의 Lobby Lines")]
        [TextArea(1, 3)] [SerializeField] private string speechLine = "새 레시피를 배워 보고 싶어.";
        [SerializeField] private string businessStatus = "영업 준비 중";

        private int lineIndex;

        [Header("이동")]
        [Tooltip("농장 버튼으로 여는 씬 이름 (Build Settings에 등록되어 있어야 함)")]
        [SerializeField] private string farmSceneName = "Farm";
        [Tooltip("가챠 버튼으로 여는 씬 이름 (Build Settings에 등록되어 있어야 함)")]
        [SerializeField] private string gachaSceneName = "Gacha";
        [Tooltip("펫 관리 버튼으로 여는 씬 이름 (Build Settings에 등록되어 있어야 함)")]
        [SerializeField] private string petManageSceneName = "PetManage";
        [Tooltip("레스토랑 버튼으로 여는 씬 이름 (Build Settings에 등록되어 있어야 함)")]
        [SerializeField] private string restaurantSceneName = "RestaurantMain";

        public override ScreenId Id => ScreenId.Lobby;

        protected override void OnInitialize()
        {
            characterProvider.Initialize(Ctx.Save);
            characterController.Initialize(characterProvider, Ctx.Master);
            characterSelection.Initialize(characterProvider, Ctx.Master, Ctx.Toast);
            characterProvider.LobbyCharacterChanged += _ => ShowFirstLine();
            characterProvider.CollectionChanged += ShowFirstLine;
        }

        public override void OnShow()
        {
            Ctx.Save.DataChanged += Refresh;
            Refresh(Ctx.Save.Data);
            characterController.Refresh();
        }

        public override void OnHide()
        {
            Ctx.Save.DataChanged -= Refresh;
            characterSelection.CloseImmediate();
        }

        private void OnDestroy()
        {
            if (Ctx != null) Ctx.Save.DataChanged -= Refresh;
        }

        private void Refresh(SaveData data)
        {
            if (data == null) return;
            var p = data.player;
            nicknameText.text = p.nickname;
            levelText.text = p.masteryLevel.ToString();
            int need = PlayerState.ExpToNextLevel(p.masteryLevel);
            float ratio = need > 0 ? Mathf.Clamp01((float)p.exp / need) : 0f;
            expFill.anchorMax = new Vector2(ratio, 1f);
            expText.text = $"{p.exp} / {need}";
            goldText.text = p.gold.ToString("N0");

            var app = Ctx.Appearance;
            portrait.SetSprite(app != null ? app.GetPortrait(p.gender) : null);

            speechNameText.text = p.nickname;
            ShowLine();

            int harvestable = 0, growing = 0, working = 0;
            foreach (var plot in data.farmPlots)
            {
                if (plot.status == FarmPlotStatus.Harvestable) harvestable++;
                else if (plot.status == FarmPlotStatus.Growing) growing++;
            }
            foreach (var pet in data.pets) if (pet.IsWorking) working++;

            businessStatusText.text = businessStatus;
            harvestableText.text = harvestable.ToString();
            growingText.text = growing.ToString();
            workingPetsText.text = working.ToString();
            todayCustomersText.text = "0"; // Runtime(영업) 구현 전
        }

        private void ShowFirstLine()
        {
            lineIndex = 0;
            ShowLine();
        }

        private void ShowLine()
        {
            var character = Ctx.Master.Get<CharacterData>(characterProvider.LobbyCharacterId);
            bool hasLines = character != null && character.LobbyLines.Count > 0;
            lineIndex = hasLines ? lineIndex % character.LobbyLines.Count : 0; // 끝까지 가면 처음으로
            speechText.text = hasLines ? character.LobbyLines[lineIndex] : speechLine;
        }

        /// <summary>대사창이나 캐릭터를 누르면 다음 대사로 넘어간다.</summary>
        public void OnClickNextLine()
        {
            lineIndex++;
            ShowLine();
        }

        public void OnClickChangeCharacter() => characterSelection.Open();
        public void OnClickProfile() => Ctx.ProfileEdit.Open();
        public void OnClickSettings() => Ctx.Settings.Open(true);
        public void OnClickSeedShop() => Ctx.Router.Show(ScreenId.SeedShop);
        public void OnClickFarm() => SceneManager.LoadScene(farmSceneName);
        public void OnClickGacha() => SceneManager.LoadScene(gachaSceneName);
        public void OnClickPetManage() => SceneManager.LoadScene(petManageSceneName);
        public void OnClickRestaurant() => SceneManager.LoadScene(restaurantSceneName);
    }
}
