using ProjectA.Data.Save;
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
        [SerializeField] private ImagePlaceholder fullBody;
        [SerializeField] private TMP_Text speechNameText;
        [SerializeField] private TMP_Text speechText;

        [Header("가게 소식")]
        [SerializeField] private TMP_Text businessStatusText;
        [SerializeField] private TMP_Text harvestableText;
        [SerializeField] private TMP_Text growingText;
        [SerializeField] private TMP_Text workingPetsText;
        [SerializeField] private TMP_Text todayCustomersText;

        [Header("문구")]
        [TextArea(1, 3)] [SerializeField] private string speechLine = "새 레시피를 배워 보고 싶어.";
        [SerializeField] private string businessStatus = "영업 준비 중";
        [Tooltip("전신 이미지가 없을 때 라벨. {0}=남자/여자")]
        [SerializeField] private string fullBodyPlaceholderFormat = "{0} 캐릭터\n전신 이미지";
        [SerializeField] private string maleLabel = "남자";
        [SerializeField] private string femaleLabel = "여자";

        [Header("이동")]
        [Tooltip("농장 버튼으로 여는 씬 이름 (Build Settings에 등록되어 있어야 함)")]
        [SerializeField] private string farmSceneName = "Farm";
        [Tooltip("레스토랑 버튼으로 여는 씬 이름 (Build Settings에 등록되어 있어야 함)")]
        [SerializeField] private string restaurantSceneName = "RestaurantMain";
        [Tooltip("가챠 버튼으로 여는 씬 이름 (Build Settings에 등록되어 있어야 함)")]
        [SerializeField] private string gachaSceneName = "Gacha";
        [Tooltip("펫 관리 버튼으로 여는 씬 이름 (Build Settings에 등록되어 있어야 함)")]
        [SerializeField] private string petManageSceneName = "PetManage";

        public override ScreenId Id => ScreenId.Lobby;

        public override void OnShow()
        {
            Ctx.Save.DataChanged += Refresh;
            Refresh(Ctx.Save.Data);
        }

        public override void OnHide()
        {
            Ctx.Save.DataChanged -= Refresh;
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
            string genderLabel = p.gender == Gender.Female ? femaleLabel : maleLabel;
            portrait.SetSprite(app != null ? app.GetPortrait(p.gender) : null);
            fullBody.SetSprite(app != null ? app.GetFullBody(p.gender) : null, string.Format(fullBodyPlaceholderFormat, genderLabel));

            speechNameText.text = p.nickname;
            speechText.text = speechLine;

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

        public void OnClickProfile() => Ctx.ProfileEdit.Open();
        public void OnClickSettings() => Ctx.Settings.Open(true);
        public void OnClickSeedShop() => Ctx.Router.Show(ScreenId.SeedShop);
        public void OnClickFarm() => SceneManager.LoadScene(farmSceneName);
        public void OnClickRestaurant() => SceneManager.LoadScene(restaurantSceneName);
        public void OnClickGacha() => SceneManager.LoadScene(gachaSceneName);
        public void OnClickPetManage() => SceneManager.LoadScene(petManageSceneName);
    }
}
