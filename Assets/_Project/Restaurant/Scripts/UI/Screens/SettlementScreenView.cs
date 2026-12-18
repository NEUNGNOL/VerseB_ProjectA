using System;
using System.Collections.Generic;
using Farm.Data;
using Farm.Restaurant;
using ProjectA.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// 영업 종료 후 하루 정산 (디자인: Intro/Sprites/UI/System/영엉 정산, 목업 09_목업/01_정산).
    /// 왼쪽 주인공(리안/루네), 가운데 정산 카드(매출 · 오늘 번 돈 · 손님 반응 · 만족도 | 오늘의 기록), 아래 성장 버튼 3개 + 다음 날로.
    /// 오늘의 기록: 인기 요리, 새로 알게 된 것(금기 실수), 마을 소문. 레시피 도감 등록 칸은 도감 기능이 생기면 추가한다.
    /// </summary>
    public class SettlementScreenView : MonoBehaviour
    {
        [Serializable]
        public class Art
        {
            public Sprite background;
            public Sprite heroMale;
            public Sprite heroFemale;
            public Sprite card;
            public Sprite ribbon;
            public Sprite coin;
            public Sprite barTrack;
            public Sprite barFill;
            public Sprite barMask;
            [Tooltip("완벽 · 괜찮음 · 실패 · 금기 순서")]
            public Sprite[] gradeChips = new Sprite[4];
            public Sprite tileBlank;
            public Sprite tileKnowledge;
            public Sprite tileRumor;
            public Sprite buttonSeedShop;
            public Sprite buttonRecipeBook;
            public Sprite buttonKitchen;
            public Sprite buttonNextDay;
        }

        [SerializeField] private Art art = new Art();
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button nextDayButton;
        [SerializeField] private Button seedShopButton;
        [SerializeField] private Image hero;
        [SerializeField] private TMP_Text salesLabel;
        [SerializeField] private TMP_Text salesValue;
        [SerializeField] private TMP_Text tipValue;
        [SerializeField] private TMP_Text earnedValue;
        [SerializeField] private TMP_Text guestCount;
        [SerializeField] private RectTransform reactionBar;
        [SerializeField] private TMP_Text[] chipCounts = new TMP_Text[4];
        [SerializeField] private TMP_Text satisfactionValue;
        [SerializeField] private Image satisfactionFill;
        [SerializeField] private GameObject popularRow;
        [SerializeField] private Image popularIcon;
        [SerializeField] private TMP_Text popularText;
        [SerializeField] private GameObject knowledgeRow;
        [SerializeField] private TMP_Text knowledgeText;
        [SerializeField] private GameObject rumorRow;
        [SerializeField] private TMP_Text rumorText;
        [SerializeField] private TMP_Text rumorProgress;
        [Tooltip("'로비로' 버튼으로 여는 씬 이름 (Build Settings에 등록되어 있어야 함)")]
        [SerializeField] private string lobbySceneName = "Entry";

        public event Action NextDayPressed;
        /// <summary>[씨앗 상점]. 구독자가 있으면 그쪽이 하루를 마무리·저장한 뒤 GoToSeedShop을 부른다. 없으면 바로 간다.</summary>
        public event Action SeedShopPressed;
        /// <summary>예전 '로비로' 버튼 이벤트. 지금은 상단 메뉴(≡)에서 로비로 가서 이 화면에는 버튼이 없다.</summary>
#pragma warning disable 0067
        public event Action LobbyPressed;
#pragma warning restore 0067

        private static readonly Color Ink = new Color32(0x4A, 0x3A, 0x30, 0xFF);
        private static readonly Color Sub = new Color32(0x8A, 0x78, 0x6C, 0xFF);
        private static readonly Color Gold = new Color32(0xC5, 0x8A, 0x2E, 0xFF);
        private static readonly Color Line = new Color(0.83f, 0.71f, 0.47f, 0.55f);
        /// <summary>완벽 · 괜찮음 · 실패 · 금기 막대 색 (서빙 반응 화면과 같은 색)</summary>
        private static readonly Color[] GradeColors =
        {
            new Color32(0xEC, 0xB1, 0x55, 0xFF), new Color32(0x7E, 0xA2, 0x90, 0xFF),
            new Color32(0x96, 0xA5, 0xC3, 0xFF), new Color32(0xB1, 0x67, 0x79, 0xFF),
        };
        private static readonly JudgeGrade[] Grades = { JudgeGrade.Perfect, JudgeGrade.Okay, JudgeGrade.Fail, JudgeGrade.Disliked };
        private static readonly string[] GradeNames = { "완벽", "괜찮음", "실패", "금기" };
        private const float BarWidth = 541f;

        /// <summary>에디터(씬 빌더 · 스킨 도구)에서 부른다. art를 먼저 채워 두어야 그림이 들어간다.</summary>
        public void Build()
        {
            var root = transform;
            var rootImage = GetComponent<Image>();
            if (rootImage == null) rootImage = gameObject.AddComponent<Image>();
            rootImage.color = Color.clear; // 아래 화면 클릭을 막는 투명 판

            Img(root, "Background", art.background, new Vector2(0, 35), new Vector2(1920, 1080), false);
            hero = Img(root, "Hero", art.heroMale, new Vector2(-668, -53), new Vector2(676, 1014));
            Img(root, "Card", art.card, new Vector2(296, 50), new Vector2(1256, 735));
            Img(root, "Ribbon", art.ribbon, new Vector2(296, 422.5f), new Vector2(671, 132));
            titleText = Text(root, "Title", "오늘의 영업 정산", 36, new Vector2(296, 428), new Vector2(560, 60), Color.white, TextAlignmentOptions.Center, true);

            // 왼쪽 열
            const float L = -285f, R = 256f;
            Left(root, "SalesTitle", "매출", 28, L, 325, true);
            salesLabel = Left(root, "SalesLabel", "요리 판매 · 0그릇", 22, L, 274, false, Sub);
            salesValue = Right(root, "SalesValue", "+0", 24, R, 274);
            Left(root, "TipLabel", "팁", 22, L, 231, false, Sub);
            tipValue = Right(root, "TipValue", "+0", 24, R, 231);
            Rule(root, "Rule1", new Vector2((L + R) / 2f, 205), new Vector2(R - L, 2));
            Left(root, "EarnedTitle", "오늘 번 돈", 28, L, 156, true);
            Img(root, "EarnedCoin", art.coin, new Vector2(44, 156), new Vector2(55, 55));
            earnedValue = Right(root, "EarnedValue", "+0", 44, R, 158, Gold);

            Left(root, "ReactionTitle", "손님 반응", 28, L, 82.5f, true);
            guestCount = Right(root, "GuestCount", "0명", 24, R, 82.5f, Sub);
            Img(root, "ReactionTrack", art.barTrack, new Vector2(-14.5f, 36), new Vector2(BarWidth + 4, 27));
            var mask = Img(root, "ReactionBar", art.barMask, new Vector2(-14.5f, 36), new Vector2(BarWidth, 23));
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            reactionBar = (RectTransform)mask.transform;
            for (int i = 0; i < 4; i++)
            {
                var seg = Img(reactionBar, "Seg" + (i + 1), null, Vector2.zero, new Vector2(0, 23), false);
                seg.color = GradeColors[i];
                var rt = seg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
                rt.pivot = new Vector2(0, 0.5f);
            }
            float[] chipX = { -221f, -77.5f, 60f, 191f };
            for (int i = 0; i < 4; i++)
            {
                var chip = Img(root, "Chip" + (i + 1), art.gradeChips != null && art.gradeChips.Length > i ? art.gradeChips[i] : null,
                    new Vector2(chipX[i], -34), new Vector2(125, 77));
                Text(chip.transform, "Name", GradeNames[i], 17, new Vector2(-6, 2), new Vector2(60, 30), Ink, TextAlignmentOptions.Center, false);
                chipCounts[i] = Text(chip.transform, "Count", "0", 26, new Vector2(36, 3), new Vector2(40, 40), Ink, TextAlignmentOptions.Center, true);
            }

            Left(root, "SatisfactionTitle", "오늘 만족도", 28, L, -125, true);
            satisfactionValue = Right(root, "SatisfactionValue", "--%", 30, R, -125, Gold);
            Img(root, "SatisfactionTrack", art.barTrack, new Vector2(-14.5f, -170), new Vector2(BarWidth + 4, 27));
            satisfactionFill = Img(root, "SatisfactionFill", art.barFill, new Vector2(-14.5f, -170), new Vector2(BarWidth, 23));
            satisfactionFill.type = Image.Type.Filled;
            satisfactionFill.fillMethod = Image.FillMethod.Horizontal;
            satisfactionFill.fillOrigin = 0;
            Left(root, "SatisfactionHint", "완벽한 요리가 많을수록 만족도가 올라가요", 18, L, -225, false, Sub);

            Rule(root, "ColumnRule", new Vector2(307, 30), new Vector2(2, 520));

            // 오른쪽 열: 오늘의 기록
            const float RL = 359f;
            Left(root, "RecordTitle", "오늘의 기록", 28, RL, 325, true);
            popularRow = Row(root, "Popular", art.tileBlank, "인기 요리", 243.75f, out popularText, out _);
            popularIcon = Img(popularRow.transform, "DishIcon", null, new Vector2(402.5f, 243.75f), new Vector2(66, 66));
            Rule(root, "Rule2", new Vector2(617, 177), new Vector2(516, 2));
            knowledgeRow = Row(root, "Knowledge", art.tileKnowledge, "새로 알게 된 것", 110f, out knowledgeText, out _);
            Rule(root, "Rule3", new Vector2(617, 42.5f), new Vector2(516, 2));
            rumorRow = Row(root, "Rumor", art.tileRumor, "마을 소문", -25f, out rumorText, out rumorProgress);
            Left(root, "RumorHint", "소문이 다 차면 손님이 요리 이름으로 주문해요", 17, RL, -100, false, Sub);

            // 아래 버튼
            seedShopButton = Btn(root, "SeedShopButton", art.buttonSeedShop, "씨앗 상점", new Vector2(-206, -400), new Vector2(256, 103), Ink, 26);
            var recipe = Btn(root, "RecipeBookButton", art.buttonRecipeBook, "레시피 도감\n<size=65%>준비 중</size>", new Vector2(65, -400), new Vector2(256, 103), Sub, 26);
            recipe.interactable = false;
            var kitchen = Btn(root, "KitchenUpgradeButton", art.buttonKitchen, "주방 업그레이드\n<size=65%>준비 중</size>", new Vector2(350, -400), new Vector2(279, 103), Sub, 26);
            kitchen.interactable = false;
            nextDayButton = Btn(root, "NextDayButton", art.buttonNextDay, "다음 날로  ›", new Vector2(719, -400), new Vector2(405, 131), Color.white, 34);
        }

        private void Awake()
        {
            if (nextDayButton != null) nextDayButton.onClick.AddListener(() => NextDayPressed?.Invoke());
            if (seedShopButton != null)
                seedShopButton.onClick.AddListener(() =>
                {
                    if (SeedShopPressed != null) SeedShopPressed();
                    else GoToSeedShop();
                });
        }

        /// <summary>Entry 씬을 열고 로비의 씨앗 상점 화면을 바로 띄운다.</summary>
        public void GoToSeedShop()
        {
            GameSession.RequestSeedShopOnNextEntry();
            SceneManager.LoadScene(lobbySceneName);
        }

        /// <summary>Entry 씬을 열고 타이틀 대신 로비를 띄운다 (농장 닫기 버튼과 같은 방식).</summary>
        public void GoToLobby()
        {
            GameSession.RequestLobbyOnNextEntry();
            SceneManager.LoadScene(lobbySceneName);
        }

        public void Show(int day, DaySummary summary)
        {
            gameObject.SetActive(true);
            if (hero != null)
            {
                var sprite = IsFemalePlayer() && art.heroFemale != null ? art.heroFemale : art.heroMale;
                hero.sprite = sprite;
                hero.gameObject.SetActive(sprite != null);
            }
            if (titleText != null) titleText.text = $"{day}일차 영업 정산";

            var records = summary.Records;
            salesLabel.text = $"요리 판매 · {records.Count}그릇";
            salesValue.text = $"+{summary.Sales:N0}";
            tipValue.text = $"+{summary.Tips:N0}";
            earnedValue.text = $"+{summary.Total:N0}";
            guestCount.text = $"{records.Count}명";

            int total = 0;
            var counts = new int[4];
            for (int i = 0; i < 4; i++) { counts[i] = summary.CountOf(Grades[i]); total += counts[i]; }
            float x = 0f;
            for (int i = 0; i < 4; i++)
            {
                if (chipCounts[i] != null) chipCounts[i].text = counts[i].ToString();
                var seg = (RectTransform)reactionBar.GetChild(i);
                float w = total > 0 ? BarWidth * counts[i] / total : 0f;
                seg.anchoredPosition = new Vector2(x, 0);
                seg.sizeDelta = new Vector2(w, seg.sizeDelta.y);
                seg.gameObject.SetActive(w > 0f);
                x += w;
            }

            int avg = summary.AverageQuality;
            satisfactionValue.text = avg >= 0 ? $"{avg}%" : "--%";
            satisfactionFill.fillAmount = avg >= 0 ? avg / 100f : 0f;

            // 인기 요리: 오늘 가장 많이 나간 요리
            var sold = new Dictionary<RecipeData, int>();
            RecipeData best = null;
            foreach (var r in records)
            {
                if (r.Recipe == null) continue;
                sold.TryGetValue(r.Recipe, out var n);
                sold[r.Recipe] = ++n;
                if (best == null || n > sold[best]) best = r.Recipe;
            }
            popularRow.SetActive(best != null);
            if (best != null)
            {
                popularText.text = $"{best.DisplayName}  ×{sold[best]}";
                popularIcon.sprite = best.Icon;
                popularIcon.preserveAspect = true;
                popularIcon.gameObject.SetActive(best.Icon != null);
            }

            // 새로 알게 된 것: 오늘 싫어하는 요리(금기)를 낸 손님
            ServiceRecord taboo = null;
            foreach (var r in records) if (r.Grade == JudgeGrade.Disliked && r.Customer != null) { taboo = r; break; }
            knowledgeRow.SetActive(taboo != null);
            if (taboo != null)
            {
                string dish = taboo.Recipe != null ? taboo.Recipe.DisplayName : "그 요리";
                knowledgeText.text = $"{taboo.Customer.DisplayName}님은 {dish}{Josa(dish, "을", "를")} 싫어해요";
            }

            SetRumor(null, 0, 0, false);
        }

        /// <summary>마을 소문 칸. recipe가 null이면 숨긴다. known이면 '이름이 퍼졌어요'.</summary>
        public void SetRumor(RecipeData recipe, int sales, int needed, bool known)
        {
            if (rumorRow == null) return;
            rumorRow.SetActive(recipe != null);
            if (recipe == null) return;
            rumorText.text = known ? $"{recipe.DisplayName} 이름이 마을에 퍼졌어요!" : $"{recipe.DisplayName} 소문이 퍼지는 중";
            rumorProgress.text = needed > 0 ? $"{Mathf.Min(sales, needed)} / {needed}" : string.Empty;
        }

        public void Hide() => gameObject.SetActive(false);

        private static bool IsFemalePlayer()
        {
            try
            {
                var save = GameSession.GetOrCreateSave();
                var player = save != null && save.Data != null ? save.Data.player : null;
                return player != null && (int)player.gender == 2; // Gender.Female
            }
            catch (Exception) { return false; }
        }

        private static string Josa(string word, string withBatchim, string without)
        {
            if (string.IsNullOrEmpty(word)) return without;
            char c = word[word.Length - 1];
            if (c < 0xAC00 || c > 0xD7A3) return without;
            return (c - 0xAC00) % 28 != 0 ? withBatchim : without;
        }

        // ---------- 만들기 도우미 ----------

        private static Image Img(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, bool keepAspect = true)
        {
            var img = UiFactory.Rect(parent, name, pos, size).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = keepAspect && sprite != null;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text Text(Transform parent, string name, string text, float size, Vector2 pos, Vector2 box,
            Color color, TextAlignmentOptions align, bool bold)
        {
            var t = UiFactory.Label(parent, name, text, size, pos, box, color, align);
            t.enableWordWrapping = false;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }

        private static TMP_Text Left(Transform parent, string name, string text, float size, float left, float y,
            bool bold, Color? color = null)
        {
            const float w = 520f;
            return Text(parent, name, text, size, new Vector2(left + w / 2f, y), new Vector2(w, size + 16), color ?? Ink,
                TextAlignmentOptions.Left, bold);
        }

        private static TMP_Text Right(Transform parent, string name, string text, float size, float right, float y, Color? color = null)
        {
            const float w = 300f;
            return Text(parent, name, text, size, new Vector2(right - w / 2f, y), new Vector2(w, size + 16), color ?? Ink,
                TextAlignmentOptions.Right, true);
        }

        private static void Rule(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var img = Img(parent, name, null, pos, size, false);
            img.color = Line;
        }

        private static GameObject Row(Transform parent, string name, Sprite tile, string caption, float y,
            out TMP_Text main, out TMP_Text progress)
        {
            var row = UiFactory.Rect(parent, name, Vector2.zero, Vector2.zero);
            Img(row, "Tile", tile, new Vector2(402.5f, y), new Vector2(88, 90));
            Text(row, "Caption", caption, 18, new Vector2(472 + 180, y + 18), new Vector2(360, 28), Sub, TextAlignmentOptions.Left, false);
            main = Text(row, "Main", "", 24, new Vector2(472 + 200, y - 14), new Vector2(400, 36), Ink, TextAlignmentOptions.Left, true);
            progress = Text(row, "Progress", "", 20, new Vector2(875 - 50, y - 14), new Vector2(100, 30), Gold, TextAlignmentOptions.Right, true);
            return row.gameObject;
        }

        private static Button Btn(Transform parent, string name, Sprite sprite, string label, Vector2 pos, Vector2 size,
            Color textColor, float fontSize)
        {
            var img = Img(parent, name, sprite, pos, size, false);
            img.raycastTarget = true;
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.75f);
            button.colors = colors;
            var t = Text(img.transform, "Label", label, fontSize, new Vector2(0, 4), size - new Vector2(30, 20), textColor,
                TextAlignmentOptions.Center, true);
            t.lineSpacing = -12;
            return button;
        }
    }
}
