using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 씨앗 창고의 슬롯 하나 (SeedWarehouseItem 프리팹).
    /// 데이터(아이콘·이름·속성·수량)만 바꾸고, 위치·크기·색·Image 설정은 건드리지 않는다.
    /// 그래서 이미지 담당자가 프리팹에서 바꾼 디자인이 Play Mode에서도 그대로 유지된다.
    /// </summary>
    public class SeedWarehouseItem : MonoBehaviour
    {
        [Header("상태별 묶음")]
        [Tooltip("씨앗이 있을 때 보이는 묶음 (아이콘·이름·속성·수량)")]
        [SerializeField] private GameObject filledContent;
        [Tooltip("빈 슬롯 이미지 (페이지의 남는 칸). 비워 두면 남는 칸은 통째로 숨긴다")]
        [SerializeField] private GameObject emptySlot;
        [Tooltip("씨앗이 있을 때만 보이는 슬롯 배경 (비워도 됨)")]
        [SerializeField] private GameObject filledBackground;

        [Header("데이터 표시")]
        [Tooltip("씨앗 아이콘. 씨앗 데이터에 아이콘이 없으면 프리팹에 넣어 둔 이미지를 그대로 쓴다")]
        [SerializeField] private Image seedIcon;
        [SerializeField] private TMP_Text seedName;
        [Tooltip("작물 속성 아이콘")]
        [SerializeField] private Image elementIcon;
        [Tooltip("속성 이름 글자 (임시 아이콘용. 실제 아이콘을 넣으면 꺼도 됨)")]
        [SerializeField] private TMP_Text elementLabel;
        [SerializeField] private TMP_Text countText;
        [Tooltip("{0}=보유 수량")]
        [SerializeField] private string countFormat = "x{0}";

        [Header("참조")]
        [Tooltip("속성별 아이콘 모음 (Data/ElementIconSet)")]
        [SerializeField] private ElementIconSet elementIcons;
        [Tooltip("속성이 None인 씨앗은 속성 아이콘을 숨긴다")]
        [SerializeField] private bool hideElementWhenNone = true;
        [Tooltip("씨앗 데이터에서 지워진 씨앗을 가지고 있을 때 이름 자리")]
        [SerializeField] private string unknownName = "알 수 없는 씨앗";

        private Sprite defaultIcon;
        private Sprite defaultElementIcon;
        private Color defaultElementColor = Color.white;
        private bool captured;

        public string SeedId { get; private set; }
        public int Count { get; private set; }
        public bool IsEmpty => string.IsNullOrEmpty(SeedId);

        // 프리팹에 넣어 둔 이미지를 "데이터에 이미지가 없을 때" 쓰려고 처음 한 번만 기억한다.
        private void Capture()
        {
            if (captured) return;
            captured = true;
            if (seedIcon != null) defaultIcon = seedIcon.sprite;
            if (elementIcon != null) { defaultElementIcon = elementIcon.sprite; defaultElementColor = elementIcon.color; }
        }

        public void Bind(OwnedSeed owned)
        {
            Capture();
            SeedId = owned.id;
            Count = owned.count;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            SetState(true);

            var seed = owned.seed;
            if (seedIcon != null) seedIcon.sprite = seed != null && seed.Icon != null ? seed.Icon : defaultIcon;
            if (seedName != null) seedName.text = seed != null ? seed.DisplayName : unknownName;
            if (countText != null) countText.text = string.Format(countFormat, owned.count.ToString("N0"));
            BindElement(seed != null ? seed.CropElement : CropElement.None, seed == null);
        }

        /// <summary>페이지의 남는 칸. 빈 슬롯 이미지가 있으면 보여 주고, 없으면 숨긴다.</summary>
        public void SetEmpty()
        {
            Capture();
            SeedId = null;
            Count = 0;
            if (emptySlot == null) { gameObject.SetActive(false); return; }
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            SetState(false);
        }

        private void SetState(bool filled)
        {
            if (filledContent != null && filledContent.activeSelf != filled) filledContent.SetActive(filled);
            if (filledBackground != null && filledBackground.activeSelf != filled) filledBackground.SetActive(filled);
            if (emptySlot != null && emptySlot.activeSelf == filled) emptySlot.SetActive(!filled);
        }

        private void BindElement(CropElement element, bool unknown)
        {
            if (elementIcon == null) return;
            bool show = !unknown && !(hideElementWhenNone && element == CropElement.None);
            if (elementIcon.gameObject.activeSelf != show) elementIcon.gameObject.SetActive(show);
            if (!show) return;
            var entry = elementIcons != null ? elementIcons.Get(element) : null;
            elementIcon.sprite = entry != null && entry.icon != null ? entry.icon : defaultElementIcon;
            elementIcon.color = entry != null ? entry.tint : defaultElementColor;
            if (elementLabel != null) elementLabel.text = entry != null ? entry.displayName : element.ToString();
        }
    }
}
