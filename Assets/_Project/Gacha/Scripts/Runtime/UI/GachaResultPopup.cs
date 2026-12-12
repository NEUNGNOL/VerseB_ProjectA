using System;
using System.Collections.Generic;
using Gacha.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Gacha.UI
{
    /// <summary>
    /// 획득 팝업. 1회 = '획득' 제목 + 카드 1장 + 닫기(X), 10회 = 카드 10칸(5 × 2).
    /// 한 컴포넌트에서 카드 배치만 바꾼다. 카드는 빌드할 때 10장을 미리 만들어 둔다.
    /// </summary>
    public class GachaResultPopup : MonoBehaviour
    {
        private const int Columns = 5;
        private static readonly Vector2 Gap = new Vector2(24, 24);
        private const float SingleScale = 1.35f;

        [SerializeField] private RectTransform panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private List<PetCardView> cards = new List<PetCardView>();

        private Action onClosed;

        /// <summary>에디터 씬 빌더에서만 부른다.</summary>
        public static GachaResultPopup Build(Transform parent)
        {
            var root = GachaUi.Stretch(parent, "GachaResultPopup");
            var popup = root.gameObject.AddComponent<GachaResultPopup>();

            var dim = root.gameObject.AddComponent<Image>();
            dim.color = GachaUi.Dim; // 뒤를 막는다. 바깥을 눌러도 닫히지 않게 해서 결과를 실수로 놓치지 않도록.

            // 연한 살구 테두리 + 크림 판
            var edge = GachaUi.Box(root, "PanelEdge", Vector2.zero, new Vector2(1400, 860), GachaUi.PanelEdge);
            GachaUi.AddShadow(edge, 10f);
            var panelImg = GachaUi.Box(edge.transform, "Panel", Vector2.zero, new Vector2(1384, 844), GachaUi.Background);
            popup.panel = (RectTransform)edge.transform;

            // 제목 리본
            var ribbon = GachaUi.Box(panelImg.transform, "TitleRibbon", new Vector2(0, 372), new Vector2(300, 84), GachaUi.Accent);
            GachaUi.AddShadow(ribbon);
            GachaUi.Label(ribbon.transform, "Title", "획득", 46, Vector2.zero, new Vector2(300, 84), Color.white);
            popup.closeButton = GachaUi.Button(panelImg.transform, "CloseButton", "X", 38, new Vector2(624, 356),
                new Vector2(84, 84), GachaUi.Panel, GachaUi.Ink);

            var cardArea = GachaUi.Rect(panelImg.transform, "Cards", new Vector2(0, -30), new Vector2(1300, 720));
            for (int i = 0; i < GachaService.MultiCount; i++)
            {
                var card = PetCardView.Build(cardArea, $"PetCard{i + 1}");
                card.gameObject.SetActive(false);
                popup.cards.Add(card);
            }

            root.gameObject.SetActive(false);
            return popup;
        }

        private void Awake()
        {
            GachaUi.OnClick(closeButton, Close);
        }

        public bool IsOpen => gameObject.activeSelf;

        public void Show(IReadOnlyList<GachaPetData> pets, Action<GachaPetData> onDetail, Action closed)
        {
            onClosed = closed;
            int count = pets != null ? Mathf.Min(pets.Count, cards.Count) : 0;
            for (int i = 0; i < cards.Count; i++)
            {
                if (i < count)
                {
                    cards[i].Bind(pets[i], onDetail);
                    Place((RectTransform)cards[i].transform, i, count);
                }
                else
                {
                    cards[i].gameObject.SetActive(false);
                }
            }
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            var callback = onClosed;
            onClosed = null;
            callback?.Invoke();
        }

        /// <summary>1장이면 가운데 크게, 그 외에는 5열 격자.</summary>
        private static void Place(RectTransform rt, int index, int count)
        {
            if (count == 1)
            {
                rt.anchoredPosition = Vector2.zero;
                rt.localScale = Vector3.one * SingleScale;
                return;
            }
            rt.localScale = Vector3.one;
            int rows = (count + Columns - 1) / Columns;
            int row = index / Columns;
            int col = index % Columns;
            int colsInRow = Mathf.Min(Columns, count - row * Columns);
            var step = PetCardView.Size + Gap;
            float x = (col - (colsInRow - 1) * 0.5f) * step.x;
            float y = ((rows - 1) * 0.5f - row) * step.y;
            rt.anchoredPosition = new Vector2(x, y);
        }
    }
}
