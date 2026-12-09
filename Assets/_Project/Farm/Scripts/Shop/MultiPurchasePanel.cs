using System;
using ProjectA.Data.Save;
using ProjectA.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 오른쪽 아래 구매 팝업 (SeedPurchasePopup 프리팹). 화면을 막지 않는 비모달 패널이다.
    /// 씨앗을 고르면 나타나고, 다른 씨앗을 고르면 내용만 바뀐다(수량은 1로 초기화).
    /// 구매 버튼을 누르면 PurchaseRequested로 알리고, 확인 팝업과 실제 구매는 SeedShopScreen이 맡는다.
    /// </summary>
    public class SeedPurchasePopup : MonoBehaviour
    {
        [Tooltip("켜고 끄는 대상 (보통 자기 자신)")]
        [SerializeField] private GameObject root;
        [SerializeField] private ImagePlaceholder selectedSeedIcon;
        [SerializeField] private TMP_Text seedName;
        [SerializeField] private TMP_Text seedDescription;
        [SerializeField] private TMP_Text growthTime;
        [SerializeField] private TMP_Text ownedQuantity;
        [SerializeField] private TMP_Text unitPrice;
        [SerializeField] private QuantitySelector quantitySelector;
        [SerializeField] private TMP_Text totalPrice;
        [SerializeField] private Button purchaseButton;
        [SerializeField] private TMP_Text purchaseButtonLabel;

        [Header("문구")]
        [Tooltip("{0}=분")] [SerializeField] private string growthFormat = "성장 {0}분";
        [Tooltip("{0}=개수")] [SerializeField] private string ownedFormat = "보유 {0}개";
        [Tooltip("{0}=가격")] [SerializeField] private string unitPriceFormat = "개당 {0} G";
        [Tooltip("{0}=총 가격")] [SerializeField] private string totalFormat = "총 가격: {0} G";
        [SerializeField] private string buyLabel = "구매하기";
        [SerializeField] private string notEnoughGoldLabel = "골드 부족";
        [Tooltip("{0}=필요 레벨")] [SerializeField] private string lockedLabel = "Lv.{0} 해금";
        [SerializeField] private string unavailableLabel = "구매 불가";
        [SerializeField] private string busyLabel = "구매 중…";
        [SerializeField] private Color totalNormalColor = new Color(0.13f, 0.13f, 0.13f);
        [SerializeField] private Color totalShortColor = new Color(0.78f, 0.18f, 0.18f);

        private SaveData data;
        private bool busy;

        public event Action<SeedData, int> PurchaseRequested;
        public event Action Closed;

        public SeedData Seed { get; private set; }
        public int Quantity => quantitySelector.Value;
        public bool IsOpen => root.activeSelf;
        public SeedBuyBlock Block { get; private set; } = SeedBuyBlock.Invalid;

        public void Initialize()
        {
            quantitySelector.Changed += _ => Refresh();
            Hide();
        }

        /// <summary>씨앗을 보여 준다. 다른 씨앗이면 수량을 1로 되돌린다.</summary>
        public void Show(SeedData seed, SaveData saveData)
        {
            bool sameSeed = Seed == seed;
            Seed = seed;
            data = saveData;
            selectedSeedIcon.SetSprite(seed.Icon);
            seedName.text = seed.DisplayName;
            seedDescription.text = seed.Description;
            growthTime.text = string.Format(growthFormat, seed.GrowthMinutes);
            unitPrice.text = string.Format(unitPriceFormat, seed.Price.ToString("N0"));
            if (!sameSeed) quantitySelector.ResetValue();
            if (!root.activeSelf) root.SetActive(true);
            Refresh();
        }

        /// <summary>골드·보유 수량이 바뀌었을 때 (구매 직후 등).</summary>
        public void UpdateData(SaveData saveData)
        {
            data = saveData;
            if (Seed != null) Refresh();
        }

        /// <summary>구매 처리 중에는 버튼을 막아 중복 구매를 막는다.</summary>
        public void SetBusy(bool value)
        {
            busy = value;
            if (Seed != null) Refresh();
        }

        public void Hide()
        {
            Seed = null;
            busy = false;
            if (root.activeSelf) root.SetActive(false);
        }

        // ---------- Button onClick (프리팹에서 연결) ----------
        public void OnClickPurchase()
        {
            if (Seed == null || busy || Block != SeedBuyBlock.None) return;
            PurchaseRequested?.Invoke(Seed, Quantity);
        }

        public void OnClickClose()
        {
            Hide();
            Closed?.Invoke();
        }

        private void Refresh()
        {
            int gold = data != null ? data.player.gold : 0;
            int owned = CountOf(Seed.Id);
            bool unlocked = SeedShopRules.IsUnlocked(Seed, data);
            ownedQuantity.text = string.Format(ownedFormat, owned.ToString("N0"));

            quantitySelector.Configure(SeedShopRules.MinQuantity, Seed.MaxPerPurchase,
                SeedShopRules.MaxAffordable(Seed, gold), unlocked && !busy);

            long total = (long)Seed.Price * Quantity;
            totalPrice.text = string.Format(totalFormat, total.ToString("N0"));
            Block = SeedShopRules.Check(Seed, data, Quantity);
            totalPrice.color = Block == SeedBuyBlock.NotEnoughGold ? totalShortColor : totalNormalColor;

            purchaseButton.interactable = !busy && Block == SeedBuyBlock.None;
            if (purchaseButtonLabel != null)
                purchaseButtonLabel.text = busy ? busyLabel : LabelFor(Block);
        }

        private string LabelFor(SeedBuyBlock block)
        {
            switch (block)
            {
                case SeedBuyBlock.None: return buyLabel;
                case SeedBuyBlock.NotEnoughGold: return notEnoughGoldLabel;
                case SeedBuyBlock.Locked: return string.Format(lockedLabel, Seed.UnlockCondition.requiredLevel);
                default: return unavailableLabel;
            }
        }

        private int CountOf(string id)
        {
            if (data == null) return 0;
            var stack = data.inventory.items.Find(s => s.itemId == id);
            return stack != null ? stack.count : 0;
        }
    }
}
