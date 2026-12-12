using System;
using Gacha.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gacha.UI
{
    /// <summary>
    /// 펫 관리 칸 1개 (노션 '시스템 디자인 - 펫 관리' 왼쪽 슬롯 목록: 펫 이미지, 이름, 속성).
    /// 보유 펫 / 빈 칸 / 잠긴 칸 세 가지로 보인다. 펫이 있으면 '돌려보내기' 버튼이 붙는다.
    /// </summary>
    public class PetSlotView : MonoBehaviour
    {
        public static readonly Vector2 Size = new Vector2(380, 200);

        [SerializeField] private Image frame;
        [SerializeField] private Image inner;
        [SerializeField] private GameObject content;
        [SerializeField] private Image art;
        [SerializeField] private Image artPlaceholder;
        [SerializeField] private TMP_Text initialText;
        [SerializeField] private Image gradeChip;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private Button releaseButton;
        [SerializeField] private TMP_Text emptyText;

        /// <summary>에디터 씬 빌더에서만 부른다.</summary>
        public static PetSlotView Build(Transform parent, string name)
        {
            var root = GachaUi.Rect(parent, name, Vector2.zero, Size);
            var view = root.gameObject.AddComponent<PetSlotView>();

            view.frame = GachaUi.Box(root, "Frame", Vector2.zero, Size, GachaUi.PanelEdge);
            GachaUi.AddShadow(view.frame);
            view.inner = GachaUi.Box(view.frame.transform, "Inner", Vector2.zero, Size - new Vector2(10, 10), GachaUi.Panel);

            var contentRt = GachaUi.Stretch(view.inner.transform, "Content");
            view.content = contentRt.gameObject;

            view.artPlaceholder = GachaUi.Box(contentRt, "ArtPlaceholder", new Vector2(-105, 0), new Vector2(130, 130),
                GachaUi.GradeColor(PetGrade.Normal));
            view.initialText = GachaUi.Label(view.artPlaceholder.transform, "Initial", "?", 60, Vector2.zero,
                new Vector2(130, 130), Color.white);
            view.art = GachaUi.Box(contentRt, "Art", new Vector2(-105, 0), new Vector2(160, 160), Color.white, false);
            view.art.preserveAspect = true;
            view.art.raycastTarget = false;

            view.gradeChip = GachaUi.Box(contentRt, "GradeChip", new Vector2(10, 58), new Vector2(76, 32),
                GachaUi.GradeColor(PetGrade.Normal));
            view.gradeText = GachaUi.Label(view.gradeChip.transform, "GradeText", "노멀", 19, Vector2.zero,
                new Vector2(76, 32), GachaUi.GradeInk(PetGrade.Normal));
            view.nameText = GachaUi.Label(contentRt, "Name", "이름", 32, new Vector2(85, 14), new Vector2(220, 44),
                GachaUi.Ink, TextAlignmentOptions.Left);
            view.infoText = GachaUi.Label(contentRt, "Info", "", 22, new Vector2(85, -24), new Vector2(220, 32),
                GachaUi.SubInk, TextAlignmentOptions.Left);
            view.releaseButton = GachaUi.Button(contentRt, "ReleaseButton", "돌려보내기", 22, new Vector2(85, -66),
                new Vector2(210, 48), GachaUi.Panel, GachaUi.AccentDark);

            view.emptyText = GachaUi.Label(view.inner.transform, "Empty", "빈 칸", 30, Vector2.zero, Size,
                GachaUi.SubInk);
            return view;
        }

        /// <summary>보유 펫. data가 없으면(데이터에서 지워진 펫) id를 이름 대신 보여 준다.</summary>
        public void BindPet(OwnedPet pet, GachaPetData data, Action onRelease)
        {
            gameObject.SetActive(true);
            content.SetActive(true);
            emptyText.gameObject.SetActive(false);

            var grade = data != null ? data.Grade : PetGrade.Normal;
            var gradeColor = GachaUi.GradeColor(grade);
            frame.color = gradeColor;
            inner.color = GachaUi.Panel;
            gradeChip.color = gradeColor;
            gradeText.color = GachaUi.GradeInk(grade);
            gradeText.text = PetText.Grade(grade);

            string displayName = data != null ? data.DisplayName : pet.PetId;
            nameText.text = displayName;

            bool hasArt = data != null && data.Icon != null;
            art.gameObject.SetActive(hasArt);
            art.sprite = hasArt ? data.Icon : null;
            artPlaceholder.gameObject.SetActive(!hasArt);
            artPlaceholder.color = gradeColor;
            initialText.text = string.IsNullOrEmpty(displayName) ? "?" : displayName.Substring(0, 1);

            string element = data != null ? PetText.Element(data.MainElement) : "-";
            infoText.text = pet.IsWorking ? $"Lv.{pet.Level} · 일하는 중" : $"Lv.{pet.Level} · {element}";

            releaseButton.gameObject.SetActive(true);
            releaseButton.interactable = !pet.IsWorking;
            GachaUi.OnClick(releaseButton, () => onRelease?.Invoke());
        }

        /// <summary>열려 있지만 비어 있는 칸.</summary>
        public void BindEmpty()
        {
            gameObject.SetActive(true);
            content.SetActive(false);
            frame.color = GachaUi.PanelEdge;
            inner.color = GachaUi.Panel;
            emptyText.gameObject.SetActive(true);
            emptyText.text = "빈 칸";
        }

        /// <summary>아직 해금하지 않은 칸 (칸 해금은 펫 관리 화면에서 코인으로, 아직 없음).</summary>
        public void BindLocked()
        {
            gameObject.SetActive(true);
            content.SetActive(false);
            frame.color = GachaUi.Disabled;
            inner.color = GachaUi.Disabled;
            emptyText.gameObject.SetActive(true);
            emptyText.text = "잠긴 칸";
        }
    }
}
