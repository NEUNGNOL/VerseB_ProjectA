using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// 화면 뼈대를 코드로 만드는 도우미. 에디터 씬 빌더에서만 호출한다.
    /// 런타임에 늘어나는 요소(재료 칸 등)는 여기서 만든 템플릿을 Instantiate로 복제한다.
    /// 좌표는 부모 중심 기준(anchor = center).
    /// </summary>
    public static class UiFactory
    {
        public static TMP_FontAsset Font;
        public static Sprite RoundSprite;  // 둥근 사각형 (9-slice)
        public static Sprite CircleSprite; // 원

        public static RectTransform Rect(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>부모를 가득 채우는 영역. 여백(left, right, top, bottom) 지정 가능.</summary>
        public static RectTransform Stretch(Transform parent, string name,
            float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Box(Transform parent, string name, Vector2 pos, Vector2 size, Color color,
            bool round = true, bool outline = false)
        {
            var rt = Rect(parent, name, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (round && RoundSprite != null)
            {
                img.sprite = RoundSprite;
                img.type = Image.Type.Sliced;
            }
            if (outline) AddOutline(img.gameObject);
            return img;
        }

        public static Image Circle(Transform parent, string name, Vector2 pos, float diameter, Color color,
            bool outline = false)
        {
            var rt = Rect(parent, name, pos, new Vector2(diameter, diameter));
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (CircleSprite != null) img.sprite = CircleSprite;
            if (outline) AddOutline(img.gameObject);
            return img;
        }

        public static TMP_Text Label(Transform parent, string name, string text, float fontSize,
            Vector2 pos, Vector2 size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Rect(parent, name, pos, size);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) tmp.font = Font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.enableWordWrapping = true;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        /// <summary>배경 + 가운데 라벨("Label")이 있는 버튼.</summary>
        public static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size,
            Color background, Color textColor, float fontSize = 28, bool circle = false, bool outline = false)
        {
            var img = circle
                ? Circle(parent, name, pos, size.x, background, outline)
                : Box(parent, name, pos, size, background, true, outline);
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            Label(img.transform, "Label", label, fontSize, Vector2.zero, size, textColor);
            return button;
        }

        /// <summary>흰 바탕 작은 설명 태그 (스케치의 회색 주석 대신 실제 화면 안내용).</summary>
        public static TMP_Text Tag(Transform parent, string name, string text, Vector2 pos, float width = 260)
        {
            var bg = Box(parent, name, pos, new Vector2(width, 34), UiTheme.Header);
            var t = Label(bg.transform, "Text", text, 18, Vector2.zero, new Vector2(width - 12, 34), UiTheme.TextLight);
            return t;
        }

        /// <summary>왼쪽 기준으로 채워지는 게이지. 채움 정도는 fill.localScale.x(0~1)로 조절.</summary>
        public static RectTransform Gauge(Transform parent, string name, Vector2 pos, Vector2 size, Color fillColor)
        {
            var bg = Box(parent, name, pos, size, UiTheme.Grey);
            var fill = Box(bg.transform, "Fill", Vector2.zero, Vector2.zero, fillColor);
            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.localScale = new Vector3(0f, 1f, 1f);
            return rt;
        }

        public static void AddOutline(GameObject go)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = UiTheme.Line;
            o.effectDistance = new Vector2(2f, -2f);
        }

        /// <summary>
        /// 그림 아이콘 자리. 같은 이름의 자식이 있으면 그것을 쓰고, 없으면 런타임에 만든다
        /// (씬을 다시 만들지 않아도 아이콘이 붙도록). sprite가 null이면 숨긴다.
        /// </summary>
        public static Image SetIcon(Transform parent, string name, Sprite sprite, Vector2 pos, float size)
        {
            var child = parent.Find(name);
            Image img;
            if (child != null)
            {
                img = child.GetComponent<Image>();
            }
            else
            {
                if (sprite == null) return null;
                img = Rect(parent, name, pos, new Vector2(size, size)).gameObject.AddComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            img.sprite = sprite;
            img.gameObject.SetActive(sprite != null);
            return img;
        }

        /// <summary>예전 씬에 남아 있는 안내 태그 등을 이름으로 찾아 숨긴다 (씬을 다시 만들지 않아도 되도록).</summary>
        public static void HideByName(Transform root, params string[] names)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (System.Array.IndexOf(names, t.name) >= 0) t.gameObject.SetActive(false);
            }
        }

        public static string FirstLetter(string name) =>
            string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1);
    }
}
