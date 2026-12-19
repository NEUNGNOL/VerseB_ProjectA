using System;
using Farm.Data;
using Farm.Restaurant;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// 서빙 후 손님 반응 화면 (디자인: Intro/Sprites/UI/System/손님 반응, 목업 07_목업).
    /// 카운터에 낸 요리 + 감정 표시 + 말풍선 대사 + 오른쪽 결과 카드 + 코인 띠, [다음 손님 ›]을 눌러야 손님이 나간다.
    /// 금기(싫어하는 요리)면 '새로 알게 된 것' 칩도 보여 준다. 화면 조각은 처음 쓸 때 만든다(씬을 다시 만들 필요 없음).
    /// </summary>
    public partial class OrderScreenView
    {
        [Serializable]
        public class ResultArt
        {
            public Sprite card;
            public Sprite divider;
            [Tooltip("완벽 · 괜찮음 · 실패 · 금기 순서")]
            public Sprite[] bands = new Sprite[4];
            [Tooltip("완벽(하트) · 괜찮음(말풍선) · 실패(땀방울) · 금기(말풍선)")]
            public Sprite[] marks = new Sprite[4];
            public Sprite nextButton;
            public Sprite coin;
            public Sprite coinBand;
            public Sprite knowledgeChip;
            [Tooltip("카운터에 올릴 큰 요리 그림. 파일 이름 = 요리 이름(띄어쓰기 없이). 없으면 요리 아이콘")]
            public Sprite[] servedDishes = new Sprite[0];
        }

        [Header("서빙 결과 (손님 반응 화면)")]
        [SerializeField] private ResultArt resultArt = new ResultArt();

        private RectTransform resultRoot;
        private Image resultBand;
        private TMP_Text resultBandText, resultDish, resultTone, resultPrice, resultTip, resultTotal, resultFoot;
        private Image resultMark;
        private TMP_Text resultMarkText;
        private Image resultServed;
        private TMP_Text resultCoinText;
        private GameObject resultKnowledge;
        private TMP_Text resultKnowledgeText;
        private Button resultNext;
        private Action resultDone;
        private CustomerData resultCustomer;
        private bool recallWasActive;

        private static readonly string[] BandNames = { "완벽해요!", "괜찮아요", "아쉬워요", "금기 위반" };
        private static readonly string[] ToneNames = { "감탄", "호기심", "아쉬움", "당황" };
        private static readonly string[] MarkTexts = { "", "?", "", "!?" };
        private static readonly Color ResultInk = new Color32(0x4A, 0x3A, 0x30, 0xFF);
        private static readonly Color ResultSub = new Color32(0x8A, 0x78, 0x6C, 0xFF);
        private static readonly Color ResultGold = new Color32(0xC5, 0x8A, 0x2E, 0xFF);
        private static readonly Color TabooColor = new Color32(0xB0, 0x5A, 0x6E, 0xFF);

        private bool HasResultArt => resultArt != null && resultArt.card != null;

        /// <summary>
        /// 서빙 결과를 보여 준다. 손님 반응 동작이 끝나면 [다음 손님]이 나오고, 누르면 손님이 나간 뒤 done.
        /// 결과 카드 그림이 없으면 예전처럼 PlayReaction으로 자동 진행한다.
        /// </summary>
        public void PlayResult(CustomerData who, ServiceRecord record, string line, Action done)
        {
            int total = record.Price + record.Tip;
            if (!HasResultArt)
            {
                PlayReaction(who, record.Grade, $"{ReactionText.GradeName(record.Grade)}!  +{total}G", line, done);
                return;
            }
            // 화면을 먼저 켜야 결과 UI의 TextMeshPro가 재질을 갖는다 (꺼진 상태에서 outlineWidth를 넣으면 NullReferenceException)
            gameObject.SetActive(true);
            EnsureResultUi();
            int g = GradeIndex(record.Grade);

            nameText.text = who.DisplayName;
            customer.StandAt(who);
            UpdateCounterFront(who);
            typeText.text = string.Empty;
            bubbleText.text = line;
            SetBubbleIcon(null);
            HidePictureOrder();
            SetBubbleVisible(true);
            okButton.gameObject.SetActive(false);
            if (askButton != null) askButton.gameObject.SetActive(false);
            var recall = transform.Find("RecallCard");
            recallWasActive = recall != null && recall.gameObject.activeSelf;
            if (recall != null) recall.gameObject.SetActive(false);

            // 결과 카드
            resultBand.sprite = Pick(resultArt.bands, g);
            resultBandText.text = BandNames[g];
            string dish = record.Recipe != null ? record.Recipe.DisplayName : "정체불명의 요리";
            resultDish.text = dish;
            resultTone.text = $"손님 반응 · {ToneNames[g]}";
            resultPrice.text = $"+{record.Price:N0}";
            resultTip.text = record.Tip > 0 ? $"+{record.Tip:N0}" : "—";
            resultTotal.text = $"+{total:N0}";
            resultFoot.text = $"완성도 {record.Quality}%";
            resultFoot.color = g == 3 ? TabooColor : ResultSub;
            resultCoinText.text = $"+{total:N0} 코인";

            // 감정 표시
            var mark = Pick(resultArt.marks, g);
            resultMark.sprite = mark;
            resultMark.gameObject.SetActive(mark != null);
            var mrt = resultMark.rectTransform;
            mrt.sizeDelta = g == 0 ? new Vector2(128, 90) : g == 2 ? new Vector2(98, 105) : new Vector2(98, 121);
            resultMarkText.text = MarkTexts[g];
            resultMarkText.color = g == 3 ? TabooColor : ResultInk;

            // 카운터 위 요리
            var served = ServedSprite(record.Recipe);
            resultServed.sprite = served;
            resultServed.gameObject.SetActive(served != null);
            if (served != null)
            {
                bool big = served != (record.Recipe != null ? record.Recipe.Icon : null);
                float w = big ? 394f : 240f;
                resultServed.rectTransform.sizeDelta = new Vector2(w, w * served.rect.height / served.rect.width);
            }

            // 금기에서 새로 알게 된 것
            resultKnowledge.SetActive(g == 3);
            if (g == 3)
                resultKnowledgeText.text =
                    $"<color=#B05A6E><b>새로 알게 된 것</b></color>     {who.DisplayName}님은 {dish}{Josa(dish, "을", "를")} 싫어해요";

            resultNext.gameObject.SetActive(false);
            resultRoot.gameObject.SetActive(true);
            resultRoot.SetAsLastSibling();
            resultDone = done;
            resultCustomer = who;
            customer.PlayReaction(record.Grade, () => resultNext.gameObject.SetActive(true));
        }

        private void OnResultNext()
        {
            resultNext.gameObject.SetActive(false);
            resultRoot.gameObject.SetActive(false);
            var recall = transform.Find("RecallCard");
            if (recall != null && recallWasActive) recall.gameObject.SetActive(true);
            SetBubbleVisible(false);
            nameText.text = string.Empty;
            var done = resultDone;
            resultDone = null;
            customer.PlayExit(done);
        }

        private Sprite ServedSprite(RecipeData recipe)
        {
            if (recipe == null) return null;
            string key = recipe.DisplayName != null ? recipe.DisplayName.Replace(" ", "") : string.Empty;
            if (resultArt.servedDishes != null)
                foreach (var s in resultArt.servedDishes)
                    if (s != null && s.name == key) return s;
            return recipe.Icon;
        }

        private static int GradeIndex(JudgeGrade grade)
        {
            switch (grade)
            {
                case JudgeGrade.Perfect: return 0;
                case JudgeGrade.Okay: return 1;
                case JudgeGrade.Disliked: return 3;
                default: return 2;
            }
        }

        private static Sprite Pick(Sprite[] list, int i) => list != null && i >= 0 && i < list.Length ? list[i] : null;

        private static string Josa(string word, string withBatchim, string without)
        {
            if (string.IsNullOrEmpty(word)) return without;
            char c = word[word.Length - 1];
            if (c < 0xAC00 || c > 0xD7A3) return without;
            return (c - 0xAC00) % 28 != 0 ? withBatchim : without;
        }

        // ---------- 화면 조각 (처음 한 번 만든다) ----------

        private void EnsureResultUi()
        {
            if (resultRoot != null) return;
            var font = bubbleText.font;
            resultRoot = UiFactory.Rect(transform, "ServeResult", Vector2.zero, Vector2.zero);

            resultServed = RImg("Served", null, new Vector2(-260, -331), new Vector2(394, 394));
            resultMark = RImg("Mark", null, new Vector2(-280, 252), new Vector2(98, 121));
            resultMarkText = RText(resultMark.transform, "Text", "", 44, new Vector2(0, 12), new Vector2(98, 70), ResultInk, TextAlignmentOptions.Center, true, font);

            var band = RImg("CoinBand", resultArt.coinBand, new Vector2(627.5f, 429), new Vector2(188, 64));
            resultCoinText = RText(band.transform, "Text", "", 22, new Vector2(0, 2), new Vector2(180, 50), Color.white, TextAlignmentOptions.Center, true, font);

            var chip = RImg("Knowledge", resultArt.knowledgeChip, new Vector2(151, 130), new Vector2(695, 84));
            resultKnowledge = chip.gameObject;
            resultKnowledgeText = RText(chip.transform, "Text", "", 20, new Vector2(10, 2), new Vector2(620, 50), ResultInk, TextAlignmentOptions.Left, false, font);

            const float cx = 717.5f, left = 547.5f, right = 886f;
            RImg("Card", resultArt.card, new Vector2(cx, -137.5f), new Vector2(410, 413));
            resultBand = RImg("Band", null, new Vector2(cx, 60), new Vector2(275, 75));
            resultBandText = RText(resultBand.transform, "Text", "", 28, new Vector2(0, 3), new Vector2(260, 50), Color.white, TextAlignmentOptions.Center, true, font);
            resultDish = RText(resultRoot, "Dish", "", 30, new Vector2(cx, -8.75f), new Vector2(380, 44), ResultInk, TextAlignmentOptions.Center, true, font);
            resultTone = RText(resultRoot, "Tone", "", 18, new Vector2(cx, -50), new Vector2(380, 28), ResultSub, TextAlignmentOptions.Center, false, font);
            RImg("Divider", resultArt.divider, new Vector2(cx, -171), new Vector2(340, 106));
            RText(resultRoot, "PriceLabel", "요리 값", 20, new Vector2(left + 100, -96), new Vector2(200, 30), ResultInk, TextAlignmentOptions.Left, false, font);
            resultPrice = RText(resultRoot, "Price", "", 22, new Vector2(right - 100, -96), new Vector2(200, 30), ResultInk, TextAlignmentOptions.Right, true, font);
            RText(resultRoot, "TipLabel", "팁", 20, new Vector2(left + 100, -154), new Vector2(200, 30), ResultInk, TextAlignmentOptions.Left, false, font);
            resultTip = RText(resultRoot, "Tip", "", 22, new Vector2(right - 100, -154), new Vector2(200, 30), ResultInk, TextAlignmentOptions.Right, true, font);
            RText(resultRoot, "TotalLabel", "합계", 24, new Vector2(left + 100, -266), new Vector2(200, 36), ResultInk, TextAlignmentOptions.Left, true, font);
            RImg("Coin", resultArt.coin, new Vector2(750, -266), new Vector2(45, 45));
            resultTotal = RText(resultRoot, "Total", "", 38, new Vector2(right - 60, -266), new Vector2(120, 50), ResultGold, TextAlignmentOptions.Right, true, font);
            resultFoot = RText(resultRoot, "Foot", "", 17, new Vector2(cx, -321), new Vector2(380, 28), ResultSub, TextAlignmentOptions.Center, false, font);

            var next = RImg("NextButton", resultArt.nextButton, new Vector2(cx, -418.75f), new Vector2(410, 121));
            next.raycastTarget = true;
            resultNext = next.gameObject.AddComponent<Button>();
            resultNext.targetGraphic = next;
            var label = RText(next.transform, "Label", "다음 손님  ›", 34, new Vector2(0, 6), new Vector2(360, 70), Color.white, TextAlignmentOptions.Center, true, font);
            label.outlineWidth = 0.15f;
            label.outlineColor = new Color32(0x9A, 0x64, 0x2C, 0xFF);
            resultNext.onClick.AddListener(OnResultNext);

            resultRoot.gameObject.SetActive(false);
        }

        private Image RImg(string name, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var img = UiFactory.Rect(resultRoot, name, pos, size).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text RText(Transform parent, string name, string text, float size, Vector2 pos, Vector2 box,
            Color color, TextAlignmentOptions align, bool bold, TMP_FontAsset font)
        {
            var t = UiFactory.Label(parent, name, text, size, pos, box, color, align);
            if (font != null) t.font = font;
            t.enableWordWrapping = false;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }
    }
}
