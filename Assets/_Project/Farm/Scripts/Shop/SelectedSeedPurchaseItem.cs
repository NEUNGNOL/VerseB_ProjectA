using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 복수 구매 팝업의 목록 한 줄 (SelectedSeedPurchaseItem 프리팹): 아이콘 · 이름 · 개당 가격 · 수량(MIN/−/+/MAX) · 선택 해제.
    /// 데이터만 바꾸고 위치·크기·Image 설정은 건드리지 않는다.
    /// </summary>
    public class SelectedSeedPurchaseItem : MonoBehaviour
    {
        [Tooltip("씨앗 아이콘. 데이터에 아이콘이 없으면 프리팹에 넣어 둔 이미지를 그대로 쓴다")]
        [SerializeField] private Image seedIcon;
        [SerializeField] private TMP_Text seedName;
        [SerializeField] private TMP_Text unitPriceText;
        [Tooltip("이 줄의 합계 (비워도 됨)")]
        [SerializeField] private TMP_Text lineTotalText;
        [SerializeField] private QuantitySelector quantity;
        [SerializeField] private Button removeButton;

        [Header("문구")]
        [Tooltip("{0}=개당 가격")]
        [SerializeField] private string unitPriceFormat = "개당 {0} G";
        [Tooltip("{0}=줄 합계")]
        [SerializeField] private string lineTotalFormat = "{0} G";

        private Sprite defaultIcon;
        private bool captured;
        private Action<string, int> onQuantity;
        private Action<string> onRemove;
        private bool binding;

        public string SeedId { get; private set; }
        public int Quantity => quantity != null ? quantity.Value : 0;

        private void Awake() => Hook();

        private bool hooked;
        private void Hook()
        {
            if (hooked) return;
            hooked = true;
            if (quantity != null) quantity.Changed += v => { if (!binding) onQuantity?.Invoke(SeedId, v); };
        }

        public void SetHandlers(Action<string, int> quantityChanged, Action<string> removeClicked)
        {
            Hook();
            onQuantity = quantityChanged;
            onRemove = removeClicked;
        }

        /// <summary>한 줄을 채운다. maxTarget = MAX 버튼 수량 (다른 씨앗 예정 금액까지 고려), limit = 1회 구매 제한.</summary>
        public void Bind(SeedData seed, int count, int maxTarget, bool interactable)
        {
            if (!captured) { captured = true; if (seedIcon != null) defaultIcon = seedIcon.sprite; }
            SeedId = seed.Id;
            name = "SelectedSeedPurchaseItem_" + seed.Id;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (seedIcon != null) seedIcon.sprite = seed.Icon != null ? seed.Icon : defaultIcon;
            if (seedName != null) seedName.text = seed.DisplayName;
            if (unitPriceText != null) unitPriceText.text = string.Format(unitPriceFormat, seed.Price.ToString("N0"));
            if (lineTotalText != null) lineTotalText.text = string.Format(lineTotalFormat, ((long)seed.Price * count).ToString("N0"));
            binding = true;
            quantity.Configure(1, seed.MaxPerPurchase, maxTarget, interactable);
            quantity.SetValue(count, false);
            binding = false;
            if (removeButton != null) removeButton.interactable = interactable;
        }

        public void Clear()
        {
            SeedId = null;
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        // ---------- Button onClick (프리팹에서 연결) ----------
        public void OnClickRemove()
        {
            if (SeedId != null) onRemove?.Invoke(SeedId);
        }
    }
}
