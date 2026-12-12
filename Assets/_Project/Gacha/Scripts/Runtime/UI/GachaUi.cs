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
        public static Sprite RoundSprite;

        public static readonly Color Background = new Color32(0xFF, 0xF6, 0xE9, 0xFF);
        public static readonly Color Panel = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        public static readonly Color Ink = new Color32(0x4A, 0x3B, 0x33, 0xFF);
        public static readonly Color SubInk = new Color32(0x8A, 0x78, 0x6C, 0xFF);
        public static readonly Color Accent = new Color32(0xFF, 0x8A, 0x5B, 0xFF);
        public static readonly Color AccentDark = new Color32(0xE0, 0x6A, 0x3D, 0xFF);
        public static readonly Color Dim = new Color(0f, 0f, 0f, 0.55f);
        public static readonly Color Disabled = new Color32(0xC9, 0xBF, 0xB7, 0xFF);

        public static Color GradeColor(PetGrade grade)
        {
            switch (grade)
            {
                case PetGrade.Rare: return new Color32(0x7B, 0x8C, 0xF0, 0xFF);
                case PetGrade.Mythic: return new Color32(0xF2, 0xB6, 0x3A, 0xFF);
                default: return new Color32(0x9C, 0xC4, 0x8A, 0xFF);
            }
        }

        public static Color ElementColor(PetElement element)
        {
            switch (element)
            {
                case PetElement.Fire: return new Color32(0xF2, 0x6B, 0x5B, 0xFF);
                case PetElement.Water: return new Color32(0x5B, 0xA8, 0xF2, 0xFF);
                case PetElement.Earth: return new Color32(0xB8, 0x8A, 0x5A, 0xFF);
                case PetElement.Wind: return new Color32(0x6F, 0xCF, 0xB0, 0xFF);
                case PetElement.Light: return new Color32(0xF5, 0xD0, 0x4C, 0xFF);
                default: return new Color32(0xBB, 0xBB, 0xBB, 0xFF);
            }
        }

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

        /// <summary>둥근 버튼 + 가운데 글자.</summary>
        public static Button Button(Transform parent, string name, string text, float fontSize, Vector2 pos,
            Vector2 size, Color color, Color textColor)
        {
            var img = Box(parent, name, pos, size, color);
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            Label(img.transform, "Text", text, fontSize, Vector2.zero, size, textColor);
            return button;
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
