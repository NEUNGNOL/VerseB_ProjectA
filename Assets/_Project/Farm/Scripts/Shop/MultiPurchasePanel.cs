using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 오른쪽 아래 복수 구매 팝업 (MultiPurchasePanel 프리팹). NPC 위에 겹쳐 보이는 비모달 팝업이다.
    /// - 선택한 씨앗 종류 수, 씨앗 목록(줄마다 수량 조절·선택 해제), 전체 가격, 골드 부족 안내, 일괄 구매 버튼.
    /// - 목록이 길어지면 팝업 크기는 그대로이고 목록 안에서 스크롤된다.
    /// - 표시만 담당한다. 장바구니·가격 계산·구매는 SeedShopScreen / SeedBatchPurchase가 한다.
    /// </summary>
    public class MultiPurchasePanel : MonoBehaviour
    {
        /// <summary>목록 한 줄에 넣을 데이터.</summary>
        public struct Row
        {
            public SeedData seed;
            public int quantity;
            public int maxTarget;
        }

        [Header("목록")]
        [SerializeField] private RectTransform listContent;
        [SerializeField] private SelectedSeedPurchaseItem itemPrefab;
        [SerializeField] private ScrollRect scrollRect;

        [Header("표시")]
        [SerializeField] private TMP_Text selectedCountText;
        [Tooltip("{0}=선택한 씨앗 종류 수")]
        [SerializeField] private string selectedCountFormat = "선택한 씨앗 {0}종";
        [SerializeField] private TMP_Text totalPriceText;
        [Tooltip("{0}=전체 구매 가격")]
        [SerializeField] private string totalPriceFormat = "총 가격  {0} G";
        [SerializeField] private Color totalNormalColor = new Color(0.27f, 0.26f, 0.23f);
        [SerializeField] private Color totalShortColor = new Color(0.85f, 0.25f, 0.2f);
        [Tooltip("골드 부족 안내 (TMP_Text가 있는 오브젝트)")]
        [SerializeField] private TMP_Text goldShortText;
        [Tooltip("{0}=부족한 골드, {1}=보유 골드")]
        [SerializeField] private string goldShortFormat = "골드가 {0} G 부족해요 (보유 {1} G)";
        [Tooltip("잠김·판매 중지 등으로 살 수 없을 때 안내. {0}=씨앗 이름")]
        [SerializeField] private string unavailableFormat = "{0}은(는) 지금 살 수 없어요";

        [Header("구매 버튼")]
        [SerializeField] private Button purchaseButton;
        [SerializeField] private TMP_Text purchaseLabel;
        [SerializeField] private string purchaseText = "일괄 구매";
        [SerializeField] private string busyText = "구매 중…";
        [SerializeField] private string shortText = "골드 부족";
        [SerializeField] private string unavailableText = "구매 불가";
        [SerializeField] private Button clearButton;

        private readonly List<SelectedSeedPurchaseItem> items = new List<SelectedSeedPurchaseItem>();
        private bool initialized;
        private int lastCount;

        public event Action<string, int> QuantityChanged;
        public event Action<string> RemoveRequested;
        public event Action PurchaseRequested;
        public event Action ClearRequested;

        public bool IsOpen => gameObject.activeSelf;
        public bool Busy { get; private set; }
        public IReadOnlyList<SelectedSeedPurchaseItem> Items => items;
        public bool PurchaseInteractable => purchaseButton != null && purchaseButton.interactable;

        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            foreach (Transform child in listContent)
            {
                var item = child.GetComponent<SelectedSeedPurchaseItem>();
                if (item == null) continue;
                item.SetHandlers(OnQuantity, OnRemove);
                item.Clear();
                items.Add(item);
            }
        }

        public void Show()
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
            lastCount = 0;
        }

        /// <summary>목록·가격·버튼을 다시 그린다.</summary>
        public void Refresh(IReadOnlyList<Row> rows, CartCheck check, string blockedSeedName)
        {
            Initialize();
            while (items.Count < rows.Count)
            {
                var item = Instantiate(itemPrefab, listContent);
                item.SetHandlers(OnQuantity, OnRemove);
                items.Add(item);
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (i < rows.Count) items[i].Bind(rows[i].seed, rows[i].quantity, rows[i].maxTarget, !Busy);
                else items[i].Clear();
            }

            if (selectedCountText != null) selectedCountText.text = string.Format(selectedCountFormat, rows.Count);
            bool shortGold = check.block == BatchPurchaseResult.NotEnoughGold;
            if (totalPriceText != null)
            {
                totalPriceText.text = string.Format(totalPriceFormat, check.total.ToString("N0"));
                totalPriceText.color = shortGold ? totalShortColor : totalNormalColor;
            }

            string notice = null;
            if (shortGold) notice = string.Format(goldShortFormat, check.Shortage.ToString("N0"), check.gold.ToString("N0"));
            else if (!check.CanBuy && check.block != BatchPurchaseResult.Empty) notice = string.Format(unavailableFormat, blockedSeedName ?? "");
            if (goldShortText != null)
            {
                bool show = notice != null;
                if (goldShortText.gameObject.activeSelf != show) goldShortText.gameObject.SetActive(show);
                if (show) goldShortText.text = notice;
            }

            if (purchaseButton != null) purchaseButton.interactable = check.CanBuy && !Busy;
            if (purchaseLabel != null)
                purchaseLabel.text = Busy ? busyText : check.CanBuy ? purchaseText : shortGold ? shortText : unavailableText;
            if (clearButton != null) clearButton.interactable = !Busy;

            // 새 씨앗을 담으면 목록 맨 아래(방금 담은 줄)가 보이게
            if (rows.Count > lastCount && scrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                scrollRect.verticalNormalizedPosition = 0f;
            }
            lastCount = rows.Count;
        }

        public void SetBusy(bool busy)
        {
            Busy = busy;
            if (purchaseButton != null && busy) purchaseButton.interactable = false;
            if (purchaseLabel != null && busy) purchaseLabel.text = busyText;
        }

        private void OnQuantity(string id, int value) { if (!Busy) QuantityChanged?.Invoke(id, value); }
        private void OnRemove(string id) { if (!Busy) RemoveRequested?.Invoke(id); }

        // ---------- Button onClick (프리팹에서 연결) ----------
        public void OnClickPurchase()
        {
            if (Busy || purchaseButton == null || !purchaseButton.interactable) return;
            PurchaseRequested?.Invoke();
        }

        /// <summary>팝업의 X: 선택을 모두 해제한다.</summary>
        public void OnClickClear()
        {
            if (!Busy) ClearRequested?.Invoke();
        }
    }
}
