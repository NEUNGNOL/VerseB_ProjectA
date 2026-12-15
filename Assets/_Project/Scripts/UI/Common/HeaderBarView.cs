using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>상단 갈색 바: "N일차 · 영업 준비" / "N일차 · 오후 2:40 만족도 92%", 골드, 일시정지.</summary>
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
            goldText = UiFactory.Label(transform, "Gold", "G 0", 26,
                new Vector2(760, 0), new Vector2(240, 60), UiTheme.TextLight, TextAlignmentOptions.Right);
            pauseButton = UiFactory.CreateButton(transform, "Pause", "II", new Vector2(910, 0), new Vector2(60, 50),
                UiTheme.Header, UiTheme.TextLight, 26);
        }

        public void ShowPrep(int day) => statusText.text = $"{day}일차 · 영업 준비";

        public void ShowBusiness(int day, string clock, string satisfaction) =>
            statusText.text = $"{day}일차 · {clock}   만족도 {satisfaction}";

        public void SetGold(int gold) => goldText.text = $"G {gold:N0}";
    }
}
