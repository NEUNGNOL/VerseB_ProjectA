using System;
using Farm.Data;
using Farm.Restaurant;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// A. 주문 화면 (카운터 구도): 손님이 왼쪽에서 걸어 들어와 카운터 뒤에 서고,
    /// 말풍선으로 주문한 뒤 [오케이]. 서빙 후에는 같은 자리에서 반응하고 오른쪽으로 나간다.
    /// 손님 그림은 CustomerData.Portrait가 있으면 그것을, 없으면 도형 캐릭터를 쓴다.
    /// </summary>
    public class OrderScreenView : MonoBehaviour
    {
        [SerializeField] private CustomerView customer;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private GameObject bubble;
        [SerializeField] private TMP_Text bubbleText;
        [SerializeField] private TMP_Text typeText;
        [SerializeField] private Button okButton;
        [SerializeField] private TMP_Text recallText;

        public event Action OkPressed;

        private static readonly Vector2 CustomerFeet = new Vector2(-480, -505); // 화면 아래 끝 (카운터가 하반신을 가린다)

        public void Build()
        {
            var bg = gameObject.AddComponent<Image>();
            bg.color = UiTheme.Floor;

            // 벽
            var wall = UiFactory.Box(transform, "Wall", new Vector2(0, 110), new Vector2(1920, 760), UiTheme.Background, false);
            wall.raycastTarget = false;

            // 손님 (카운터보다 먼저 그려서 카운터 뒤에 선다)
            var customerRoot = UiFactory.Rect(transform, "Customer", CustomerFeet, new Vector2(360, 10));
            customer = customerRoot.gameObject.AddComponent<CustomerView>();
            customer.Build();

            // 카운터
            var counter = UiFactory.Box(transform, "Counter", new Vector2(0, -330), new Vector2(1920, 340), UiTheme.Wood, false);
            counter.raycastTarget = false;
            var counterTop = UiFactory.Box(transform, "CounterTop", new Vector2(0, -170), new Vector2(1920, 24), UiTheme.Line, false);
            counterTop.raycastTarget = false;

            var nameTag = UiFactory.Box(transform, "NameTag", new Vector2(-480, -250), new Vector2(300, 60), UiTheme.Cream, true, true);
            nameText = UiFactory.Label(nameTag.transform, "Text", "손님", 30, Vector2.zero, new Vector2(290, 56), UiTheme.Text);

            // 말풍선 (꼬리는 말풍선 왼쪽 가장자리 뒤에서 손님 머리 쪽으로 튀어나온다)
            var bubbleRoot = UiFactory.Rect(transform, "BubbleRoot", Vector2.zero, new Vector2(1920, 1010));
            bubble = bubbleRoot.gameObject;
            var tail = UiFactory.Box(bubbleRoot, "BubbleTail", new Vector2(-105, 220), new Vector2(70, 70), Color.white, false, true);
            tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            tail.raycastTarget = false;
            var box = UiFactory.Box(bubbleRoot, "Bubble", new Vector2(300, 250), new Vector2(820, 200), Color.white, true, true);
            box.raycastTarget = false;
            // 꼬리의 테두리가 말풍선 안쪽으로 보이지 않게 말풍선 위에 흰 패치를 덮는다
            var patch = UiFactory.Box(bubbleRoot, "TailPatch", new Vector2(-108, 220), new Vector2(22, 66), Color.white, false);
            patch.raycastTarget = false;
            bubbleText = UiFactory.Label(box.transform, "Text", "\"...\"", 34, Vector2.zero, new Vector2(760, 180), UiTheme.Text);
            typeText = UiFactory.Label(bubbleRoot, "OrderType", "재료형", 22, new Vector2(-80, 375),
                new Vector2(500, 34), UiTheme.Header, TextAlignmentOptions.Left);

            okButton = UiFactory.CreateButton(transform, "OkButton", "오케이", new Vector2(300, 40), new Vector2(260, 90),
                UiTheme.Cream, UiTheme.Text, 36, false, true);

            // 주문 다시 보기 카드 (카운터 위)
            var recall = UiFactory.Box(transform, "RecallCard", new Vector2(760, -250), new Vector2(200, 220), Color.white, true, true);
            recallText = UiFactory.Label(recall.transform, "Text", "!", 80, Vector2.zero, new Vector2(180, 200), UiTheme.Text);
        }

        private void Awake()
        {
            UiFactory.HideByName(transform, "BadgeNote", "RecallNote", "RecallCard");
            RestaurantBackdrop.Ensure(transform); // 식당 실내 배경 (씬을 다시 만들 필요 없음)
            okButton.onClick.AddListener(() =>
            {
                okButton.interactable = false;
                OkPressed?.Invoke();
            });
        }

        /// <summary>새 손님 등장 → 도착하면 말풍선과 [오케이]를 보여준다.</summary>
        public void PresentOrder(Order order)
        {
            gameObject.SetActive(true);
            nameText.text = order.Customer.DisplayName;
            SetBubbleVisible(false);
            customer.PlayEnter(order.Customer, () =>
            {
                typeText.text = string.Empty; // 주문 유형은 데이터에만 둔다 (화면에 표시하지 않음)
                bubbleText.text = OrderTexts.Bubble(order);
                // 그림형(펫) 주문은 글자 대신 [재료 그림] + [기호 그림]으로 보여 준다 (그림이 없으면 글자 그대로)
                SetBubbleIcon(null);
                if (!ShowPictureOrder(order)) HidePictureOrder();
                SetBubbleVisible(true);
                okButton.gameObject.SetActive(true);
                okButton.interactable = true;
            });
        }

        /// <summary>서빙 후: 같은 손님이 반응 대사 + 동작 → 오른쪽으로 퇴장 → done.</summary>
        public void PlayReaction(CustomerData who, JudgeGrade grade, string headline, string line, Action done)
        {
            gameObject.SetActive(true);
            nameText.text = who.DisplayName;
            customer.StandAt(who);
            typeText.text = headline;
            bubbleText.text = line;
            SetBubbleIcon(null);
            HidePictureOrder();
            SetBubbleVisible(true);
            okButton.gameObject.SetActive(false);
            customer.PlayReaction(grade, () =>
            {
                SetBubbleVisible(false);
                nameText.text = string.Empty;
                customer.PlayExit(done);
            });
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>벽에 걸린 메뉴판에 오늘 팔 요리(그림 + 이름 + 가격)를 적는다.</summary>
        public void SetMenu(System.Collections.Generic.IReadOnlyList<RecipeData> recipes) =>
            RestaurantBackdrop.SetMenu(transform, recipes);

        private void SetBubbleIcon(Sprite icon)
        {
            UiFactory.SetIcon(bubbleText.transform.parent, "WantIcon", icon, new Vector2(-310, 0), 160);
            bubbleText.rectTransform.anchoredPosition = icon != null ? new Vector2(90, 0) : Vector2.zero;
            bubbleText.rectTransform.sizeDelta = icon != null ? new Vector2(580, 180) : new Vector2(760, 180);
        }

        // ---------- 그림형 주문: [재료] + [기호] ----------

        private const string PictureRootName = "PictureOrder";
        private RestaurantOrderArt orderArt;
        private bool orderArtLoaded;

        /// <summary>
        /// 그림형 주문을 그림으로 보여 준다. 디자인(02_주문_펫손님_그림말풍선) 배치:
        /// 재료 그림 + "+" + 기호 그림을 말풍선 가운데에 놓는다. 그릴 수 없으면 false (글자로 둔다).
        /// </summary>
        private bool ShowPictureOrder(Order order)
        {
            if (!order.IsPicture || order.WantedIngredient == null || order.WantedIngredient.Icon == null) return false;
            if (!orderArtLoaded) { orderArt = RestaurantOrderArt.Load(); orderArtLoaded = true; }
            if (orderArt == null) return false;

            var box = bubbleText.transform.parent;
            var root = box.Find(PictureRootName) as RectTransform;
            if (root == null) root = BuildPictureOrder(box);

            // 기호: 노션 그림형 주문 규칙과 같은 우선순위 (따뜻한 것 → 빨간 것 → 국물 → 하트)
            var tags = order.WantedTags;
            var tagImage = root.Find("Tag").GetComponent<Image>();
            var tagRaw = root.Find("TagCrop").GetComponent<RawImage>();
            var tagText = root.Find("TagSymbol").GetComponent<TMP_Text>();
            tagImage.gameObject.SetActive(false);
            tagRaw.gameObject.SetActive(false);
            tagText.gameObject.SetActive(false);
            if ((tags & DishTag.Warm) != 0)
            {
                // 사우나 기호 ♨ (기호 폰트가 없으면 그림)
                if (!SetSymbolTag(tagText, orderArt.warmSymbol, orderArt.symbolFont, orderArt.warmSymbolColor))
                    SetCroppedTag(tagRaw, orderArt.warm, orderArt.warmCrop);
            }
            else if ((tags & DishTag.Red) != 0)
            {
                if (orderArt.red != null) SetCroppedTag(tagRaw, orderArt.red, orderArt.redCrop);
                else SetTag(tagImage, FxArt.Circle, orderArt.redColor); // 빨간 것 그림이 아직 없어 빨간 동그라미로
            }
            // 국물: 기호 그림은 아트팀 작업 전이라 예전처럼 글자로 ([국물])
            else if ((tags & DishTag.Soup) != 0) SetSymbolTag(tagText, "[국물]", bubbleText.font, TextColor, 40);
            // 하트: 예전 ♥ 글자 (레스토랑 폰트에 ♥가 있다)
            else SetSymbolTag(tagText, "\u2665", bubbleText.font, HeartColor);

            if (!tagImage.gameObject.activeSelf && !tagRaw.gameObject.activeSelf && !tagText.gameObject.activeSelf) return false; // 기호 그림이 비어 있으면 글자로

            var ingredient = root.Find("Ingredient").GetComponent<Image>();
            ingredient.sprite = order.WantedIngredient.Icon;
            root.gameObject.SetActive(true);
            bubbleText.gameObject.SetActive(false);
            return true;
        }

        private void HidePictureOrder()
        {
            var root = bubbleText.transform.parent.Find(PictureRootName);
            if (root != null) root.gameObject.SetActive(false);
            bubbleText.gameObject.SetActive(true);
        }

        /// <summary>
        /// 말풍선 안에 그림 자리를 만든다 (디자인 목업 비율을 말풍선 크기에 맞춤):
        /// 재료 중심 -95 · 크기 120, "+" 가운데, 기호 중심 +92.
        /// 기호는 잘라 쓰는 그림(TagCrop, 높이 80)이 기본이고, 빨간 동그라미 대체(Tag)만 64.
        /// </summary>
        private RectTransform BuildPictureOrder(Transform box)
        {
            var root = UiFactory.Rect(box, PictureRootName, Vector2.zero, new Vector2(760, 180));

            var ingredient = UiFactory.Rect(root, "Ingredient", new Vector2(-95, 0), new Vector2(120, 120)).gameObject.AddComponent<Image>();
            ingredient.preserveAspect = true;
            ingredient.raycastTarget = false;

            var plus = UiFactory.Label(root, "Plus", "+", 52, new Vector2(0, 2), new Vector2(60, 70),
                new Color32(0x37, 0x46, 0x58, 0xFF));
            plus.font = bubbleText.font;
            plus.fontStyle = TMPro.FontStyles.Bold;

            var tag = UiFactory.Rect(root, "Tag", new Vector2(92, 0), new Vector2(64, 64)).gameObject.AddComponent<Image>();
            tag.preserveAspect = true;
            tag.raycastTarget = false;

            var crop = UiFactory.Rect(root, "TagCrop", new Vector2(92, 0), new Vector2(80, 80)).gameObject.AddComponent<RawImage>();
            crop.raycastTarget = false;

            var symbol = UiFactory.Label(root, "TagSymbol", string.Empty, 84, new Vector2(92, 4), new Vector2(110, 110), Color.white);
            symbol.enableWordWrapping = false;
            return root;
        }

        /// <summary>글자 기호(♨ 등)를 기호 폰트로 쓴다. 기호나 폰트가 없으면 false.</summary>
        private static readonly Color TextColor = new Color32(0x37, 0x46, 0x58, 0xFF);
        private static readonly Color HeartColor = new Color32(0xE8, 0x4A, 0x5F, 0xFF);

        private static bool SetSymbolTag(TMP_Text text, string symbol, TMP_FontAsset font, Color color, float size = 84f)
        {
            if (string.IsNullOrEmpty(symbol) || font == null) return false;
            text.font = font;
            text.fontSize = size;
            text.text = symbol;
            text.color = color;
            text.gameObject.SetActive(true);
            return true;
        }

        private static void SetTag(Image image, Sprite sprite, Color color)
        {
            if (sprite == null) return;
            image.sprite = sprite;
            image.color = color;
            image.gameObject.SetActive(true);
        }

        /// <summary>그림의 일부만 보여 준다 (하트 여러 개가 그려진 그림에서 하나만). crop 폭이 0이면 그림 전체.</summary>
        private static void SetCroppedTag(RawImage raw, Sprite sprite, RectInt crop)
        {
            if (sprite == null || sprite.texture == null) return;
            var tex = sprite.texture;
            var area = sprite.textureRect; // 아틀라스에 묶여 있어도 맞도록 스프라이트 자리를 기준으로
            if (crop.width <= 0 || crop.height <= 0) crop = new RectInt(0, 0, (int)area.width, (int)area.height);

            // crop은 왼쪽 위 기준 → 텍스처 UV는 왼쪽 아래 기준
            float x = area.x + crop.x;
            float y = area.y + (area.height - crop.y - crop.height);
            raw.texture = tex;
            raw.uvRect = new Rect(x / tex.width, y / tex.height, (float)crop.width / tex.width, (float)crop.height / tex.height);

            // 잘라 낸 부분의 비율을 유지한다 (높이 기준)
            var rt = raw.rectTransform;
            float h = rt.sizeDelta.y;
            rt.sizeDelta = new Vector2(h * crop.width / crop.height, h);
            raw.gameObject.SetActive(true);
        }

        private void SetBubbleVisible(bool visible)
        {
            bubble.SetActive(visible);
            if (!visible) okButton.gameObject.SetActive(false);
        }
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
            else s += " + [♥]"; // 하트 = 이 재료만 들어간 요리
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
