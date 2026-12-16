using System;
using System.Collections.Generic;
using Gacha.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gacha.UI
{
    /// <summary>
    /// 펫 카드 (노션 가챠 2. UI 레퍼런스 '펫 카드'):
    /// 좌측 상단 등급, 중앙 그림, 하단 이름, 최하단 속성 + 상세보기 버튼.
    /// </summary>
    public class PetCardView : MonoBehaviour
    {
        public static readonly Vector2 Size = new Vector2(230, 330);

        [SerializeField] private Image glow;
        [SerializeField] private Image frame;
        [SerializeField] private Image gradeChip;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private Image art;
        [SerializeField] private Image artPlaceholder;
        [SerializeField] private TMP_Text initialText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image elementDot;
        [SerializeField] private Image elementDot2;
        [SerializeField] private TMP_Text elementText;
        [SerializeField] private Button detailButton;

        // 속성 줄: 점(16) + 간격(4) + 이름. 두 속성이면 "● 물 · ● 빛"처럼 이름마다 점을 둔다.
        private const float DotSize = 16f;
        private const float DotGap = 4f;
        // 속성 글자 오른쪽 끝 한계(상세보기 버튼 왼쪽 끝 6 - 여백 6)
        private const float ElementRightLimit = 0f;
        private const float MinElementFontSize = 13f;

        private float baseElementFontSize;

        public string PetId { get; private set; }

        /// <summary>에디터 씬 빌더에서만 부른다.</summary>
        public static PetCardView Build(Transform parent, string name)
        {
            // 뒤에서부터: 등급 빛 → 등급 색 테두리 → 흰 판 → 내용
            var root = GachaUi.Rect(parent, name, Vector2.zero, Size);
            var card = root.gameObject.AddComponent<PetCardView>();

            card.glow = GachaUi.Glow(root, "Glow", Vector2.zero, Size + new Vector2(150, 150),
                GachaUi.GradeColor(PetGrade.Normal));
            card.frame = GachaUi.Box(root, "Frame", Vector2.zero, Size, GachaUi.GradeColor(PetGrade.Normal));
            GachaUi.AddShadow(card.frame);
            var inner = GachaUi.Box(card.frame.transform, "Inner", Vector2.zero, Size - new Vector2(14, 14), GachaUi.Panel);

            card.gradeChip = GachaUi.Box(inner.transform, "GradeChip", new Vector2(-64, 138), new Vector2(76, 32),
                GachaUi.GradeColor(PetGrade.Normal));
            card.gradeText = GachaUi.Label(card.gradeChip.transform, "GradeText", "노멀", 19, Vector2.zero,
                new Vector2(76, 32), GachaUi.GradeInk(PetGrade.Normal));

            card.artPlaceholder = GachaUi.Box(inner.transform, "ArtPlaceholder", new Vector2(0, 28), new Vector2(160, 160),
                GachaUi.GradeColor(PetGrade.Normal));
            card.initialText = GachaUi.Label(card.artPlaceholder.transform, "Initial", "?", 72, Vector2.zero,
                new Vector2(160, 160), Color.white);
            card.art = GachaUi.Box(inner.transform, "Art", new Vector2(0, 28), new Vector2(196, 196), Color.white, false);
            card.art.preserveAspect = true;

            card.nameText = GachaUi.Label(inner.transform, "Name", "이름", 30, new Vector2(0, -86), new Vector2(200, 40),
                GachaUi.Ink);

            card.elementDot = GachaUi.Box(inner.transform, "ElementDot", new Vector2(-90, -133), new Vector2(16, 16),
                GachaUi.ElementColor(PetElement.None));
            card.elementDot2 = GachaUi.Box(inner.transform, "ElementDot2", new Vector2(-50, -133), new Vector2(16, 16),
                GachaUi.ElementColor(PetElement.None));
            card.elementDot2.gameObject.SetActive(false);
            card.elementText = GachaUi.Label(inner.transform, "Element", "-", 19, new Vector2(-42, -133),
                new Vector2(80, 30), GachaUi.SubInk, TextAlignmentOptions.Left);
            card.detailButton = GachaUi.Button(inner.transform, "DetailButton", "상세보기", 18, new Vector2(54, -133),
                new Vector2(96, 34), GachaUi.Accent, Color.white);
            return card;
        }

        public void Bind(GachaPetData pet, Action<GachaPetData> onDetail)
        {
            PetId = pet != null ? pet.Id : null;
            if (pet == null)
            {
                gameObject.SetActive(false);
                return;
            }
            gameObject.SetActive(true);

            var gradeColor = GachaUi.GradeColor(pet.Grade);
            frame.color = gradeColor;
            gradeChip.color = gradeColor;
            gradeText.color = GachaUi.GradeInk(pet.Grade);
            if (glow != null) glow.color = GachaUi.WithAlpha(gradeColor, GlowAlpha(pet.Grade));
            gradeText.text = PetText.Grade(pet.Grade);
            nameText.text = pet.DisplayName;

            bool hasArt = pet.Icon != null;
            art.gameObject.SetActive(hasArt);
            art.sprite = pet.Icon;
            artPlaceholder.gameObject.SetActive(!hasArt);
            artPlaceholder.color = gradeColor;
            initialText.text = string.IsNullOrEmpty(pet.DisplayName) ? "?" : pet.DisplayName.Substring(0, 1);

            BindElements(pet.Elements);

            GachaUi.OnClick(detailButton, () => onDetail?.Invoke(pet));
        }

        // 등급이 높을수록 카드 뒤 빛이 진하다
        private static float GlowAlpha(PetGrade grade)
        {
            switch (grade)
            {
                case PetGrade.Mythic: return 0.95f;
                case PetGrade.Rare: return 0.7f;
                default: return 0.45f;
            }
        }

        private void BindElements(IReadOnlyList<PetElement> elements)
        {
            if (baseElementFontSize <= 0f) baseElementFontSize = elementText.fontSize;
            elementText.fontSize = baseElementFontSize;
            elementText.enableWordWrapping = false;
            elementText.richText = true;

            int count = elements != null ? elements.Count : 0;
            elementDot.color = GachaUi.ElementColor(count > 0 ? elements[0] : PetElement.None);

            if (count < 2)
            {
                // 속성 1개(또는 없음)는 전과 같다: 점 하나 + 이름
                elementText.text = count == 1 ? PetText.Element(elements[0]) : "-";
                if (elementDot2 != null) elementDot2.gameObject.SetActive(false);
                return;
            }

            EnsureSecondDot();
            // 두 번째 점이 들어갈 자리를 글자 사이에 비워 둔다
            elementText.text = $"{PetText.Element(elements[0])} · <space={DotSize + DotGap}>{PetText.Element(elements[1])}";

            var textRect = elementText.rectTransform;
            float textLeft = textRect.anchoredPosition.x - textRect.rect.width * textRect.pivot.x;

            // 칸을 넘으면 글자를 줄여 상세보기 버튼과 겹치지 않게 한다
            float width = elementText.GetPreferredValues(elementText.text).x;
            float room = ElementRightLimit - textLeft;
            if (width > room && width > 0f)
                elementText.fontSize = Mathf.Max(MinElementFontSize, baseElementFontSize * room / width);

            // 끝 공백은 폭 계산에서 빠질 수 있어, 전체 폭에서 두 번째 이름 폭을 빼서 점 자리를 잡는다
            float fullWidth = elementText.GetPreferredValues(elementText.text).x;
            float tailWidth = elementText.GetPreferredValues(PetText.Element(elements[1])).x;
            float dotX = textLeft + fullWidth - tailWidth - DotGap - DotSize * 0.5f;
            var dotRect = elementDot2.rectTransform;
            dotRect.anchoredPosition = new Vector2(dotX,
                elementDot.rectTransform.anchoredPosition.y);
            elementDot2.color = GachaUi.ElementColor(elements[1]);
            elementDot2.gameObject.SetActive(true);
        }

        // 예전에 만든 씬에는 두 번째 점이 없으므로 첫 점을 복제해 쓴다
        private void EnsureSecondDot()
        {
            if (elementDot2 != null) return;
            elementDot2 = Instantiate(elementDot, elementDot.transform.parent);
            elementDot2.name = "ElementDot2";
        }
    }
}
