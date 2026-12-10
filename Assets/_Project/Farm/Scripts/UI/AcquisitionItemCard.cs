using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 획득 팝업의 아이템 카드 하나 (AcquisitionItemCard 프리팹): 카드 프레임 · 내부 배경 · 아이콘 · 수량 배경 · 수량.
    /// 데이터(아이콘·수량·이름)만 바꾸고 프레임·배경 이미지와 위치·크기는 건드리지 않는다.
    /// 씨앗 전용이 아니라 아이콘과 수량만 있으면 다른 아이템에도 쓸 수 있다.
    /// </summary>
    public class AcquisitionItemCard : MonoBehaviour
    {
        [Tooltip("아이템 아이콘. 데이터에 아이콘이 없으면 프리팹에 넣어 둔 이미지를 그대로 쓴다")]
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text countText;
        [Tooltip("{0}=이번에 획득한 수량")]
        [SerializeField] private string countFormat = "x{0}";
        [Tooltip("아이템 이름 (비워도 됨, 기본 프리팹에서는 꺼져 있음)")]
        [SerializeField] private TMP_Text nameText;
        [Tooltip("등장 연출에서 크기를 키울 대상 (비우면 이 오브젝트)")]
        [SerializeField] private RectTransform scaleTarget;

        private Sprite defaultIcon;
        private bool captured;
        private Vector3 baseScale = Vector3.one;

        public string ItemId { get; private set; }
        public int Count { get; private set; }
        public RectTransform ScaleTarget => scaleTarget != null ? scaleTarget : (RectTransform)transform;
        public Vector3 BaseScale => baseScale;

        private void Capture()
        {
            if (captured) return;
            captured = true;
            if (icon != null) defaultIcon = icon.sprite;
            baseScale = ScaleTarget.localScale;
        }

        public void Bind(AcquisitionPopup.Entry entry)
        {
            Capture();
            ItemId = entry.id;
            Count = entry.quantity;
            name = "AcquisitionItemCard_" + entry.id;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (icon != null) icon.sprite = entry.icon != null ? entry.icon : defaultIcon;
            if (countText != null) countText.text = string.Format(countFormat, entry.quantity.ToString("N0"));
            if (nameText != null) nameText.text = entry.displayName;
            ScaleTarget.localScale = baseScale;
        }

        public void Clear()
        {
            Capture();
            ItemId = null;
            Count = 0;
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }
    }
}
