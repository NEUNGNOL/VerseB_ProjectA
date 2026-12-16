using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// 상단 바: 일차·시각(+만족도) 칸, 코인 칸, 메뉴 버튼.
    /// 모양은 씬(RestaurantMain)의 팀 디자인(StatusGroup·GoldPlate·GoldIcon·Pause의 Skin)을 그대로 쓴다.
    /// 예전에는 실행할 때 RestaurantHudArt 그림으로 칸을 한 벌 더 만들었는데, 팀 디자인과 두 벌이 겹쳐 보여서 뺐다.
    /// 여기서는 글자(statusText·goldText)만 바꾼다.
    /// </summary>
    public class HeaderBarView : MonoBehaviour
    {
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Button pauseButton;

        public Button PauseButton => pauseButton;

        public void Build()
        {
            var bg = gameObject.AddComponent<Image>();
            bg.color = UiTheme.Header;
            statusText = UiFactory.Label(transform, "Status", "1일차 · 영업 준비", 26,
                new Vector2(-560, 0), new Vector2(760, 60), UiTheme.TextLight, TextAlignmentOptions.Left);
            goldText = UiFactory.Label(transform, "Gold", "0", 26,
                new Vector2(760, 0), new Vector2(240, 60), UiTheme.TextLight, TextAlignmentOptions.Right);
            pauseButton = UiFactory.CreateButton(transform, "Pause", "II", new Vector2(910, 0), new Vector2(60, 50),
                UiTheme.Header, UiTheme.TextLight, 26);
        }

        public void ShowPrep(int day)
        {
            statusText.text = $"{day}일차 · 영업 준비";
        }

        public void ShowBusiness(int day, string clock, string satisfaction)
        {
            statusText.text = $"{day}일차 · {clock}   만족도 {satisfaction}";
        }

        public void SetGold(int gold)
        {
            goldText.text = gold.ToString("N0"); // 코인 그림이 옆에 있어서 "G"는 붙이지 않는다
        }
    }
}
