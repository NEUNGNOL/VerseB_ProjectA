using System;
using Gacha.Core;
using Gacha.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PetManage
{
    /// <summary>
    /// 펫 관리 왼쪽 슬롯 목록의 칸 1개 (노션 '시스템 디자인 - 펫 관리': 펫 이미지, 이름, 속성 아이콘).
    /// 보유 펫 / 빈 칸 / 열 수 있는 칸(코인) / 잠긴 칸으로 보인다. 칸 전체가 버튼이다.
    /// 속성 아이콘 그림이 아직 없어 속성 색 점으로 대신한다. 속성이 2개인 펫은 점 2개(왼쪽부터 속성 순서).
    /// </summary>
    public class PetListCell : MonoBehaviour
    {
        public static readonly Vector2 Size = new Vector2(290, 218);
        private const float DotX = 92f;
        private const float SecondDotX = 58f;
        private const float DotY = 81f;

        [SerializeField] private Button button;
        [SerializeField] private Image frame;
        [SerializeField] private Image inner;
        [SerializeField] private GameObject petContent;
        [SerializeField] private Image art;
        [SerializeField] private Image artPlaceholder;
        [SerializeField] private TMP_Text initialText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Image elementDot;
        [SerializeField] private Image elementDot2;
        [SerializeField] private GameObject upBadge;
        [SerializeField] private GameObject workBadge;
        [SerializeField] private TMP_Text stateText;
        [Tooltip("잠긴 칸 · 열 수 있는 칸에 보이는 자물쇠 (없어도 된다)")]
        [SerializeField] private Image lockIcon;

        private static PetManageArt Art => PetManageArt.Current != null && PetManageArt.Current.Ready ? PetManageArt.Current : null;

        /// <summary>에디터 씬 빌더에서만 부른다.</summary>
        public static PetListCell Build(Transform parent, string name)
        {
            var root = GachaUi.Rect(parent, name, Vector2.zero, Size);
            var cell = root.gameObject.AddComponent<PetListCell>();

            cell.frame = GachaUi.Box(root, "Frame", Vector2.zero, Size, GachaUi.PanelEdge);
            GachaUi.AddShadow(cell.frame);
            cell.button = cell.frame.gameObject.AddComponent<Button>();
            cell.button.targetGraphic = cell.frame;
            var colors = cell.button.colors;
            colors.disabledColor = Color.white; // 빈 칸 · 잠긴 칸은 흐리게 하지 않고 색으로만 구분
            cell.button.colors = colors;
            cell.inner = GachaUi.Box(cell.frame.transform, "Inner", Vector2.zero, Size - new Vector2(12, 12), GachaUi.Panel);
            cell.inner.raycastTarget = false;

            var content = GachaUi.Stretch(cell.inner.transform, "PetContent");
            cell.petContent = content.gameObject;
            cell.artPlaceholder = GachaUi.Box(content, "ArtPlaceholder", new Vector2(0, 18), new Vector2(110, 110),
                GachaUi.GradeColor(PetGrade.Normal));
            cell.artPlaceholder.raycastTarget = false;
            cell.initialText = GachaUi.Label(cell.artPlaceholder.transform, "Initial", "?", 52, Vector2.zero,
                new Vector2(110, 110), Color.white);
            cell.art = GachaUi.Box(content, "Art", new Vector2(0, 18), new Vector2(140, 140), Color.white, false);
            cell.art.preserveAspect = true;
            cell.art.raycastTarget = false;
            cell.nameText = GachaUi.Label(content, "Name", "이름", 26, new Vector2(0, -78), new Vector2(260, 36), GachaUi.Ink);
            cell.levelText = GachaUi.Label(content, "Level", "Lv.1", 20, new Vector2(-100, 84), new Vector2(80, 28),
                GachaUi.SubInk, TextAlignmentOptions.Left);
            cell.elementDot = GachaUi.Box(content, "ElementDot", new Vector2(DotX, DotY), new Vector2(18, 18),
                GachaUi.ElementColor(PetElement.None));
            cell.elementDot.raycastTarget = false;
            cell.elementDot2 = GachaUi.Box(content, "ElementDot2", new Vector2(SecondDotX, DotY), new Vector2(18, 18),
                GachaUi.ElementColor(PetElement.None));
            cell.elementDot2.raycastTarget = false;
            cell.elementDot2.gameObject.SetActive(false);

            var up = GachaUi.Box(content, "UpBadge", new Vector2(100, 50), new Vector2(56, 28), GachaUi.Accent);
            up.raycastTarget = false;
            GachaUi.Label(up.transform, "Text", "UP", 18, Vector2.zero, new Vector2(56, 28), Color.white);
            cell.upBadge = up.gameObject;
            var work = GachaUi.Box(content, "WorkBadge", new Vector2(-92, 50), new Vector2(76, 28), GachaUi.Banner);
            work.raycastTarget = false;
            GachaUi.Label(work.transform, "Text", "일하는 중", 16, Vector2.zero, new Vector2(76, 28), GachaUi.AccentDark);
            cell.workBadge = work.gameObject;

            cell.stateText = GachaUi.Label(cell.inner.transform, "State", "빈 칸", 28, Vector2.zero, Size, GachaUi.SubInk);
            return cell;
        }

        public void BindPet(OwnedPet pet, GachaPetData data, bool selected, Action onClick, bool catalog = false)
        {
            gameObject.SetActive(true);
            petContent.SetActive(true);
            stateText.gameObject.SetActive(false);

            var grade = data != null ? data.Grade : PetGrade.Normal;
            var gradeColor = GachaUi.GradeColor(grade);
            if (Art != null)
            {
                frame.sprite = selected ? Art.slotSelected : Art.slotNormal;
                frame.color = Color.white;
                inner.enabled = false;
            }
            else
            {
                frame.color = selected ? GachaUi.AccentDark : gradeColor;
                inner.color = selected ? GachaUi.Banner : GachaUi.Panel;
            }
            if (lockIcon != null) lockIcon.gameObject.SetActive(false);

            string displayName = data != null ? data.DisplayName : pet.PetId;
            nameText.text = displayName;
            bool missing = catalog && string.IsNullOrEmpty(pet.InstanceId);
            levelText.text = missing ? "미보유" : $"Lv.{pet.Level}";
            art.color = missing ? GachaUi.WithAlpha(Color.white, 0.55f) : Color.white;
            bool hasArt = data != null && data.Icon != null;
            art.gameObject.SetActive(hasArt);
            art.sprite = hasArt ? data.Icon : null;
            artPlaceholder.gameObject.SetActive(!hasArt);
            artPlaceholder.color = gradeColor;
            initialText.text = string.IsNullOrEmpty(displayName) ? "?" : displayName.Substring(0, 1);
            BindElements(data);
            upBadge.SetActive(!catalog && PetGrowthService.CanLevelUp(pet));
            workBadge.SetActive(!catalog && pet.IsWorking);

            button.interactable = true;
            GachaUi.OnClick(button, () => onClick?.Invoke());
        }

        /// <summary>속성 점: 1개면 오른쪽 위에 1개, 2개면 나란히 2개 (첫 속성이 왼쪽).</summary>
        private void BindElements(GachaPetData data)
        {
            var elements = data != null ? data.Elements : null;
            int count = elements != null ? elements.Count : 0;
            var first = count > 0 ? elements[0] : PetElement.None;
            if (count < 2)
            {
                SetDot(elementDot, first, DotX);
                if (elementDot2 != null) elementDot2.gameObject.SetActive(false);
                return;
            }
            EnsureSecondDot();
            SetDot(elementDot, first, SecondDotX);
            SetDot(elementDot2, elements[1], DotX);
        }

        private static void SetDot(Image dot, PetElement element, float x)
        {
            dot.gameObject.SetActive(true);
            var icon = Art != null ? Art.ElementIcon(element) : null;
            if (icon != null)
            {
                dot.sprite = icon;
                dot.type = Image.Type.Simple;
                dot.preserveAspect = true;
                dot.color = Color.white;
            }
            else dot.color = GachaUi.ElementColor(element);
            var rect = (RectTransform)dot.transform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        /// <summary>빌더를 다시 돌리기 전에 만든 씬에는 두 번째 점이 없어서, 첫 점을 복사해 만든다.</summary>
        private void EnsureSecondDot()
        {
            if (elementDot2 != null) return;
            elementDot2 = Instantiate(elementDot, elementDot.transform.parent);
            elementDot2.name = "ElementDot2";
        }

        public void BindEmpty()
        {
            BindState(Art != null ? "" : "빈 칸", GachaUi.PanelEdge, GachaUi.Panel, null);
        }

        /// <summary>다음에 열 수 있는 잠긴 칸 (누르면 코인으로 해금을 묻는다).</summary>
        public void BindUnlockable(int cost, Action onClick)
        {
            BindState(Art != null ? $"{cost:N0}코인으로 열기" : $"잠긴 칸\n{cost:N0}코인으로 열기",
                GachaUi.Accent, GachaUi.Banner, onClick, true);
        }

        public void BindLocked()
        {
            BindState(Art != null ? "" : "잠긴 칸", GachaUi.Disabled, GachaUi.Disabled, null, true);
        }

        public void Hide() => gameObject.SetActive(false);

        private void BindState(string text, Color frameColor, Color innerColor, Action onClick, bool locked = false)
        {
            gameObject.SetActive(true);
            petContent.SetActive(false);
            stateText.gameObject.SetActive(!string.IsNullOrEmpty(text));
            stateText.text = text;
            if (Art != null)
            {
                // 빈 칸 그림(점선 + 발자국) 위에 잠긴 칸은 자물쇠를 올리고 흐리게
                frame.sprite = Art.slotEmpty;
                frame.color = locked && onClick == null ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
                inner.enabled = false;
                if (lockIcon != null)
                {
                    lockIcon.gameObject.SetActive(locked);
                    lockIcon.color = onClick != null ? Color.white : new Color(1f, 1f, 1f, 0.6f);
                }
            }
            else
            {
                frame.color = frameColor;
                inner.color = innerColor;
            }
            button.interactable = onClick != null;
            GachaUi.OnClick(button, () => onClick?.Invoke());
        }
    }
}
