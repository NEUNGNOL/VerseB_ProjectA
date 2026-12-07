using System;
using Farm.Data;
using Farm.Restaurant;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// A. 주문 화면: 손님(인간·펫) + 종족 배지 + 말풍선(인간 = 대사, 펫 = 그림) + [오케이].
    /// 손님 그림은 아트가 나오기 전까지 흰 실루엣으로 둔다.
    /// </summary>
    public class OrderScreenView : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text speciesBadge;
        [SerializeField] private TMP_Text bubbleText;
        [SerializeField] private TMP_Text typeText;
        [SerializeField] private TMP_Text reactionText;
        [SerializeField] private Button okButton;
        [SerializeField] private TMP_Text recallText;

        public event Action OkPressed;

        public void Build()
        {
            var bg = gameObject.AddComponent<Image>();
            bg.color = UiTheme.Floor;

            // 벽과 바닥
            var wall = UiFactory.Box(transform, "Wall", new Vector2(0, 110), new Vector2(1920, 760), UiTheme.Background, false);
            wall.raycastTarget = false;

            // 손님 실루엣
            var head = UiFactory.Circle(transform, "CustomerHead", new Vector2(-560, 140), 220, Color.white, true);
            head.raycastTarget = false;
            var body = UiFactory.Box(transform, "CustomerBody", new Vector2(-560, -200), new Vector2(340, 440), Color.white, true, true);
            body.raycastTarget = false;
            nameText = UiFactory.Label(transform, "CustomerName", "손님", 30, new Vector2(-560, -440),
                new Vector2(400, 50), UiTheme.Text);

            var badge = UiFactory.Box(transform, "SpeciesBadge", new Vector2(-560, 300), new Vector2(140, 46), UiTheme.Cream, true, true);
            speciesBadge = UiFactory.Label(badge.transform, "Text", "인간", 22, Vector2.zero, new Vector2(140, 46), UiTheme.Text);
            UiFactory.Tag(transform, "BadgeNote", "종족 배지 탭 → 지식 카드 (예정)", new Vector2(-560, 360), 330);

            // 말풍선
            var bubble = UiFactory.Box(transform, "Bubble", new Vector2(250, 220), new Vector2(820, 200), Color.white, true, true);
            bubbleText = UiFactory.Label(bubble.transform, "Text", "\"...\"", 34, Vector2.zero, new Vector2(760, 180), UiTheme.Text);
            typeText = UiFactory.Label(transform, "OrderType", "재료형", 20, new Vector2(-70, 345),
                new Vector2(200, 30), UiTheme.Header, TextAlignmentOptions.Left);
            var tail = UiFactory.Box(transform, "BubbleTail", new Vector2(-180, 160), new Vector2(60, 60), Color.white, false);
            tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            tail.transform.SetSiblingIndex(bubble.transform.GetSiblingIndex());

            okButton = UiFactory.CreateButton(transform, "OkButton", "오케이", new Vector2(250, 20), new Vector2(260, 90),
                UiTheme.Cream, UiTheme.Text, 36, false, true);

            reactionText = UiFactory.Label(transform, "Reaction", "", 26, new Vector2(250, -120),
                new Vector2(820, 120), UiTheme.Header);

            // 주문 다시 보기 카드
            UiFactory.Tag(transform, "RecallNote", "주문 다시 보기", new Vector2(760, -110), 180);
            var recall = UiFactory.Box(transform, "RecallCard", new Vector2(760, -250), new Vector2(200, 220), Color.white, true, true);
            recallText = UiFactory.Label(recall.transform, "Text", "!", 80, Vector2.zero, new Vector2(180, 200), UiTheme.Text);
        }

        private void Awake()
        {
            okButton.onClick.AddListener(() => OkPressed?.Invoke());
        }

        /// <summary>새 주문 표시. lastReaction은 바로 전 손님 반응(없으면 빈 문자열).</summary>
        public void Show(Order order, string lastReaction)
        {
            gameObject.SetActive(true);
            nameText.text = order.Customer.DisplayName;
            speciesBadge.text = order.Customer.Species == Species.Pet ? "펫" : "인간";
            typeText.text = OrderTexts.TypeName(order.Type);
            bubbleText.text = OrderTexts.Bubble(order);
            reactionText.text = lastReaction ?? string.Empty;
            okButton.interactable = true;
        }

        public void Hide() => gameObject.SetActive(false);
    }

    /// <summary>주문 표시용 문자열 (주문 화면과 조리 화면의 손님 노트가 같이 쓴다).</summary>
    public static class OrderTexts
    {
        public static string Bubble(Order order)
        {
            if (!order.IsPicture) return $"\"{order.DisplayText}\"";

            // 그림형: 아이콘이 생기기 전까지 [그림] 텍스트로 대신한다.
            var s = order.WantedIngredient != null ? $"[{order.WantedIngredient.DisplayName}]" : "[?]";
            if ((order.WantedTags & DishTag.Warm) != 0) s += " + [따뜻한 것]";
            else if ((order.WantedTags & DishTag.Red) != 0) s += " + [빨간 것]";
            else if ((order.WantedTags & DishTag.Soup) != 0) s += " + [국물]";
            else s += " + [ ]";
            return s;
        }

        public static string TypeName(OrderType type)
        {
            switch (type)
            {
                case OrderType.Ingredient: return "재료형 주문";
                case OrderType.Picture: return "그림형 주문";
                case OrderType.Feeling: return "느낌형 주문";
                case OrderType.Rumor: return "소문형 주문";
                case OrderType.Name: return "이름형 주문";
                default: return type.ToString();
            }
        }
    }
}
