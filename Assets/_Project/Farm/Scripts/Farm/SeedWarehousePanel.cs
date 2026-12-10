using System.Collections.Generic;
using ProjectA.Data.Save;
using TMPro;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 씨앗 창고 팝업 (SeedWarehousePanel 프리팹). 보유한 씨앗만 4×3 페이지로 보여 준다.
    /// - 열 때마다 최신 Save 데이터를 읽는다 (상점에서 산 씨앗이 바로 반영).
    /// - 슬롯은 한 페이지 분량(PerPage)만 두고 페이지마다 다시 채운다. 씨앗 종류가 늘면 페이지가 자동으로 늘어난다.
    /// - 슬롯 디자인은 SeedWarehouseItem 프리팹에서 바꾼다. 이 스크립트는 위치·크기·이미지를 바꾸지 않는다.
    /// </summary>
    public class SeedWarehousePanel : MonoBehaviour
    {
        [Header("목록")]
        [Tooltip("슬롯이 들어가는 곳 (GridLayoutGroup + FitGridCells)")]
        [SerializeField] private RectTransform seedGrid;
        [Tooltip("슬롯 원본 프리팹. SeedGrid 안에 이미 있는 슬롯을 먼저 쓰고, 모자라면 이걸로 만든다")]
        [SerializeField] private SeedWarehouseItem itemPrefab;
        [Tooltip("4×3 배치 계산 (한 페이지 수 = 가로 × 세로)")]
        [SerializeField] private FitGridCells gridFitter;
        [Tooltip("씨앗이 하나도 없을 때 표시")]
        [SerializeField] private GameObject emptyInventoryText;
        [SerializeField] private string emptyMessage = "보유 중인 씨앗이 없습니다.";
        [Tooltip("씨앗이 없을 때 빈 슬롯도 숨길지")]
        [SerializeField] private bool hideSlotsWhenEmpty = true;

        [Header("페이지")]
        [SerializeField] private Pagination pagination;
        [Tooltip("좌우 스와이프 (모바일)")]
        [SerializeField] private SwipeArea swipeArea;

        private readonly List<SeedWarehouseItem> slots = new List<SeedWarehouseItem>();
        private List<OwnedSeed> owned = new List<OwnedSeed>();
        private bool initialized;

        public bool IsOpen => gameObject.activeSelf;
        public int CurrentPage { get; private set; }
        public int PageCount => SeedShopRules.PageCount(owned.Count, PerPage);
        public int PerPage => gridFitter != null ? gridFitter.PerPage : 12;
        public IReadOnlyList<OwnedSeed> Owned => owned;
        public IReadOnlyList<SeedWarehouseItem> Slots => slots;

        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            // 프리팹에 미리 놓아 둔 슬롯을 먼저 쓴다 (에디터에서 본 모습 그대로).
            foreach (Transform child in seedGrid)
            {
                var item = child.GetComponent<SeedWarehouseItem>();
                if (item != null && slots.Count < PerPage) slots.Add(item);
                else if (item != null) child.gameObject.SetActive(false);
            }
            while (slots.Count < PerPage)
            {
                var item = Instantiate(itemPrefab, seedGrid);
                item.name = "SeedWarehouseItem_" + slots.Count;
                slots.Add(item);
            }
            if (pagination != null)
            {
                pagination.PreviousClicked += PreviousPage;
                pagination.NextClicked += NextPage;
            }
            if (swipeArea != null)
            {
                swipeArea.SwipedLeft += NextPage;
                swipeArea.SwipedRight += PreviousPage;
            }
            var text = emptyInventoryText != null ? emptyInventoryText.GetComponent<TMP_Text>() : null;
            if (text != null && !string.IsNullOrEmpty(emptyMessage)) text.text = emptyMessage;
        }

        /// <summary>창고를 열고 최신 데이터로 채운다. 첫 페이지부터 보여 준다.</summary>
        public void Open(SaveData data, SeedDatabase database)
        {
            Initialize();
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            transform.SetAsLastSibling();
            CurrentPage = 0;
            Refresh(data, database);
        }

        public void Close()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        /// <summary>Inspector onClick 연결용.</summary>
        public void OnClickClose() => Close();

        /// <summary>데이터가 바뀌었을 때 (열린 채로). 현재 페이지가 없어지면 마지막 페이지로 옮긴다.</summary>
        public void Refresh(SaveData data, SeedDatabase database)
        {
            Initialize();
            owned = SeedInventory.Collect(data, database);
            CurrentPage = SeedShopRules.ClampPage(CurrentPage, owned.Count, PerPage);
            ShowPage(CurrentPage);
        }

        public void NextPage() => ShowPage(CurrentPage + 1);
        public void PreviousPage() => ShowPage(CurrentPage - 1);

        public void ShowPage(int page)
        {
            CurrentPage = SeedShopRules.ClampPage(page, owned.Count, PerPage);
            bool empty = owned.Count == 0;
            int start = CurrentPage * PerPage;
            for (int i = 0; i < slots.Count; i++)
            {
                int index = start + i;
                if (empty && hideSlotsWhenEmpty) { if (slots[i].gameObject.activeSelf) slots[i].gameObject.SetActive(false); }
                else if (index < owned.Count) slots[i].Bind(owned[index]);
                else slots[i].SetEmpty();
            }
            if (emptyInventoryText != null && emptyInventoryText.activeSelf != empty) emptyInventoryText.SetActive(empty);
            if (pagination != null) pagination.Set(PageCount, CurrentPage);
        }
    }
}
