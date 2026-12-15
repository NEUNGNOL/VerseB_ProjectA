using System.Collections.Generic;
using System.Text;
using Farm.Data;
using Farm.Restaurant;
using TMPro;
using UnityEngine;

namespace Farm.UI
{
    /// <summary>
    /// 영업 준비 화면의 창고 재고 패널 (노션 1-1 "영업 준비: 창고 재고를 확인한다").
    /// 씬을 다시 만들지 않아도 되도록 실행 중에 영업 전 화면 안에 만든다 (RestaurantBackdrop과 같은 방식).
    /// 좌표: 영업 전 화면 1920x1010 중심 기준. 오른쪽 주방 칸 아래, [영업 시작] 버튼 왼쪽.
    /// </summary>
    public static class WarehouseStockPanel
    {
        public const string RootName = "WarehouseStock";
        private static readonly Vector2 PanelPos = new Vector2(230, -195);
        private static readonly Vector2 PanelSize = new Vector2(560, 200);

        private static readonly Color Empty = new Color(0.86f, 0.27f, 0.24f); // 0개: 빨강
        private static readonly Color Low = new Color(0.85f, 0.50f, 0.12f);   // 트레이 한 칸도 못 채움: 주황

        /// <summary>
        /// 재료별 창고 개수를 보여준다.
        /// trayCount: 오늘 트레이를 받는 재료 수 (ingredients 앞에서부터), capacity: 트레이 하나의 용량.
        /// </summary>
        public static void Show(Transform screen, IReadOnlyList<IngredientData> ingredients, IIngredientStock warehouse,
            int trayCount, int capacity, bool isGameWarehouse)
        {
            var root = Ensure(screen);
            var title = root.Find("Title").GetComponent<TMP_Text>();
            var body = root.Find("Body").GetComponent<TMP_Text>();
            var note = root.Find("Note").GetComponent<TMP_Text>();

            title.text = isGameWarehouse ? "창고 재고" : "창고 재고 (테스트 재고 · 매일 다시 채움)";

            var sb = new StringBuilder();
            bool anyEmpty = false;
            for (int i = 0; i < ingredients.Count; i++)
            {
                var ing = ingredients[i];
                if (ing == null) continue;
                int n = warehouse != null ? warehouse.GetCount(ing) : 0;
                string tray = i < trayCount ? $"트레이 {i + 1}" : "트레이 없음";
                string count = n <= 0 ? Colored("없음", Empty) : n < capacity ? Colored($"{n}개", Low) : $"{n}개";
                if (n <= 0) anyEmpty = true;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append($"{ing.DisplayName} {count} <size=70%>({tray})</size>");
            }
            body.text = sb.Length > 0 ? sb.ToString() : "오늘 쓸 재료가 없어요";
            note.text = anyEmpty ? "재고가 없는 재료는 농장에서 수확해 오면 쓸 수 있어요" : string.Empty;
            root.gameObject.SetActive(true);
        }

        private static RectTransform Ensure(Transform screen)
        {
            var existing = screen.Find(RootName);
            if (existing != null) return (RectTransform)existing;

            // 런타임에는 UiFactory.Font가 비어 있으므로 화면에 이미 있는 글자의 폰트(한글 SDF)를 빌려 쓴다
            var sample = screen.GetComponentInChildren<TMP_Text>(true);
            var font = sample != null ? sample.font : null;

            var panel = UiFactory.Box(screen, RootName, PanelPos, PanelSize, UiTheme.Cream, true, true);
            var root = panel.rectTransform;
            var labels = new[]
            {
                UiFactory.Label(root, "Title", "창고 재고", 24, new Vector2(0, 74), new Vector2(520, 36), UiTheme.Text,
                    TextAlignmentOptions.Left),
                UiFactory.Label(root, "Body", "", 24, new Vector2(0, -2), new Vector2(520, 100), UiTheme.Text,
                    TextAlignmentOptions.Left),
                UiFactory.Label(root, "Note", "", 18, new Vector2(0, -78), new Vector2(520, 28), Empty,
                    TextAlignmentOptions.Left)
            };
            foreach (var l in labels)
            {
                if (font != null) l.font = font;
                l.richText = true;
            }
            return root;
        }

        private static string Colored(string text, Color color) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }
}
