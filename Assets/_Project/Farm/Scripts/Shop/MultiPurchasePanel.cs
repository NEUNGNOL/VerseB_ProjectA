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
    /// - 높이 자동 조절: 선택한 씨앗 수만큼 위로 늘고 줄어든다 (Anchor·Pivot 오른쪽 아래, 너비 고정).
    ///   루트의 VerticalLayoutGroup + ContentSizeFitter가 Header · SelectedSeedList · Footer의 Preferred Height를 더해 높이를 정하고,
    ///   SelectedSeedList의 LayoutElement 높이만 이 스크립트가 "목록 줄 수가 바뀔 때" 정한다 (매 프레임 계산하지 않음).
    ///   최대 높이 / 최대 표시 줄 수를 넘으면 목록 영역만 스크롤되고, 총 가격·구매 버튼은 항상 아래에 고정된다.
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
        [Tooltip("목록 영역(SelectedSeedList)의 LayoutElement. Preferred Height를 스크립트가 정한다")]
        [SerializeField] private LayoutElement listLayout;
        [Tooltip("목록 안쪽 여백 (Viewport가 목록 영역보다 작은 만큼: 위+아래)")]
        [SerializeField] private float listInsetVertical = 16f;

        [Header("높이 제한")]
        [Tooltip("팝업 전체 최대 높이 (1920×1080 기준). 넘으면 목록만 스크롤")]
        [Min(100f)] [SerializeField] private float maxPanelHeight = 700f;
        [Tooltip("스크롤 없이 보여 줄 최대 줄 수")]
        [Min(1)] [SerializeField] private int maxVisibleRows = 3;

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
        [Tooltip("{0}=부족한 골드, {1}=보유 골드 (총 가격 줄 오른쪽에 표시되어 팝업 높이는 바뀌지 않음)")]
        [SerializeField] private string goldShortFormat = "{0} G 부족";
        [Tooltip("잠김·판매 중지 등으로 살 수 없을 때 안내. {0}=씨앗 이름")]
        [SerializeField] private string unavailableFormat = "{0} 구매 불가";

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
        private int sizedCount = -1;

        public event Action<string, int> QuantityChanged;
        public event Action<string> RemoveRequested;
        public event Action PurchaseRequested;
        public event Action ClearRequested;

        public bool IsOpen => gameObject.activeSelf;
        public bool Busy { get; private set; }
        public IReadOnlyList<SelectedSeedPurchaseItem> Items => items;
        public bool PurchaseInteractable => purchaseButton != null && purchaseButton.interactable;
        /// <summary>목록 내용이 목록 영역보다 길어 스크롤 중인지</summary>
        public bool IsScrolling { get; private set; }
        public float MaxPanelHeight { get => maxPanelHeight; set { maxPanelHeight = value; sizedCount = -1; } }
        public int MaxVisibleRows { get => maxVisibleRows; set { maxVisibleRows = Mathf.Max(1, value); sizedCount = -1; } }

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
            sizedCount = -1;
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

            // 줄 수가 바뀔 때만 높이를 다시 정한다 (수량만 바뀌면 크기 그대로)
            if (rows.Count != sizedCount) UpdateHeight(rows.Count);

            // 새 씨앗을 담으면 목록 맨 아래(방금 담은 줄)가 보이게
            if (rows.Count > lastCount && scrollRect != null && IsScrolling)
                scrollRect.verticalNormalizedPosition = 0f;
            lastCount = rows.Count;
        }

        /// <summary>
        /// 목록 높이 = min(목록 내용 Preferred Height, 최대 줄 수 높이, 최대 팝업 높이 − 나머지 영역).
        /// 목록 영역의 LayoutElement에만 넣고, 팝업 전체 높이는 루트 ContentSizeFitter가 정한다.
        /// </summary>
        private void UpdateHeight(int count)
        {
            sizedCount = count;
            if (listLayout == null || listContent == null) return;
            var root = (RectTransform)transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(listContent);
            float content = LayoutUtility.GetPreferredHeight(listContent);

            // 최대 줄 수 높이 (줄 높이는 첫 줄 기준)
            float rowCap = float.MaxValue;
            var vlg = listContent.GetComponent<VerticalLayoutGroup>();
            if (count > 0 && items.Count > 0)
            {
                float rowH = LayoutUtility.GetPreferredHeight((RectTransform)items[0].transform);
                float spacing = vlg != null ? vlg.spacing : 0f, pad = vlg != null ? vlg.padding.vertical : 0f;
                rowCap = pad + maxVisibleRows * rowH + (maxVisibleRows - 1) * spacing;
            }

            // 목록을 뺀 나머지(머리·발·여백) 높이
            float others = 0f;
            var rootVlg = GetComponent<VerticalLayoutGroup>();
            if (rootVlg != null)
            {
                int shown = 0;
                foreach (RectTransform child in root)
                {
                    if (!child.gameObject.activeSelf || child == listLayout.transform) continue;
                    var ignore = child.GetComponent<LayoutElement>();
                    if (ignore != null && ignore.ignoreLayout) continue;
                    others += LayoutUtility.GetPreferredHeight(child);
                    shown++;
                }
                others += rootVlg.padding.vertical + rootVlg.spacing * shown; // 목록 포함 (shown+1)개 사이 간격 = shown
            }
            float byPanel = maxPanelHeight - others - listInsetVertical;

            float visible = Mathf.Max(0f, Mathf.Min(content, rowCap, byPanel));
            IsScrolling = content > visible + 0.5f;
            listLayout.preferredHeight = visible + listInsetVertical;
            listLayout.minHeight = listLayout.preferredHeight;
            if (scrollRect != null)
            {
                scrollRect.vertical = IsScrolling;
                if (!IsScrolling) scrollRect.verticalNormalizedPosition = 1f;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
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
