using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// 상단 바: 일차·시각 칸, 만족도 칸, 코인 칸, 메뉴 버튼. (코인 + 버튼은 지금 숨김)
    /// 씬에는 예전 갈색 바(Build)가 저장돼 있고, 실행하면 RestaurantHudArt 그림으로 디자인 배치를 만든다 (씬을 다시 만들 필요 없음).
    /// 그림 에셋이 없으면 예전 갈색 바 그대로 쓴다.
    /// 메뉴 버튼은 예전 일시정지(II) 버튼을 그대로 꾸민 것이라 PauseButton 연결이 그대로 이어진다.
    /// </summary>
    public class HeaderBarView : MonoBehaviour
    {
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Button pauseButton;

        public Button PauseButton => pauseButton;

        /// <summary>코인 칸의 + 버튼. 동작이 정해지지 않아 지금은 숨겨 둔다 (RestaurantHudArt.showCoinPlus).</summary>
        public event Action CoinPlusPressed;

        // 디자인 기준 화면(1536x864) → 캔버스 기준(1920x1080)
        private const float DesignWidth = 1536f;
        private const float Scale = 1920f / DesignWidth;
        private const float Pad = 26f; // 그림 사방의 투명 여백 (디자인 px)

        /// <summary>예전 갈색 바 높이 (화면들은 이 아래에서 시작하게 만들어져 있다).</summary>
        public const float ClassicHeight = 70f;

        /// <summary>
        /// 디자인 그림 칸이 끝나는 높이 (화면 위에서부터, 캔버스 px). 칸 본체 아래 끝 y 86(디자인 px) × 1.25 ≈ 108에 여유 10.
        /// 이보다 위에 놓인 화면 요소는 칸과 겹친다.
        /// </summary>
        public const float ArtBottom = 118f;

        private static readonly Color TextMain = new Color32(0x37, 0x46, 0x58, 0xFF);
        private static readonly Color TextSub = new Color32(0x6E, 0x64, 0x5A, 0xFF);

        // 디자인 배치에서 쓰는 글자 (그림이 없으면 null → 예전 statusText/goldText만 쓴다)
        private TMP_Text dayText;
        private TMP_Text clockText;
        private TMP_Text satisfactionText;
        private TMP_Text coinText;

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

        private void Awake() => ApplyArt(RestaurantHudArt.Load());

        public void ShowPrep(int day)
        {
            statusText.text = $"{day}일차 · 영업 준비";
            if (dayText == null) return;
            dayText.text = $"{day}일차";
            clockText.text = "영업 준비";
            satisfactionText.text = "--%";
        }

        public void ShowBusiness(int day, string clock, string satisfaction)
        {
            statusText.text = $"{day}일차 · {clock}   만족도 {satisfaction}";
            if (dayText == null) return;
            dayText.text = $"{day}일차";
            clockText.text = clock;
            satisfactionText.text = satisfaction;
        }

        public void SetGold(int gold)
        {
            goldText.text = $"G {gold:N0}";
            if (coinText != null) coinText.text = gold.ToString("N0");
        }

        // ---------- 디자인 배치 ----------

        /// <summary>예전 갈색 바를 숨기고 그림 칸들을 만든다. 좌표는 00_배치_좌표.txt의 디자인 px.</summary>
        private void ApplyArt(RestaurantHudArt art)
        {
            if (art == null || art.datePanel == null || transform.Find("HudArt") != null) return;

            var font = statusText != null ? statusText.font : null;

            // 예전 바: 배경·글자는 숨기되 오브젝트는 남긴다 (다른 코드가 참조해도 안전)
            var bg = GetComponent<Image>();
            if (bg != null) { bg.color = Color.clear; bg.raycastTarget = false; }
            statusText.gameObject.SetActive(false);
            goldText.gameObject.SetActive(false);

            // 씬에 저장된 다른 디자인 장식(StatusGroup·SunIcon·GoldPlate·GoldIcon 등)도 숨긴다.
            // 남겨 두면 아래 그림 칸과 겹쳐 코인 바·해 아이콘이 두 겹으로 보인다. 메뉴 버튼만 남긴다.
            foreach (Transform child in transform)
            {
                if (pauseButton != null && child == pauseButton.transform) continue;
                child.gameObject.SetActive(false);
            }

            var root = new GameObject("HudArt", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(transform, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.SetAsFirstSibling(); // 메뉴 버튼(예전 Pause)보다 뒤

            // 03 일차·시각: 본체 (28, 28) 236x58
            AddLayer(root, "DatePanel", art.datePanel, 28, 28, 236, 58, false);
            AddLayer(root, "DateIcon", art.dateIcon, 28, 28, 236, 58, false);
            dayText = AddText(root, "Day", font, 22, TextMain, 92, 56, 74, false, TextAlignmentOptions.Left, true);
            clockText = AddText(root, "Clock", font, 16, TextSub, 166, 57, 94, false, TextAlignmentOptions.Left, true);

            // 04 만족도: 본체 (280, 28) 168x58, 글자 중심 (384, 56)
            AddLayer(root, "SatisfactionPanel", art.satisfactionPanel, 280, 28, 168, 58, false);
            AddLayer(root, "SatisfactionIcon", art.satisfactionIcon, 280, 28, 168, 58, false);
            satisfactionText = AddText(root, "Satisfaction", font, 22, TextMain, 384 - 50, 56, 100, false, TextAlignmentOptions.Center, true);

            // 05 코인: 본체 (1040, 30) 330x56, 숫자 중심 (1212, 57), + 중심 (1328, 58) 반지름 16 → 오른쪽 기준
            AddLayer(root, "CoinPanel", art.coinPanel, 1040, 30, 330, 56, true);
            if (art.coinIcon != null)
            {
                // 코인 자리: 디자인 코인 그림과 같은 중심 (1066, 58), 지름 약 60 — 그림은 농장 HUD 코인
                var icon = AddImage(root, "CoinIcon", art.coinIcon, true);
                Place(icon.rectTransform, 1066 - 31, 58 - 31, 62, 62, true);
                icon.preserveAspect = true;
            }
            coinText = AddText(root, "Coin", font, 25, TextMain, 1212 - 100, 57, 200, true, TextAlignmentOptions.Center, true);
            if (art.showCoinPlus) AddCoinPlus(root, art);

            // 06 메뉴: 본체 (1442, 28) 60x60 → 예전 Pause 버튼을 이 자리·모양으로 바꾼다
            if (pauseButton != null) StyleMenuButton(art, (RectTransform)pauseButton.transform);
        }

        /// <summary>코인 칸의 + 버튼 (지금은 숨김: RestaurantHudArt.showCoinPlus를 켜면 나온다).</summary>
        private void AddCoinPlus(RectTransform root, RestaurantHudArt art)
        {
            if (art.coinPlusButton != null) AddLayer(root, "CoinPlus", art.coinPlusButton, 1040, 30, 330, 56, true);

            var plus = new GameObject("CoinPlusButton", typeof(RectTransform), typeof(Image), typeof(Button));
            var plusRt = (RectTransform)plus.transform;
            plusRt.SetParent(root, false);
            Place(plusRt, 1328 - 22, 58 - 22, 44, 44, true); // 누르기 쉽게 반지름 16보다 조금 넓게
            plus.GetComponent<Image>().color = Color.clear; // 보이는 건 CoinPlus 그림, 이건 누르는 영역
            plus.GetComponent<Button>().onClick.AddListener(() => CoinPlusPressed?.Invoke());
        }

        private static void StyleMenuButton(RestaurantHudArt art, RectTransform button)
        {
            Place(button, 1442, 28, 60, 60, true);
            foreach (var t in button.GetComponentsInChildren<TMP_Text>(true)) t.gameObject.SetActive(false); // "II"
            foreach (Transform child in button) child.gameObject.SetActive(false); // 씬에 깔린 Skin 그림 등

            var hit = button.GetComponent<Image>();
            if (hit != null) { hit.sprite = null; hit.color = Color.clear; } // 누르는 영역만

            var panel = AddImage(button, "MenuPanel", art.menuPanel, false);
            StretchOut(panel.rectTransform, Pad);
            if (art.menuIcon != null) StretchOut(AddImage(button, "MenuIcon", art.menuIcon, false).rectTransform, Pad);

            var b = button.GetComponent<Button>();
            if (b != null)
            {
                b.targetGraphic = panel; // 누를 때 판이 살짝 어두워진다
                b.transition = Selectable.Transition.ColorTint;
                var colors = ColorBlock.defaultColorBlock;
                colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                b.colors = colors;
            }
        }

        // ---------- 작은 도우미 ----------

        /// <summary>판·아이콘 레이어: 본체 위치·크기(디자인 px)에 사방 여백을 붙인 크기로 깐다.</summary>
        private static Image AddLayer(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, bool right)
        {
            if (sprite == null) return null;
            var img = AddImage(parent, name, sprite, right);
            Place(img.rectTransform, x - Pad, y - Pad, w + Pad * 2, h + Pad * 2, right);
            return img;
        }

        private static Image AddImage(Transform parent, string name, Sprite sprite, bool right)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// 글자: 기준점(디자인 px)의 세로 가운데에 놓는다. 디자인의 Black 굵기는 Bold로 대신한다.
        /// x는 왼쪽 정렬이면 글자 왼쪽, 가운데 정렬이면 상자 왼쪽.
        /// </summary>
        private static TMP_Text AddText(Transform parent, string name, TMP_FontAsset font, float size, Color color,
            float x, float centerY, float width, bool right, TextAlignmentOptions align, bool bold)
        {
            var t = UiFactory.Label(parent, name, string.Empty, size * Scale, Vector2.zero, Vector2.one, color, align);
            if (font != null) t.font = font;
            if (bold) t.fontStyle = FontStyles.Bold;
            t.enableWordWrapping = false;
            float h = size * 1.6f;
            Place(t.rectTransform, x, centerY - h / 2f, width, h, right);
            return t;
        }

        /// <summary>디자인 px의 왼쪽 위 기준 사각형을 상단 바 안에 놓는다. right면 화면 오른쪽 끝 기준으로 붙인다.</summary>
        private static void Place(RectTransform rt, float x, float y, float w, float h, bool right)
        {
            rt.anchorMin = rt.anchorMax = right ? new Vector2(1, 1) : new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2((right ? x - DesignWidth : x) * Scale, -y * Scale);
            rt.sizeDelta = new Vector2(w * Scale, h * Scale);
        }

        /// <summary>부모를 꽉 채우되 사방으로 여백(디자인 px)만큼 밖으로 나간다.</summary>
        private static void StretchOut(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(-pad, -pad) * Scale;
            rt.offsetMax = new Vector2(pad, pad) * Scale;
        }
    }
}
