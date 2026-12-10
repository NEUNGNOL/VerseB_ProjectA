using System.Collections.Generic;
using ProjectA.Data.Save;
using ProjectA.Save;
using ProjectA.UI;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 씨앗 상점 화면 (SeedShopPanel 프리팹의 루트, 로비의 씨앗 상점 버튼으로 진입).
    /// 레이어 (뒤 → 앞, Hierarchy 순서): Background → NPCCharacter → SeedSelectionPanel → MultiPurchasePanel → Header → AcquisitionPopup.
    /// 흐름: 카드를 눌러 여러 씨앗 담기/빼기(장바구니) → 오른쪽 아래 복수 구매 팝업에서 씨앗별 수량 조절
    ///       → 일괄 구매 → (재검증) → 골드 차감·씨앗 지급·저장을 한 번에 → 획득 팝업.
    /// </summary>
    public class SeedShopScreen : UIScreen
    {
        [Header("데이터")]
        [SerializeField] private SeedDatabase database;

        [Header("레이어")]
        [SerializeField] private SeedSelectionPanel selectionPanel;
        [SerializeField] private MultiPurchasePanel purchasePanel;
        [SerializeField] private GoldDisplay goldDisplay;
        [SerializeField] private AcquisitionPopup acquisitionPopup;

        [Header("구매")]
        [Tooltip("켜면 일괄 구매 전에 확인 팝업을 한 번 더 띄운다")]
        [SerializeField] private bool confirmBeforePurchase = false;
        [Tooltip("선택한 씨앗이 없으면 복수 구매 팝업을 숨긴다 (끄면 비어 있는 팝업 + 비활성 버튼)")]
        [SerializeField] private bool hidePanelWhenEmpty = true;

        [Header("문구")]
        [SerializeField] private string confirmTitle = "구매 확인";
        [Tooltip("{0}=씨앗 종류 수, {1}=전체 가격")]
        [TextArea(2, 4)] [SerializeField] private string confirmFormat = "씨앗 {0}종을\n{1} G에 구매할까요?";
        [SerializeField] private string confirmLabel = "구매";
        [SerializeField] private string cancelLabel = "취소";
        [SerializeField] private string okLabel = "확인";
        [SerializeField] private string shortTitle = "골드 부족";
        [Tooltip("{0}=필요 골드, {1}=보유 골드")]
        [TextArea(2, 4)] [SerializeField] private string shortFormat = "골드가 부족해요.\n필요 {0} G / 보유 {1} G";
        [SerializeField] private string unavailableTitle = "구매할 수 없어요";
        [Tooltip("{0}=씨앗 이름")]
        [SerializeField] private string lockedFormat = "{0}은(는) 아직 해금되지 않은 씨앗이에요.";
        [Tooltip("{0}=씨앗 이름")]
        [SerializeField] private string invalidFormat = "{0}은(는) 지금 구매할 수 없는 상품이에요.";
        [SerializeField] private string failTitle = "구매 실패";
        [SerializeField] private string failBody = "저장에 실패해서 구매하지 않았어요. 골드와 씨앗은 그대로예요.";

        private readonly PurchaseCart cart = new PurchaseCart();
        private readonly List<MultiPurchasePanel.Row> rows = new List<MultiPurchasePanel.Row>();
        private readonly List<PurchasedSeed> purchased = new List<PurchasedSeed>();
        private bool purchasing;

        public override ScreenId Id => ScreenId.SeedShop;

        /// <summary>구매 예정 목록 (테스트·디버그용으로 공개)</summary>
        public PurchaseCart Cart => cart;
        public bool Purchasing => purchasing;

        protected override void OnInitialize()
        {
            selectionPanel.Initialize();
            selectionPanel.SetSelectionSource(cart.Contains);
            selectionPanel.SeedClicked += OnSeedClicked;
            purchasePanel.Initialize();
            purchasePanel.QuantityChanged += (id, q) => cart.SetQuantity(id, q);
            purchasePanel.RemoveRequested += id => cart.Remove(id);
            purchasePanel.ClearRequested += cart.Clear;
            purchasePanel.PurchaseRequested += OnPurchaseRequested;
            if (acquisitionPopup != null) acquisitionPopup.HideImmediate();
            cart.Changed += RefreshCart;
        }

        public override void OnShow()
        {
            Ctx.Save.DataChanged += OnDataChanged;
            purchasing = false;
            purchasePanel.SetBusy(false);
            if (acquisitionPopup != null) acquisitionPopup.HideImmediate();
            cart.Clear();
            selectionPanel.SetSeeds(database != null ? database.GetShopSeeds() : null, Ctx.Save.Data);
            selectionPanel.ShowPage(0);
            OnDataChanged(Ctx.Save.Data);
        }

        public override void OnHide()
        {
            Ctx.Save.DataChanged -= OnDataChanged;
            purchasePanel.Hide();
            if (acquisitionPopup != null) acquisitionPopup.HideImmediate();
        }

        private void OnDestroy()
        {
            if (Ctx != null) Ctx.Save.DataChanged -= OnDataChanged;
        }

        /// <summary>상점 닫기(X) 버튼 (프리팹에서 연결).</summary>
        public void OnClickClose()
        {
            if (purchasing || (acquisitionPopup != null && acquisitionPopup.IsOpen)) return;
            Ctx.Router.Show(ScreenId.Lobby);
        }

        /// <summary>씨앗 데이터가 바뀌었을 때 목록·페이지를 다시 만든다 (에디터에서 데이터 수정 후 등).</summary>
        public void ReloadSeeds()
        {
            var shopSeeds = database != null ? database.GetShopSeeds() : null;
            selectionPanel.SetSeeds(shopSeeds, Ctx.Save.Data);
            cart.RemoveWhere(id => shopSeeds == null || shopSeeds.Find(s => s.Id == id) == null);
            RefreshCart();
        }

        /// <summary>카드 클릭: 담겨 있으면 빼고, 없으면 수량 1로 담는다. 잠긴 씨앗은 패널에서 이미 걸러진다.</summary>
        private void OnSeedClicked(SeedData seed)
        {
            if (purchasing || seed == null) return;
            if (!cart.Contains(seed.Id) && SeedBatchPurchase.CheckLine(seed, 1, Ctx.Save.Data) != BatchPurchaseResult.Success) return;
            cart.Toggle(seed.Id);
        }

        /// <summary>장바구니가 바뀌거나 골드가 바뀌면 카드 선택 표시·구매 팝업을 다시 그린다.</summary>
        private void RefreshCart()
        {
            selectionPanel.RefreshSelection();
            if (cart.IsEmpty && hidePanelWhenEmpty)
            {
                purchasePanel.Hide();
                return;
            }
            var data = Ctx != null ? Ctx.Save.Data : null;
            int gold = data != null ? data.player.gold : 0;
            rows.Clear();
            foreach (var line in cart.Lines)
            {
                var seed = database != null ? database.Find(line.seedId) : null;
                if (seed == null) continue;
                rows.Add(new MultiPurchasePanel.Row
                {
                    seed = seed,
                    quantity = line.quantity,
                    maxTarget = SeedBatchPurchase.MaxQuantity(cart, database, line.seedId, gold),
                });
            }
            var check = SeedBatchPurchase.Check(cart, database, data);
            purchasePanel.Show();
            purchasePanel.Refresh(rows, check, NameOf(check.seedId));
        }

        private void OnPurchaseRequested()
        {
            if (purchasing) return;
            if (!Recheck(out var check)) return;
            purchasing = true;
            purchasePanel.SetBusy(true);
            if (confirmBeforePurchase)
                Ctx.Modal.Show(confirmTitle, string.Format(confirmFormat, cart.Count, check.total.ToString("N0")),
                    confirmLabel, Buy, cancelLabel, EndPurchase);
            else Buy();
        }

        private void Buy()
        {
            bool success = false;
            try
            {
                // 확인 팝업이 떠 있는 사이 상태가 바뀌었을 수 있어 실제 처리 직전에 다시 검사한다.
                if (!Recheck(out _)) return;
                var result = SeedBatchPurchase.Execute(Ctx.Save, cart, database, purchased);
                switch (result)
                {
                    case BatchPurchaseResult.Success:
                        success = true;
                        break;
                    case BatchPurchaseResult.NotEnoughGold:
                        ShowShort(SeedBatchPurchase.Check(cart, database, Ctx.Save.Data));
                        break;
                    case BatchPurchaseResult.SaveFailed:
                        Ctx.Modal.Show(failTitle, failBody, okLabel, null);
                        break;
                    default:
                        Recheck(out _);
                        break;
                }
            }
            finally
            {
                if (success)
                {
                    // 골드·카드 갱신 → 획득 팝업 → 장바구니 비우기 (이 순서)
                    OnDataChanged(Ctx.Save.Data);
                    ShowAcquired();
                    cart.Clear();
                }
                EndPurchase();
            }
        }

        private void ShowAcquired()
        {
            if (acquisitionPopup == null) return;
            var entries = new List<AcquisitionPopup.Entry>(purchased.Count);
            foreach (var p in purchased)
                entries.Add(new AcquisitionPopup.Entry(p.seed.Id, p.seed.DisplayName, p.seed.Icon, p.quantity));
            acquisitionPopup.Show(entries);
        }

        private void EndPurchase()
        {
            purchasing = false;
            purchasePanel.SetBusy(false);
            RefreshCart();
        }

        /// <summary>장바구니 전체를 다시 검사하고, 안 되면 안내 팝업을 띄운다. (장바구니는 그대로 둔다)</summary>
        private bool Recheck(out CartCheck check)
        {
            check = SeedBatchPurchase.Check(cart, database, Ctx.Save.Data);
            switch (check.block)
            {
                case BatchPurchaseResult.Success: return true;
                case BatchPurchaseResult.Empty: return false;
                case BatchPurchaseResult.NotEnoughGold: ShowShort(check); return false;
                case BatchPurchaseResult.Locked:
                    Ctx.Modal.Show(unavailableTitle, string.Format(lockedFormat, NameOf(check.seedId)), okLabel, null); return false;
                default:
                    Ctx.Modal.Show(unavailableTitle, string.Format(invalidFormat, NameOf(check.seedId)), okLabel, null); return false;
            }
        }

        private void ShowShort(CartCheck check)
        {
            Ctx.Modal.Show(shortTitle, string.Format(shortFormat, check.total.ToString("N0"), check.gold.ToString("N0")), okLabel, null);
        }

        private string NameOf(string seedId)
        {
            if (string.IsNullOrEmpty(seedId)) return "";
            var seed = database != null ? database.Find(seedId) : null;
            return seed != null ? seed.DisplayName : seedId;
        }

        private int Gold => Ctx.Save.Data != null ? Ctx.Save.Data.player.gold : 0;

        private void OnDataChanged(SaveData data)
        {
            goldDisplay.SetGold(Gold);
            selectionPanel.RefreshStates(data);
            if (!purchasing) RefreshCart();
        }
    }
}
