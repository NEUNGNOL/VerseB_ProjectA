using System;
using System.Collections.Generic;
using Gacha.Core;
using Gacha.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PetManage
{
    /// <summary>
    /// 펫 관리 오른쪽 상세 패널 (노션 '시스템 디자인 - 펫 관리'):
    /// 기본 정보(그림 · 이름 · 속성), 일 성향(잘하는 · 좋아하는 · 싫어하는 일), 성장(레벨 · 경험치), 레벨업 버튼,
    /// 맨 아래 숲으로 돌려보내기 버튼.
    /// </summary>
    public class PetDetailPanel : MonoBehaviour
    {
        public static readonly Vector2 Size = new Vector2(760, 880);
        private const float ExpBarWidth = 660f;

        [SerializeField] private GameObject content;
        [SerializeField] private TMP_Text emptyText;
        [SerializeField] private Image glow;
        [SerializeField] private Image art;
        [SerializeField] private Image artPlaceholder;
        [SerializeField] private TMP_Text initialText;
        [SerializeField] private Image gradeChip;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text elementText;
        [SerializeField] private TMP_Text goodAtText;
        [SerializeField] private TMP_Text likesText;
        [SerializeField] private TMP_Text dislikesText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text expText;
        [SerializeField] private RectTransform expFill;
        [SerializeField] private Button levelUpButton;
        [SerializeField] private Button releaseButton;
        private TMP_Text milestones;

        [Header("새 UI (펫 관리 그림, 없어도 된다)")]
        [SerializeField] private Image portraitFrame;
        [SerializeField] private Image elementIcon;
        [SerializeField] private TMP_Text levelUpHint;
        [Tooltip("잘하는 일 칩 (2개까지), 좋아하는 일, 싫어하는 일. 칩 아래 Icon(Image)과 Text(TMP)")]
        [SerializeField] private Image goodAtChip;
        [SerializeField] private Image goodAtChip2;
        [SerializeField] private Image likesChip;
        [SerializeField] private Image dislikesChip;

        private static PetManageArt Art => PetManageArt.Current != null && PetManageArt.Current.Ready ? PetManageArt.Current : null;
        private bool UseChips => Art != null && goodAtChip != null && likesChip != null && dislikesChip != null;

        /// <summary>에디터 씬 빌더에서만 부른다. parent 가운데에 패널을 만든다.</summary>
        public static PetDetailPanel Build(Transform parent, Vector2 position)
        {
            var edge = GachaUi.Box(parent, "DetailPanel", position, Size, GachaUi.PanelEdge);
            GachaUi.AddShadow(edge, 10f);
            var panel = edge.gameObject.AddComponent<PetDetailPanel>();
            var inner = GachaUi.Box(edge.transform, "Inner", Vector2.zero, Size - new Vector2(16, 16), GachaUi.Panel);

            panel.emptyText = GachaUi.Label(inner.transform, "Empty", "왼쪽에서 펫을 골라 주세요", 34, Vector2.zero,
                new Vector2(700, 80), GachaUi.SubInk);

            var c = GachaUi.Stretch(inner.transform, "Content");
            panel.content = c.gameObject;

            // 기본 정보
            panel.glow = GachaUi.Glow(c, "Glow", new Vector2(0, 240), new Vector2(420, 420),
                GachaUi.GradeColor(PetGrade.Normal));
            panel.artPlaceholder = GachaUi.Box(c, "ArtPlaceholder", new Vector2(0, 240), new Vector2(220, 220),
                GachaUi.GradeColor(PetGrade.Normal));
            panel.initialText = GachaUi.Label(panel.artPlaceholder.transform, "Initial", "?", 100, Vector2.zero,
                new Vector2(220, 220), Color.white);
            panel.art = GachaUi.Box(c, "Art", new Vector2(0, 240), new Vector2(290, 290), Color.white, false);
            panel.art.preserveAspect = true;
            panel.art.raycastTarget = false;
            panel.gradeChip = GachaUi.Box(c, "GradeChip", new Vector2(-300, 400), new Vector2(96, 40),
                GachaUi.GradeColor(PetGrade.Normal));
            panel.gradeText = GachaUi.Label(panel.gradeChip.transform, "GradeText", "노멀", 24, Vector2.zero,
                new Vector2(96, 40), GachaUi.GradeInk(PetGrade.Normal));
            panel.nameText = GachaUi.Label(c, "Name", "이름", 50, new Vector2(0, 62), new Vector2(680, 64), GachaUi.Ink);
            panel.elementText = GachaUi.Label(c, "Element", "-", 28, new Vector2(0, 14), new Vector2(680, 40),
                GachaUi.SubInk);

            // 일 성향
            panel.goodAtText = InfoLine(c, "GoodAt", -48);
            panel.likesText = InfoLine(c, "Likes", -92);
            panel.dislikesText = InfoLine(c, "Dislikes", -136);

            // 성장
            panel.levelText = GachaUi.Label(c, "Level", "Lv.1 / 30", 32, new Vector2(-165, -196), new Vector2(330, 44),
                GachaUi.Ink, TextAlignmentOptions.Left);
            panel.expText = GachaUi.Label(c, "Exp", "0 / 100", 26, new Vector2(165, -196), new Vector2(330, 44),
                GachaUi.SubInk, TextAlignmentOptions.Right);
            var bar = GachaUi.Box(c, "ExpBar", new Vector2(0, -238), new Vector2(ExpBarWidth, 24), GachaUi.Disabled);
            bar.raycastTarget = false;
            var fill = GachaUi.Box(bar.transform, "Fill", Vector2.zero, new Vector2(0, 24), GachaUi.Accent);
            fill.raycastTarget = false;
            panel.expFill = (RectTransform)fill.transform;
            panel.expFill.anchorMin = new Vector2(0, 0.5f);
            panel.expFill.anchorMax = new Vector2(0, 0.5f);
            panel.expFill.pivot = new Vector2(0, 0.5f);
            panel.expFill.anchoredPosition = Vector2.zero;

            panel.levelUpButton = GachaUi.Button(c, "LevelUpButton", "레벨업", 34, new Vector2(0, -314),
                new Vector2(340, 84), GachaUi.Accent, Color.white);

            // 하단: 숲으로 돌려보내기
            panel.releaseButton = GachaUi.Button(c, "ReleaseButton", "숲으로 돌려보내기", 26, new Vector2(0, -398),
                new Vector2(300, 56), GachaUi.Panel, GachaUi.AccentDark);
            return panel;
        }

        private static TMP_Text InfoLine(Transform parent, string name, float y) =>
            GachaUi.Label(parent, name, "", 28, new Vector2(0, y), new Vector2(660, 40), GachaUi.Ink,
                TextAlignmentOptions.Left);

        public void ShowEmpty()
        {
            content.SetActive(false);
            emptyText.gameObject.SetActive(true);
        }

        public void Bind(OwnedPet pet, GachaPetData data, Action onLevelUp, Action onRelease, bool catalog = false)
        {
            content.SetActive(true);
            emptyText.gameObject.SetActive(false);

            var grade = data != null ? data.Grade : PetGrade.Normal;
            var gradeColor = GachaUi.GradeColor(grade);
            if (glow != null) glow.color = GachaUi.WithAlpha(gradeColor, 0.8f);
            gradeChip.color = gradeColor;
            gradeText.color = GachaUi.GradeInk(grade);
            gradeText.text = PetText.Grade(grade);
            if (Art != null)
            {
                var chipSprite = Art.Grade(grade);
                if (chipSprite != null)
                {
                    gradeChip.sprite = chipSprite;
                    gradeChip.type = Image.Type.Simple;
                    gradeChip.color = Color.white;
                    gradeText.color = Color.white;
                }
                if (portraitFrame != null)
                {
                    portraitFrame.sprite = Art.Portrait(grade);
                    portraitFrame.gameObject.SetActive(portraitFrame.sprite != null);
                }
                if (glow != null) glow.gameObject.SetActive(false);
            }

            string displayName = data != null ? data.DisplayName : pet.PetId;
            nameText.text = displayName;
            bool hasArt = data != null && data.Icon != null;
            art.gameObject.SetActive(hasArt);
            art.sprite = hasArt ? data.Icon : null;
            artPlaceholder.gameObject.SetActive(!hasArt);
            artPlaceholder.color = gradeColor;
            initialText.text = string.IsNullOrEmpty(displayName) ? "?" : displayName.Substring(0, 1);

            string elements = data != null ? ElementLine(data.Elements) : "-";
            if (elementIcon != null)
            {
                var first = data != null && data.Elements != null && data.Elements.Count > 0 ? data.Elements[0] : PetElement.None;
                var icon = Art != null ? Art.ElementIcon(first) : null;
                elementIcon.sprite = icon;
                elementIcon.gameObject.SetActive(icon != null);
            }
            elementText.text = !catalog && pet.IsWorking ? $"{elements} · {WorkPlace(pet.Assignment)}에서 일하는 중" : elements;
            if (UseChips)
            {
                goodAtText.text = "잘하는 일";
                likesText.text = "좋아하는 일";
                dislikesText.text = "싫어하는 일";
                var good = data != null ? data.GoodAt : null;
                BindChip(goodAtChip, good != null && good.Count > 0 ? good[0] : PetWork.None);
                BindChip(goodAtChip2, good != null && good.Count > 1 ? good[1] : PetWork.None);
                BindChip(likesChip, data != null ? data.Likes : PetWork.None);
                BindChip(dislikesChip, data != null ? data.Dislikes : PetWork.None);
            }
            else
            {
                goodAtText.text = "잘하는 일    " + (data != null ? WorkLine(data.GoodAt) : "-");
                likesText.text = "좋아하는 일  " + (data != null ? PetText.Work(data.Likes) : "-");
                dislikesText.text = "싫어하는 일  " + (data != null ? PetText.Work(data.Dislikes) : "-");
            }

            bool max = pet.Level >= PetLevelTable.MaxLevel;
            int need = PetLevelTable.ExpToNext(pet.Level);
            levelText.text = Art != null
                ? (max ? $"Lv. {pet.Level} MAX" : $"Lv. {pet.Level}")
                : (max ? $"Lv.{pet.Level} (MAX)" : $"Lv.{pet.Level} / {PetLevelTable.MaxLevel}");
            expText.text = max ? "-" : $"{pet.Exp:N0} / {need:N0}";
            float ratio = max ? 1f : need > 0 ? Mathf.Clamp01((float)pet.Exp / need) : 0f;
            var fillImage = expFill.GetComponent<Image>();
            if (fillImage != null && fillImage.type == Image.Type.Filled) fillImage.fillAmount = ratio; // 새 경험치 바
            else expFill.sizeDelta = new Vector2(ExpBarWidth * ratio, expFill.sizeDelta.y);
            expFill.gameObject.SetActive(ratio > 0f);

            levelUpButton.gameObject.SetActive(!catalog);
            releaseButton.gameObject.SetActive(!catalog);
            if (levelUpHint != null) levelUpHint.gameObject.SetActive(false);
            if (milestones != null) milestones.gameObject.SetActive(catalog);
            if (catalog)
            {
                bool owned = !string.IsNullOrEmpty(pet.InstanceId);
                levelText.text = owned ? $"보유 최고 Lv.{pet.Level}" : "미보유";
                if (!owned) expText.text = "";
                if (milestones == null)
                {
                    milestones = GachaUi.Label(content.transform, "Milestones", "", 27,
                        new Vector2(0, Art != null ? -365 : -338), new Vector2(680, 150), GachaUi.Ink);
                    milestones.font = levelText.font;
                }
                int tier = PetWorkProgress.Tier(pet.Level);
                var steps = new List<string>();
                for (int lv = PetWorkProgress.Step; lv <= PetLevelTable.MaxLevel; lv += PetWorkProgress.Step)
                    steps.Add($"Lv.{lv} {(owned && lv <= pet.Level ? "달성" : "목표")}");
                string progress = owned ? $"현재 {tier}단계" : "획득 후 성장 가능";
                milestones.text = $"특기 작업 보너스 · {progress}\n" + string.Join("    ", steps);
                int next = (tier + 1) * PetWorkProgress.Step;
                if (owned && next <= PetLevelTable.MaxLevel)
                {
                    int remaining = PetLevelTable.TotalExpTo(next) - PetLevelTable.TotalExpTo(pet.Level) - pet.Exp;
                    milestones.text += remaining > 0
                        ? $"\n다음 단계까지 경험치 {remaining:N0} 필요"
                        : "\n내 펫에서 레벨업하면 다음 단계 달성";
                }
                return;
            }

            // 노션: 경험치가 다 찼을 때만 누를 수 있다
            bool canLevelUp = PetGrowthService.CanLevelUp(pet);
            levelUpButton.interactable = canLevelUp;
            GachaUi.SetButtonText(levelUpButton, max ? "최대 레벨" : "레벨업");
            if (Art != null)
            {
                var label = levelUpButton.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = canLevelUp ? Color.white : new Color32(0xA8, 0xA1, 0x96, 0xFF);
            }
            if (levelUpHint != null) levelUpHint.gameObject.SetActive(!canLevelUp && !max);
            GachaUi.OnClick(levelUpButton, () => onLevelUp?.Invoke());
            GachaUi.OnClick(releaseButton, () => onRelease?.Invoke());
        }

        /// <summary>일 칩: 일에 어울리는 속성색 판 + 속성 아이콘 + 일 이름. 일이 없으면 숨긴다.</summary>
        private static void BindChip(Image chip, PetWork work)
        {
            if (chip == null) return;
            chip.gameObject.SetActive(work != PetWork.None);
            if (work == PetWork.None) return;
            var element = PetManageArt.WorkElement(work);
            chip.sprite = Art.ElementChip(element);
            var icon = chip.transform.Find("Icon");
            if (icon != null)
            {
                var img = icon.GetComponent<Image>();
                img.sprite = Art.ElementIcon(element);
                img.enabled = img.sprite != null;
            }
            var text = chip.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = PetText.Work(work);
        }

        private static string ElementLine(IReadOnlyList<PetElement> elements)
        {
            if (elements == null || elements.Count == 0) return "-";
            var names = new List<string>();
            foreach (var e in elements) names.Add(PetText.Element(e));
            return string.Join(" · ", names);
        }

        private static string WorkLine(IReadOnlyList<PetWork> works)
        {
            if (works == null || works.Count == 0) return "-";
            var names = new List<string>();
            foreach (var w in works) names.Add(PetText.Work(w));
            return string.Join(" · ", names);
        }

        private static string WorkPlace(string assignment)
        {
            switch (assignment)
            {
                case "farm": return "농장";
                case "kitchen": return "주방";
                default: return assignment;
            }
        }
    }
}
