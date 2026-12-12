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

        [SerializeField] private Image frame;
        [SerializeField] private Image gradeChip;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private Image art;
        [SerializeField] private Image artPlaceholder;
        [SerializeField] private TMP_Text initialText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image elementDot;
        [SerializeField] private TMP_Text elementText;
        [SerializeField] private Button detailButton;

        public string PetId { get; private set; }

        /// <summary>에디터 씬 빌더에서만 부른다.</summary>
        public static PetCardView Build(Transform parent, string name)
        {
            var root = GachaUi.Box(parent, name, Vector2.zero, Size, GachaUi.GradeColor(PetGrade.Normal));
            var card = root.gameObject.AddComponent<PetCardView>();
            card.frame = root;

            // 안쪽 흰 판
            var inner = GachaUi.Box(root.transform, "Inner", Vector2.zero, Size - new Vector2(16, 16), GachaUi.Panel);

            card.gradeChip = GachaUi.Box(inner.transform, "GradeChip", new Vector2(-62, 136), new Vector2(80, 34),
                GachaUi.GradeColor(PetGrade.Normal));
            card.gradeText = GachaUi.Label(card.gradeChip.transform, "GradeText", "노멀", 20, Vector2.zero,
                new Vector2(80, 34), Color.white);

            card.artPlaceholder = GachaUi.Box(inner.transform, "ArtPlaceholder", new Vector2(0, 25), new Vector2(170, 170),
                GachaUi.GradeColor(PetGrade.Normal));
            card.initialText = GachaUi.Label(card.artPlaceholder.transform, "Initial", "?", 72, Vector2.zero,
                new Vector2(170, 170), Color.white);
            card.art = GachaUi.Box(inner.transform, "Art", new Vector2(0, 25), new Vector2(190, 190), Color.white, false);
            card.art.preserveAspect = true;

            card.nameText = GachaUi.Label(inner.transform, "Name", "이름", 30, new Vector2(0, -88), new Vector2(200, 40),
                GachaUi.Ink);

            card.elementDot = GachaUi.Box(inner.transform, "ElementDot", new Vector2(-88, -132), new Vector2(18, 18),
                GachaUi.ElementColor(PetElement.None));
            card.elementText = GachaUi.Label(inner.transform, "Element", "-", 20, new Vector2(-40, -132),
                new Vector2(80, 30), GachaUi.SubInk, TextAlignmentOptions.Left);
            card.detailButton = GachaUi.Button(inner.transform, "DetailButton", "상세보기", 18, new Vector2(55, -132),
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
            gradeText.text = PetText.Grade(pet.Grade);
            nameText.text = pet.DisplayName;

            bool hasArt = pet.Icon != null;
            art.gameObject.SetActive(hasArt);
            art.sprite = pet.Icon;
            artPlaceholder.gameObject.SetActive(!hasArt);
            artPlaceholder.color = gradeColor;
            initialText.text = string.IsNullOrEmpty(pet.DisplayName) ? "?" : pet.DisplayName.Substring(0, 1);

            elementDot.color = GachaUi.ElementColor(pet.MainElement);
            elementText.text = ElementLine(pet.Elements);

            GachaUi.OnClick(detailButton, () => onDetail?.Invoke(pet));
        }

        private static string ElementLine(IReadOnlyList<PetElement> elements)
        {
            if (elements == null || elements.Count == 0) return "-";
            var names = new List<string>();
            foreach (var e in elements) names.Add(PetText.Element(e));
            return string.Join(" · ", names);
        }
    }
}
