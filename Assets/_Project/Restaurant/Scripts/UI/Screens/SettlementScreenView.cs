using System;
using System.Text;
using Farm.Restaurant;
using ProjectA.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>영업 종료 후 정산: 손님별 결과, 판정 개수, 매출 + 팁.</summary>
    public class SettlementScreenView : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text listText;
        [SerializeField] private TMP_Text totalText;
        [SerializeField] private Button nextDayButton;
        [SerializeField] private Button lobbyButton;
        [Tooltip("'로비로' 버튼으로 여는 씬 이름 (Build Settings에 등록되어 있어야 함)")]
        [SerializeField] private string lobbySceneName = "Entry";

        private static readonly Vector2 NextDayPos = new Vector2(-150, -330);
        private static readonly Vector2 LobbyPos = new Vector2(150, -330);
        private static readonly Vector2 ButtonSize = new Vector2(260, 70);

        // 성장 버튼 3개 (노션 영업 정산: 씨앗 상점 · 레시피 도감 · 주방 업그레이드). 목록과 합계 사이 한 줄.
        private const string GrowthRowName = "GrowthRow";
        private static readonly Vector2 GrowthRowPos = new Vector2(0, -150);
        private static readonly Vector2 GrowthButtonSize = new Vector2(290, 64);
        private const float GrowthGap = 310f;
        private const string ComingSoon = " (준비 중)";

        private Button seedShopButton;

        public event Action NextDayPressed;
        /// <summary>[씨앗 상점]. 구독자가 있으면 그쪽이 하루를 마무리·저장한 뒤 GoToSeedShop을 부른다. 없으면 바로 간다.</summary>
        public event Action SeedShopPressed;
        /// <summary>[로비로]. 구독자가 있으면 그쪽이 저장한 뒤 GoToLobby를 부른다. 없으면 바로 로비로 간다.</summary>
        public event Action LobbyPressed;

        public void Build()
        {
            var dim = gameObject.AddComponent<Image>();
            dim.color = UiTheme.Dim;
            var panel = UiFactory.Box(transform, "Panel", Vector2.zero, new Vector2(1000, 760), UiTheme.Panel, true, true);
            titleText = UiFactory.Label(panel.transform, "Title", "오늘의 정산", 44, new Vector2(0, 320), new Vector2(900, 70), UiTheme.Text);
            listText = UiFactory.Label(panel.transform, "List", "", 28, new Vector2(0, 40), new Vector2(860, 440),
                UiTheme.Text, TextAlignmentOptions.TopLeft);
            totalText = UiFactory.Label(panel.transform, "Total", "", 32, new Vector2(0, -240), new Vector2(900, 90), UiTheme.Header);
            nextDayButton = UiFactory.CreateButton(panel.transform, "NextDayButton", "다음 날", NextDayPos,
                ButtonSize, UiTheme.Green, UiTheme.TextLight, 30);
            lobbyButton = CreateLobbyButton(panel.transform);
        }

        private void Awake()
        {
            // 예전에 만든 씬에는 '로비로' 버튼이 없으므로 실행 중에 만들어 '다음 날' 옆에 둔다.
            if (lobbyButton == null)
            {
                lobbyButton = CreateLobbyButton(nextDayButton.transform.parent);
                ((RectTransform)nextDayButton.transform).anchoredPosition = NextDayPos;
            }
            BuildGrowthRow(nextDayButton.transform.parent);
            nextDayButton.onClick.AddListener(() => NextDayPressed?.Invoke());
            lobbyButton.onClick.AddListener(() =>
            {
                if (LobbyPressed != null) LobbyPressed();
                else GoToLobby();
            });
        }

        private static Button CreateLobbyButton(Transform parent) =>
            UiFactory.CreateButton(parent, "LobbyButton", "로비로", LobbyPos,
                ButtonSize, UiTheme.Orange, UiTheme.TextLight, 30);

        /// <summary>
        /// 성장 버튼 줄: [씨앗 상점]은 로비의 씨앗 상점으로, [레시피 도감]·[주방 업그레이드]는 아직 없어서 "준비 중"(눌리지 않음).
        /// 씬을 다시 만들지 않아도 되도록 실행 중에 만든다. 목록 칸은 그만큼 위로 줄인다.
        /// </summary>
        private void BuildGrowthRow(Transform panel)
        {
            if (panel.Find(GrowthRowName) != null) return;
            if (listText != null)
            {
                var list = listText.rectTransform;
                list.anchoredPosition = new Vector2(list.anchoredPosition.x, 80);
                list.sizeDelta = new Vector2(list.sizeDelta.x, 360); // 위 260 ~ 아래 -100
            }

            var row = UiFactory.Rect(panel, GrowthRowName, GrowthRowPos, new Vector2(GrowthGap * 3, GrowthButtonSize.y));
            seedShopButton = UiFactory.CreateButton(row, "SeedShopButton", "씨앗 상점", new Vector2(-GrowthGap, 0),
                GrowthButtonSize, UiTheme.Cream, UiTheme.Text, 26, false, true);
            seedShopButton.onClick.AddListener(() =>
            {
                if (SeedShopPressed != null) SeedShopPressed();
                else GoToSeedShop();
            });
            ComingSoonButton(row, "RecipeBookButton", "레시피 도감", 0f);
            ComingSoonButton(row, "KitchenUpgradeButton", "주방 업그레이드", GrowthGap);
        }

        private static void ComingSoonButton(Transform row, string name, string label, float x)
        {
            var button = UiFactory.CreateButton(row, name, label + ComingSoon, new Vector2(x, 0),
                GrowthButtonSize, UiTheme.Grey, UiTheme.Text, 22);
            button.interactable = false;
        }

        /// <summary>Entry 씬을 열고 로비의 씨앗 상점 화면을 바로 띄운다.</summary>
        public void GoToSeedShop()
        {
            GameSession.RequestSeedShopOnNextEntry();
            SceneManager.LoadScene(lobbySceneName);
        }

        /// <summary>Entry 씬을 열고 타이틀 대신 로비를 띄운다 (농장 닫기 버튼과 같은 방식).</summary>
        public void GoToLobby()
        {
            GameSession.RequestLobbyOnNextEntry();
            SceneManager.LoadScene(lobbySceneName);
        }

        public void Show(int day, DaySummary summary)
        {
            gameObject.SetActive(true);
            titleText.text = $"{day}일차 정산";
            var sb = new StringBuilder();
            foreach (var r in summary.Records)
            {
                var dish = r.Recipe != null ? r.Recipe.DisplayName : "정체불명의 요리";
                sb.AppendLine($"{r.Customer.DisplayName} · {dish} · {ReactionText.GradeName(r.Grade)} · 완성도 {r.Quality}% · {r.Price + r.Tip}G");
            }
            if (summary.Records.Count == 0) sb.AppendLine("받은 손님이 없어요.");
            listText.text = sb.ToString();
            totalText.text =
                $"완벽 {summary.CountOf(JudgeGrade.Perfect)} · 괜찮음 {summary.CountOf(JudgeGrade.Okay)} · " +
                $"실패 {summary.CountOf(JudgeGrade.Fail)} · 싫어함 {summary.CountOf(JudgeGrade.Disliked)}\n" +
                $"매출 {summary.Sales}G + 팁 {summary.Tips}G = 총 {summary.Total}G" +
                (summary.AverageQuality >= 0 ? $"   ·   평균 완성도 {summary.AverageQuality}%" : string.Empty);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
