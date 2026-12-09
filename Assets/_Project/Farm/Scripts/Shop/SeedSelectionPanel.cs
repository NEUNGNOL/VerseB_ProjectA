using System;
using System.Collections.Generic;
using ProjectA.Data.Save;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 왼쪽 씨앗 선택창 (SeedSelectionPanel 프리팹): 제목 + 4×3 상품 카드 + 페이지 이동.
    /// - 카드는 SeedItemCard 프리팹 하나를 한 페이지 분량(12장)만 만들어 페이지마다 다시 채운다.
    ///   씨앗이 수백 개여도 카드 오브젝트는 12개뿐이다.
    /// - 씨앗 목록·페이지 수는 SeedDatabase에서 자동으로 계산한다.
    /// </summary>
    public class SeedSelectionPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform productGrid;
        [SerializeField] private FitGridCells gridFitter;
        [SerializeField] private SeedItemCard cardPrefab;
        [SerializeField] private Pagination pagination;
        [SerializeField] private SwipeArea swipeArea;
        [Tooltip("판매 중인 씨앗이 하나도 없을 때 표시")]
        [SerializeField] private GameObject emptyMessage;

        private readonly List<SeedItemCard> cards = new List<SeedItemCard>();
        private List<SeedData> seeds = new List<SeedData>();
        private SaveData data;
        private Func<string, bool> isSelected = _ => false;
        private bool initialized;

        /// <summary>카드를 눌렀을 때. 선택(담기/빼기)은 장바구니가 결정하고, 잠긴 씨앗은 여기서 걸러 보내지 않는다.</summary>
        public event Action<SeedData> SeedClicked;

        public int CurrentPage { get; private set; }
        public int PageCount => SeedShopRules.PageCount(seeds.Count, PerPage);
        public int PerPage => gridFitter != null ? gridFitter.PerPage : 12;
        public IReadOnlyList<SeedItemCard> Cards => cards;

        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            // 편집용 미리보기 카드는 지우고 한 페이지 분량만 새로 만든다.
            for (int i = productGrid.childCount - 1; i >= 0; i--)
            {
                var child = productGrid.GetChild(i);
                if (child.GetComponent<SeedItemCard>() != null) Destroy(child.gameObject);
            }
            for (int i = 0; i < PerPage; i++)
            {
                var card = Instantiate(cardPrefab, productGrid);
                card.SetClickHandler(OnCardClicked);
                card.Clear();
                cards.Add(card);
            }
            pagination.PreviousClicked += PreviousPage;
            pagination.NextClicked += NextPage;
            if (swipeArea != null)
            {
                swipeArea.SwipedLeft += NextPage;
                swipeArea.SwipedRight += PreviousPage;
            }
        }

        /// <summary>판매 목록을 새로 받는다 (씨앗 추가·삭제·노출 변경 반영). 현재 페이지가 없어졌으면 유효한 페이지로 옮긴다.</summary>
        public void SetSeeds(List<SeedData> shopSeeds, SaveData saveData)
        {
            seeds = shopSeeds ?? new List<SeedData>();
            data = saveData;
            ShowPage(SeedShopRules.ClampPage(CurrentPage, seeds.Count, PerPage));
        }

        /// <summary>골드·레벨이 바뀌었을 때 카드 상태(잠금·구매 가능)만 다시 그린다.</summary>
        public void RefreshStates(SaveData saveData)
        {
            data = saveData;
            ShowPage(CurrentPage);
        }

        public void ShowPage(int page)
        {
            CurrentPage = SeedShopRules.ClampPage(page, seeds.Count, PerPage);
            int start = CurrentPage * PerPage;
            int gold = data != null ? data.player.gold : 0;
            for (int i = 0; i < cards.Count; i++)
            {
                int index = start + i;
                if (index < seeds.Count)
                {
                    var seed = seeds[index];
                    bool locked = !SeedShopRules.IsUnlocked(seed, data);
                    cards[i].Bind(seed, locked, gold >= seed.Price, isSelected(seed.Id));
                }
                else cards[i].Clear();
            }
            pagination.Set(PageCount, CurrentPage);
            if (emptyMessage != null) emptyMessage.SetActive(seeds.Count == 0);
        }

        public void NextPage() => ShowPage(CurrentPage + 1);
        public void PreviousPage() => ShowPage(CurrentPage - 1);

        /// <summary>선택 상태를 어디서 읽을지 (씨앗 ID → 선택 여부). 상점은 장바구니를 넘긴다.</summary>
        public void SetSelectionSource(Func<string, bool> selected)
        {
            isSelected = selected ?? (_ => false);
            RefreshSelection();
        }

        /// <summary>선택 표시만 다시 그린다 (페이지·데이터는 그대로).</summary>
        public void RefreshSelection()
        {
            foreach (var c in cards)
                if (c.Seed != null) c.SetSelected(isSelected(c.Seed.Id));
        }

        private void OnCardClicked(SeedItemCard card)
        {
            if (card.Seed == null || card.Locked) return; // 잠긴 씨앗은 선택할 수 없다
            SeedClicked?.Invoke(card.Seed);
        }
    }
}
