using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 고정 HUD (페이지를 옮겨도 움직이지 않음, 하나만 있음): 제목, 코인, 닫기, 자동 재배, 수확물 미리보기,
    /// 일괄 수령, 씨앗 창고, 펫 배치, 좌우 페이지 버튼, 페이지 인디케이터, 펫 배치 모드 안내 줄.
    /// 위치·크기·이미지는 각 오브젝트의 RectTransform/Image에서 바꾼다 (실행해도 덮어쓰지 않음).
    /// </summary>
    public class FarmHud : MonoBehaviour
    {
        [Tooltip("페이지 표시 (예: 1 / 2 페이지)")]
        [SerializeField] private TMP_Text pageNameText;
        [Tooltip("{0}=페이지 이름, {1}=현재 페이지 번호, {2}=전체 페이지 수")]
        [SerializeField] private string pageFormat = "{1} / {2}";
        [SerializeField] private GoldDisplay goldDisplay;
        [Tooltip("제목 옆 i 버튼 (농장 도움말)")]
        [SerializeField] private Button infoButton;
        [Header("자동 재배")]
        [SerializeField] private Button autoToggleButton;
        [SerializeField] private TMP_Text autoLabel;
        [SerializeField] private Image autoBackground;
        [SerializeField] private Sprite autoOnSprite;
        [SerializeField] private Sprite autoOffSprite;
        [SerializeField] private Color autoOnColor = new Color(0.45f, 0.75f, 0.35f);
        [SerializeField] private Color autoOffColor = new Color(0.55f, 0.55f, 0.55f);
        [SerializeField] private string autoOnText = "자동 재배 ON";
        [SerializeField] private string autoOffText = "자동 재배 OFF";
        [Header("수확")]
        [SerializeField] private HarvestPreview harvestPreview;
        [SerializeField] private Button collectAllButton;
        [Tooltip("받을 수확물이 있을 때 일괄 수령 버튼에 켜지는 표시 (!)")]
        [SerializeField] private GameObject collectBadge;
        [Tooltip("수확물 미리보기 오른쪽 > 버튼 (자세히 보기)")]
        [SerializeField] private Button harvestDetailButton;
        [Header("펫 배치 모드")]
        [SerializeField] private GameObject placementBar;
        [SerializeField] private TMP_Text placementText;
        [SerializeField] private Button placementCancelButton;
        [Tooltip("{0}=펫 이름")]
        [SerializeField] private string placementFormat = "{0}을(를) 배치할 밭을 선택하세요 (페이지 이동 가능)";
        [Tooltip("배치 모드 동안 숨길 버튼들")]
        [SerializeField] private GameObject[] hideWhilePlacing;

        public Button AutoToggleButton => autoToggleButton;
        public Button CollectAllButton => collectAllButton;
        public Button PlacementCancelButton => placementCancelButton;
        public Button InfoButton => infoButton;
        public Button HarvestDetailButton => harvestDetailButton;
        public bool CollectBadgeVisible => collectBadge != null && collectBadge.activeSelf;
        public string PageLabel => pageNameText != null ? pageNameText.text : "";
        public HarvestPreview HarvestPreview => harvestPreview;
        public string AutoLabel => autoLabel != null ? autoLabel.text : "";
        public bool PlacementBarVisible => placementBar != null && placementBar.activeSelf;

        public void Render(FarmContext ctx, string pageName, int pageIndex = 0, int pageCount = 1)
        {
            if (pageNameText != null) pageNameText.text = string.Format(pageFormat, pageName, pageIndex + 1, Mathf.Max(1, pageCount));
            if (goldDisplay != null) goldDisplay.SetGold(ctx.Main.player.gold);
            bool on = ctx.Farm.autoCultivation;
            if (autoLabel != null) autoLabel.text = on ? autoOnText : autoOffText;
            if (autoBackground != null)
            {
                var s = on ? autoOnSprite : autoOffSprite;
                if (s != null) autoBackground.sprite = s;
                autoBackground.color = on ? autoOnColor : autoOffColor;
            }
            var harvest = FarmProductionService.GetCollectable(ctx);
            if (harvestPreview != null) harvestPreview.Show(harvest, ctx.Seeds);
            if (collectAllButton != null) collectAllButton.interactable = harvest.Count > 0;
            if (collectBadge != null && collectBadge.activeSelf != harvest.Count > 0) collectBadge.SetActive(harvest.Count > 0);
        }

        public void SetPlacementMode(bool on, string petName)
        {
            if (placementBar != null) placementBar.SetActive(on);
            if (on && placementText != null) placementText.text = string.Format(placementFormat, petName);
            if (hideWhilePlacing != null)
                foreach (var go in hideWhilePlacing) if (go != null) go.SetActive(!on);
        }
    }
}
