using ProjectA.Data.Save;
using ProjectA.Save;
using ProjectA.UI;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 씨앗 상점 화면 (SeedShopPanel 프리팹의 루트, 로비의 씨앗 상점 버튼으로 진입).
    /// 레이어 (뒤 → 앞, Hierarchy 순서): Background → NPCCharacter → SeedSelectionPanel → PurchasePopup → Header.
    /// 흐름: 카드 선택 → 오른쪽 아래 구매 팝업 → 구매하기 → 확인 팝업 → (재검증) → 골드 차감·씨앗 저장.
    /// </summary>
    public class SeedShopScreen : UIScreen
    {
        [Header("데이터")]
        [SerializeField] private SeedDatabase database;

        [Header("레이어")]
        [SerializeField] private SeedSelectionPanel selectionPanel;
        [SerializeField] private SeedPurchasePopup purchasePopup;
        [SerializeField] private GoldDisplay goldDisplay;

        [Header("문구")]
        [SerializeField] private string confirmTitle = "구매 확인";
        [Tooltip("{0}=씨앗 이름, {1}=수량, {2}=총 가격")]
        [TextArea(2, 4)] [SerializeField] private string confirmFormat = "{0} x{1}\n{2} G를 사용해 구매할까요?";
        [SerializeField] private string confirmLabel = "구매";
        [SerializeField] private string cancelLabel = "취소";
        [SerializeField] private string okLabel = "확인";
        [Tooltip("{0}=씨앗 이름, {1}=수량")]
        [SerializeField] private string successFormat = "{0} {1}개를 샀어요.";
        [SerializeField] private string shortTitle = "골드 부족";
        [Tooltip("{0}=필요 골드, {1}=보유 골드")]
        [TextArea(2, 4)] [SerializeField] private string shortFormat = "골드가 부족해요.\n필요 {0} G / 보유 {1} G";
        [SerializeField] private string unavailableTitle = "구매할 수 없어요";
        [SerializeField] private string lockedBody = "아직 해금되지 않은 씨앗이에요.";
        [SerializeField] private string invalidBody = "지금은 구매할 수 없는 상품이에요.";
        [SerializeField] private string failTitle = "구매 실패";
        [SerializeField] private string failBody = "저장에 실패해서 구매하지 않았어요. 잠시 후 다시 시도해 주세요.";

        private bool purchasing;

        public override ScreenId Id => ScreenId.SeedShop;

        protected override void OnInitialize()
        {
            selectionPanel.Initialize();
            selectionPanel.SeedSelected += OnSeedSelected;
            purchasePopup.Initialize();
            purchasePopup.PurchaseRequested += OnPurchaseRequested;
            purchasePopup.Closed += selectionPanel.ClearSelection;
        }

        public override void OnShow()
        {
            Ctx.Save.DataChanged += OnDataChanged;
            purchasing = false;
            purchasePopup.Hide();
            selectionPanel.ClearSelection();
            selectionPanel.SetSeeds(database != null ? database.GetShopSeeds() : null, Ctx.Save.Data);
            selectionPanel.ShowPage(0);
            OnDataChanged(Ctx.Save.Data);
        }

        public override void OnHide()
        {
            Ctx.Save.DataChanged -= OnDataChanged;
            purchasePopup.Hide();
        }

        private void OnDestroy()
        {
            if (Ctx != null) Ctx.Save.DataChanged -= OnDataChanged;
        }

        /// <summary>상점 닫기(X) 버튼 (프리팹에서 연결).</summary>
        public void OnClickClose()
        {
            if (purchasing) return;
            Ctx.Router.Show(ScreenId.Lobby);
        }

        /// <summary>씨앗 데이터가 바뀌었을 때 목록·페이지를 다시 만든다 (에디터에서 데이터 수정 후 등).</summary>
        public void ReloadSeeds()
        {
            selectionPanel.SetSeeds(database != null ? database.GetShopSeeds() : null, Ctx.Save.Data);
            if (purchasePopup.IsOpen && (purchasePopup.Seed == null || !purchasePopup.Seed.IsVisible)) purchasePopup.Hide();
        }

        private void OnSeedSelected(SeedData seed) => purchasePopup.Show(seed, Ctx.Save.Data);

        private void OnPurchaseRequested(SeedData seed, int quantity)
        {
            if (purchasing) return;
            if (!Recheck(seed, quantity)) return;
            purchasing = true;
            purchasePopup.SetBusy(true);
            long total = (long)seed.Price * quantity;
            Ctx.Modal.Show(confirmTitle, string.Format(confirmFormat, seed.DisplayName, quantity, total.ToString("N0")),
                confirmLabel, () => Buy(seed, quantity), cancelLabel, EndPurchase);
        }

        private void Buy(SeedData seed, int quantity)
        {
            try
            {
                // 확인 팝업이 떠 있는 사이 상태가 바뀌었을 수 있어 실제 처리 직전에 다시 검사한다.
                if (!Recheck(seed, quantity)) return;
                switch (Ctx.Save.Purchase(seed.Id, seed.Price, quantity))
                {
                    case PurchaseResult.Success:
                        Ctx.Toast.Show(string.Format(successFormat, seed.DisplayName, quantity));
                        break;
                    case PurchaseResult.NotEnoughGold:
                        ShowShort(seed, quantity);
                        break;
                    default:
                        Ctx.Modal.Show(failTitle, Ctx.Save.LastError ?? failBody, okLabel, null);
                        break;
                }
            }
            finally { EndPurchase(); }
        }

        private void EndPurchase()
        {
            purchasing = false;
            purchasePopup.SetBusy(false);
        }

        /// <summary>골드·해금·수량을 다시 검사하고, 안 되면 안내 팝업을 띄운다. (구매 팝업은 그대로 둔다)</summary>
        private bool Recheck(SeedData seed, int quantity)
        {
            switch (SeedShopRules.Check(seed, Ctx.Save.Data, quantity))
            {
                case SeedBuyBlock.None: return true;
                case SeedBuyBlock.NotEnoughGold: ShowShort(seed, quantity); return false;
                case SeedBuyBlock.Locked: Ctx.Modal.Show(unavailableTitle, lockedBody, okLabel, null); return false;
                default: Ctx.Modal.Show(unavailableTitle, invalidBody, okLabel, null); return false;
            }
        }

        private void ShowShort(SeedData seed, int quantity)
        {
            long total = (long)seed.Price * quantity;
            Ctx.Modal.Show(shortTitle, string.Format(shortFormat, total.ToString("N0"), Gold.ToString("N0")), okLabel, null);
        }

        private int Gold => Ctx.Save.Data != null ? Ctx.Save.Data.player.gold : 0;

        private void OnDataChanged(SaveData data)
        {
            goldDisplay.SetGold(Gold);
            selectionPanel.RefreshStates(data);
            purchasePopup.UpdateData(data);
        }
    }
}
