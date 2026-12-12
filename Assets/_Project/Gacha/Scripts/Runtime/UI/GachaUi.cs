using System;
using Gacha.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gacha.UI
{
    /// <summary>
    /// 가챠 화면 뼈대를 코드로 만드는 도우미 + 색. 화면 Build()는 에디터 씬 빌더에서만 부른다.
    /// 좌표는 부모 중심 기준(anchor = center). 레스토랑 UiFactory와 같은 방식이다.
    /// </summary>
    public static class GachaUi
    {
        public static TMP_FontAsset Font;
        public static Sprite RoundSprite;    // 크게 둥근 사각형 (9-slice)
        public static Sprite GlowSprite;     // 가운데가 밝은 원 (카드 뒤 빛)
        public static Sprite GradientSprite; // 크림 → 살구 세로 그라데이션 (배경)

        // 펫 그림(수채화 · 파스텔)에서 뽑은 색
        public static readonly Color Background = new Color32(0xFF, 0xF8, 0xEE, 0xFF); // 크림
        public static readonly Color Panel = new Color32(0xFF, 0xFD, 0xF8, 0xFF);      // 따뜻한 흰색
        public static readonly Color PanelEdge = new Color32(0xF3, 0xD9, 0xC6, 0xFF);  // 패널 테두리 (연한 살구)
        public static readonly Color Banner = new Color32(0xFF, 0xE6, 0xD3, 0xFF);     // 배너 바탕
        public static readonly Color Ink = new Color32(0x6B, 0x4F, 0x45, 0xFF);        // 글자 (따뜻한 갈색)
        public static readonly Color SubInk = new Color32(0xA0, 0x85, 0x78, 0xFF);
        public static readonly Color Accent = new Color32(0xFF, 0xA3, 0x85, 0xFF);     // 살구
        public static readonly Color AccentDark = new Color32(0xE5, 0x7F, 0x62, 0xFF);
        public static readonly Color Dim = new Color32(0x5A, 0x3E, 0x36, 0x80);        // 팝업 뒤 (따뜻한 갈색 반투명)
        public static readonly Color ShadowColor = new Color32(0x8A, 0x5A, 0x48, 0x26);     // 부드러운 그림자
        public static readonly Color Disabled = new Color32(0xE6, 0xDB, 0xD3, 0xFF);

        public static Color GradeColor(PetGrade grade)
        {
            switch (grade)
            {
                case PetGrade.Rare: return new Color32(0xB4, 0xB8, 0xF2, 0xFF);   // 라벤더
                case PetGrade.Mythic: return new Color32(0xF4, 0xC9, 0x6B, 0xFF); // 꿀빛 금색
                default: return new Color32(0xAE, 0xDC, 0xC0, 0xFF);              // 민트
            }
        }

        /// <summary>등급 글자색 (파스텔 바탕 위에서 읽히도록 진하게).</summary>
        public static Color GradeInk(PetGrade grade)
        {
            switch (grade)
            {
                case PetGrade.Rare: return new Color32(0x5E, 0x63, 0xB8, 0xFF);
                case PetGrade.Mythic: return new Color32(0xA8, 0x6A, 0x10, 0xFF);
                default: return new Color32(0x3F, 0x8A, 0x60, 0xFF);
            }
        }

        public static Color ElementColor(PetElement element)
        {
            switch (element)
            {
                case PetElement.Fire: return new Color32(0xF4, 0x9A, 0x8A, 0xFF);
                case PetElement.Water: return new Color32(0x8E, 0xC5, 0xF0, 0xFF);
                case PetElement.Earth: return new Color32(0xD2, 0xAE, 0x86, 0xFF);
                case PetElement.Wind: return new Color32(0x9A, 0xDC, 0xC4, 0xFF);
                case PetElement.Light: return new Color32(0xF6, 0xDA, 0x7A, 0xFF);
                default: return new Color32(0xD0, 0xC8, 0xC2, 0xFF);
            }
        }

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        public static RectTransform Rect(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>부모를 가득 채우는 영역.</summary>
        public static RectTransform Stretch(Transform parent, string name)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>부모의 모서리에 붙인다. corner: (0,1)=좌상단, (1,1)=우상단, (1,0)=우하단.</summary>
        public static void Anchor(RectTransform rt, Vector2 corner, Vector2 offset)
        {
            rt.anchorMin = corner;
            rt.anchorMax = corner;
            rt.pivot = corner;
            rt.anchoredPosition = offset;
        }

        public static Image Box(Transform parent, string name, Vector2 pos, Vector2 size, Color color, bool round = true)
        {
            var rt = Rect(parent, name, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (round && RoundSprite != null)
            {
                img.sprite = RoundSprite;
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        public static TMP_Text Label(Transform parent, string name, string text, float fontSize, Vector2 pos,
            Vector2 size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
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

        /// <summary>둥근 버튼 + 가운데 글자 + 아래 그림자.</summary>
        public static Button Button(Transform parent, string name, string text, float fontSize, Vector2 pos,
            Vector2 size, Color color, Color textColor)
        {
            var img = Box(parent, name, pos, size, color);
            AddShadow(img);
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.55f);
            button.colors = colors;
            Label(img.transform, "Text", text, fontSize, Vector2.zero, size, textColor);
            return button;
        }

        /// <summary>아래로 살짝 내려간 연한 그림자 (UI Shadow 효과라 위치를 옮겨도 따라간다).</summary>
        public static void AddShadow(Graphic graphic, float drop = 6f)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = ShadowColor;
            shadow.effectDistance = new Vector2(0, -drop);
        }

        /// <summary>부드러운 원형 빛. 요소보다 먼저 만들어야 뒤에 그려진다.</summary>
        public static Image Glow(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var rt = Rect(parent, name, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = GlowSprite;
            img.color = color;
            img.raycastTarget = false;
            if (GlowSprite == null) img.enabled = false; // 빛 그림이 없으면 네모가 보이지 않게 끈다
            return img;
        }

        /// <summary>버튼 글자 바꾸기 (Button 아래 "Text").</summary>
        public static void SetButtonText(Button button, string text)
        {
            var label = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
            if (label != null) label.text = text;
        }

        /// <summary>코드로 리스너를 다시 건다 (씬에 저장되는 리스너는 쓰지 않는다).</summary>
        public static void OnClick(Button button, Action action)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => action());
        }
    }
}
