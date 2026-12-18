using System.Collections;
using System.Collections.Generic;
using Gacha.Core;
using Gacha.Integration;
using Gacha.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PetManage
{
    /// <summary>
    /// 펫 관리 화면 (노션 '시스템 디자인 - 펫 관리').
    /// 진입: 로비 '펫 관리' 버튼, 가챠 '내 펫' · 결과 카드 '상세보기' (그 펫을 골라 둔 채로).
    /// 왼쪽 칸 목록(9칸 한 페이지, 좌우 화살표, 잠긴 칸은 1000코인으로 1칸씩 해금),
    /// 오른쪽 상세(일 성향 · 레벨 · 경험치 · 레벨업 · 숲으로 돌려보내기).
    /// 펫 배치(농장 · 주방)는 각 화면 담당이라 여기서는 배치 상태만 보여 준다.
    /// </summary>
    public class PetManageScreen : MonoBehaviour
    {
        [Header("데이터")]
        [SerializeField] private GachaDatabase database;

        [Header("화면 (빌더가 연결)")]
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text slotCountText;
        [SerializeField] private List<PetListCell> cells = new List<PetListCell>();
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text pageText;
        [SerializeField] private PetDetailPanel detail;
        [SerializeField] private GachaNoticePopup noticePopup;
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TMP_Text toastText;

        [Header("새 UI (펫 관리 그림)")]
        [SerializeField] private PetManageArt art = new PetManageArt();
        [Tooltip("목록 패널 제목 ('펫 관리' / '펫 도감')")]
        [SerializeField] private TMP_Text titleText;
        [Tooltip("다음 페이지가 잠겨 있을 때 오른쪽 화살표 위 자물쇠")]
        [SerializeField] private GameObject nextLock;

        private SaveServiceGachaStore store;
        private PetGrowthService growth;
        private PetReleaseService release;
        private string returnScene;
        private string selectedId;
        private int page;
        private Button catalogButton;
        private bool showingCatalog;
        private int ownedPage;
        private int catalogIndex;
        private readonly List<GachaPetData> species = new List<GachaPetData>();
        private readonly Dictionary<string, OwnedPet> highest = new Dictionary<string, OwnedPet>();
        private Coroutine toastRoutine;

        /// <summary>에디터 씬 빌더에서만 부른다. Canvas 아래 전체 화면을 만든다.</summary>
        public void Build(GachaDatabase db)
        {
            database = db;
            var root = (RectTransform)transform;

            var bg = gameObject.AddComponent<Image>();
            bg.sprite = GachaUi.GradientSprite;
            bg.color = GachaUi.GradientSprite != null ? Color.white : GachaUi.Background;

            // 상단: 뒤로 가기, 제목, 코인
            backButton = GachaUi.Button(root, "BackButton", "<", 56, Vector2.zero, new Vector2(110, 110),
                GachaUi.Panel, GachaUi.Ink);
            GachaUi.Anchor((RectTransform)backButton.transform, new Vector2(0, 1), new Vector2(40, -40));
            var title = GachaUi.Label(root, "Title", "펫 관리", 56, Vector2.zero, new Vector2(500, 90), GachaUi.Ink,
                TextAlignmentOptions.Left);
            GachaUi.Anchor(title.rectTransform, new Vector2(0, 1), new Vector2(180, -50));

            var goldPill = GachaUi.Box(root, "GoldPill", Vector2.zero, new Vector2(300, 90), GachaUi.Panel);
            GachaUi.AddShadow(goldPill);
            GachaUi.Anchor((RectTransform)goldPill.transform, new Vector2(1, 1), new Vector2(-40, -50));
            GachaUi.Box(goldPill.transform, "GoldIcon", new Vector2(-105, 0), new Vector2(48, 48),
                GachaUi.GradeColor(PetGrade.Mythic));
            goldText = GachaUi.Label(goldPill.transform, "GoldText", "0", 40, new Vector2(30, 0), new Vector2(200, 80),
                GachaUi.Ink, TextAlignmentOptions.Right);

            // 왼쪽: 칸 목록
            var listEdge = GachaUi.Box(root, "ListPanel", new Vector2(-410, -50), new Vector2(1000, 880), GachaUi.PanelEdge);
            GachaUi.AddShadow(listEdge, 10f);
            var list = GachaUi.Box(listEdge.transform, "Inner", Vector2.zero, new Vector2(984, 864), GachaUi.Panel);
            slotCountText = GachaUi.Label(list.transform, "SlotCount", "칸 0 / 0", 32, new Vector2(0, 392),
                new Vector2(900, 50), GachaUi.Ink);
            var grid = GachaUi.Rect(list.transform, "Cells", new Vector2(0, 0), new Vector2(910, 690));
            var step = PetListCell.Size + new Vector2(20, 18);
            for (int i = 0; i < PetSlotRules.SlotsPerPage; i++)
            {
                var cell = PetListCell.Build(grid, $"Cell{i + 1}");
                ((RectTransform)cell.transform).anchoredPosition =
                    new Vector2((i % 3 - 1) * step.x, (1 - i / 3) * step.y);
                cells.Add(cell);
            }
            prevButton = GachaUi.Button(list.transform, "PrevButton", "<", 40, new Vector2(-170, -392),
                new Vector2(100, 60), GachaUi.Panel, GachaUi.Ink);
            nextButton = GachaUi.Button(list.transform, "NextButton", ">", 40, new Vector2(170, -392),
                new Vector2(100, 60), GachaUi.Panel, GachaUi.Ink);
            pageText = GachaUi.Label(list.transform, "Page", "1 / 1", 30, new Vector2(0, -392), new Vector2(200, 60),
                GachaUi.SubInk);

            // 오른쪽: 상세
            detail = PetDetailPanel.Build(root, new Vector2(530, -50));

            // 토스트, 안내 팝업
            var toastBg = GachaUi.Box(root, "Toast", new Vector2(0, -440), new Vector2(760, 80),
                GachaUi.WithAlpha(GachaUi.Ink, 0.85f));
            toastBg.raycastTarget = false;
            toastRoot = toastBg.gameObject;
            toastText = GachaUi.Label(toastBg.transform, "ToastText", "", 34, Vector2.zero, new Vector2(740, 80),
                Color.white);
            toastRoot.SetActive(false);
            noticePopup = GachaNoticePopup.Build(root);
            toastRoot.transform.SetAsLastSibling();
        }

        private void Awake()
        {
            PetManageArt.Current = art;
            GachaUi.OnClick(backButton, OnClickBack);
            GachaUi.OnClick(prevButton, () => ShowPage(page - 1));
            GachaUi.OnClick(nextButton, () => ShowPage(page + 1));
        }

        private void Start()
        {
            PetScreenRoute.Consume(out returnScene, out var focusPetId, out var focusInstanceId);

            if (!GachaStoreFactory.TryOpen(out store))
            {
                noticePopup.Show("안내", "저장 데이터를 불러오지 못했어요.\n로비에서 다시 들어와 주세요.");
                Debug.LogWarning($"[PetManage] 세이브를 열지 못했어요: {GachaStoreFactory.LastError}");
                detail.ShowEmpty();
                return;
            }
            growth = new PetGrowthService(store);
            release = new PetReleaseService(store);
            if (database != null)
            {
                var ids = new HashSet<string>();
                foreach (var data in database.Pets)
                    if (data != null && !string.IsNullOrEmpty(data.Id) && ids.Add(data.Id))
                        species.Add(data);
            }
            if (species.Count > 0)
            {
                catalogButton = GachaUi.Button(transform, "Catalog", "펫 도감", 32, Vector2.zero,
                    new Vector2(220, 80), GachaUi.Banner, GachaUi.Ink);
                GachaUi.Anchor((RectTransform)catalogButton.transform, new Vector2(0, 1), new Vector2(430, -55));
                catalogButton.GetComponentInChildren<TMP_Text>().font = slotCountText.font;
                ((Image)catalogButton.targetGraphic).sprite = backButton.image.sprite;
                ((Image)catalogButton.targetGraphic).type = backButton.image.type;
                if (art != null && art.glassButton != null)
                {
                    // 새 UI: 뒤로 가기 옆 유리 알약 버튼
                    var img = (Image)catalogButton.targetGraphic;
                    img.sprite = art.glassButton;
                    img.type = Image.Type.Simple;
                    img.color = Color.white;
                    foreach (var sh in catalogButton.GetComponents<Shadow>()) sh.enabled = false;
                    var crt = (RectTransform)catalogButton.transform;
                    crt.pivot = new Vector2(0.5f, 0.5f);
                    crt.anchoredPosition = new Vector2(260, -76);
                    crt.sizeDelta = new Vector2(200, 70);
                    var label = catalogButton.GetComponentInChildren<TMP_Text>();
                    label.fontSize = 26;
                    label.fontStyle = FontStyles.Bold;
                    ((RectTransform)label.transform).sizeDelta = new Vector2(200, 60);
                }
                catalogButton.transform.SetSiblingIndex(noticePopup.transform.GetSiblingIndex());
                GachaUi.OnClick(catalogButton, ToggleCatalog);
            }

            // 상세보기로 왔으면 그 종류 중 가장 최근에 얻은 펫, 아니면 첫 펫을 고른다
            var pets = store.OwnedPets;
            int index = -1;
            if (!string.IsNullOrEmpty(focusInstanceId))
            {
                for (int i = 0; i < pets.Count; i++)
                    if (pets[i].InstanceId == focusInstanceId) { index = i; break; }
            }
            else if (!string.IsNullOrEmpty(focusPetId))
                for (int i = pets.Count - 1; i >= 0 && index < 0; i--)
                    if (pets[i].PetId == focusPetId) index = i;
            if (index < 0 && pets.Count > 0) index = 0;
            selectedId = index >= 0 ? pets[index].InstanceId : null;
            page = index >= 0 ? index / PetSlotRules.SlotsPerPage : 0;
            Refresh();
        }

        /// <summary>세이브를 다시 읽어 목록 · 상세 · 코인을 그린다 (개발 메뉴도 부른다).</summary>
        public void Refresh()
        {
            if (store == null) return;
            goldText.text = store.Gold.ToString("N0");
            var pets = store.OwnedPets;
            if (showingCatalog)
            {
                highest.Clear();
                foreach (var pet in pets)
                {
                    if (string.IsNullOrEmpty(pet.PetId) || database.Get(pet.PetId) == null) continue;
                    if (!highest.TryGetValue(pet.PetId, out var best) || pet.Level > best.Level ||
                        (pet.Level == best.Level && pet.Exp > best.Exp))
                        highest[pet.PetId] = pet;
                }
                if (titleText != null) titleText.text = "펫 도감";
                slotCountText.text = titleText != null
                    ? $"{highest.Count} / {species.Count}종"
                    : $"펫 도감   ·   현재 보유 {highest.Count} / {species.Count}종";
                ShowPage(page);
                return;
            }
            if (titleText != null) titleText.text = "펫 관리";
            slotCountText.text = titleText != null ? $"{pets.Count} / {store.PetSlots}" : $"칸 {pets.Count} / {store.PetSlots}";
            ShowPage(page);
            ShowDetail();
        }

        private void ShowPage(int newPage)
        {
            if (store == null) return;
            if (showingCatalog)
            {
                ShowCatalogPage(newPage);
                return;
            }
            var pets = store.OwnedPets;
            int slots = store.PetSlots;
            // 열린 칸 + 다음에 열 수 있는 1칸까지 보여 준다 (최대 칸 수까지)
            int visible = Mathf.Max(pets.Count, Mathf.Min(PetSlotRules.MaxSlots, slots + 1));
            int pageCount = Mathf.Max(1, (visible + PetSlotRules.SlotsPerPage - 1) / PetSlotRules.SlotsPerPage);
            page = Mathf.Clamp(newPage, 0, pageCount - 1);

            pageText.text = $"{page + 1} / {pageCount}";
            prevButton.interactable = page > 0;
            nextButton.interactable = page < pageCount - 1;
            // 다음 페이지 첫 칸이 아직 잠긴 칸이면 오른쪽 화살표에 자물쇠
            if (nextLock != null)
                nextLock.SetActive(page < pageCount - 1 && (page + 1) * PetSlotRules.SlotsPerPage >= slots);

            for (int i = 0; i < cells.Count; i++)
            {
                int index = page * PetSlotRules.SlotsPerPage + i;
                var cell = cells[i];
                if (index < pets.Count)
                {
                    var pet = pets[index];
                    cell.BindPet(pet, database != null ? database.Get(pet.PetId) : null,
                        pet.InstanceId == selectedId, () => Select(pet.InstanceId));
                }
                else if (index < slots) cell.BindEmpty();
                else if (index == slots && slots < PetSlotRules.MaxSlots)
                    cell.BindUnlockable(PetSlotRules.UnlockCost, AskUnlock);
                else if (index < PetSlotRules.MaxSlots) cell.BindLocked();
                else cell.Hide();
            }
        }

        private void ToggleCatalog()
        {
            showingCatalog = !showingCatalog;
            GachaUi.SetButtonText(catalogButton, showingCatalog ? "내 펫" : "펫 도감");
            if (showingCatalog)
            {
                ownedPage = page;
                catalogIndex = release.TryFind(selectedId, out var pet)
                    ? Mathf.Max(0, species.FindIndex(d => d.Id == pet.PetId)) : 0;
                page = catalogIndex / cells.Count;
            }
            else page = ownedPage;
            Refresh();
        }

        private void ShowCatalogPage(int requestedPage)
        {
            int last = (species.Count - 1) / cells.Count;
            page = Mathf.Clamp(requestedPage, 0, last);
            if (catalogIndex / cells.Count != page) catalogIndex = page * cells.Count;
            pageText.text = $"{page + 1} / {last + 1}";
            prevButton.interactable = page > 0;
            nextButton.interactable = page < last;
            if (nextLock != null) nextLock.SetActive(false);
            for (int i = 0; i < cells.Count; i++)
            {
                int index = page * cells.Count + i;
                if (index >= species.Count) { cells[i].Hide(); continue; }
                var data = species[index];
                highest.TryGetValue(data.Id, out var pet);
                cells[i].BindPet(pet, data, index == catalogIndex,
                    () => { catalogIndex = index; ShowCatalogPage(page); }, true);
            }
            var selected = species[catalogIndex];
            highest.TryGetValue(selected.Id, out var best);
            detail.Bind(best, selected, null, null, true);
        }

        private void Select(string instanceId)
        {
            selectedId = instanceId;
            ShowPage(page);
            ShowDetail();
        }

        private void ShowDetail()
        {
            if (release == null || !release.TryFind(selectedId, out var pet))
            {
                detail.ShowEmpty();
                return;
            }
            detail.Bind(pet, database != null ? database.Get(pet.PetId) : null,
                () => OnClickLevelUp(pet), () => AskRelease(pet));
        }

        private void OnClickLevelUp(OwnedPet pet)
        {
            switch (growth.LevelUp(pet.InstanceId))
            {
                case LevelUpFail.None:
                    Refresh();
                    ShowToast($"{NameOf(pet)}의 레벨이 올랐어요 · Lv.{pet.Level + 1}");
                    return;
                case LevelUpFail.SaveFailed:
                    noticePopup.Show("저장하지 못했어요", "레벨은 그대로예요.\n잠시 뒤 다시 시도해 주세요.");
                    return;
                default:
                    Refresh();
                    return;
            }
        }

        private void AskRelease(OwnedPet pet)
        {
            string name = NameOf(pet);
            switch (release.Check(pet.InstanceId))
            {
                case ReleaseFail.None:
                    var data = database != null ? database.Get(pet.PetId) : null;
                    noticePopup.Show("숲으로 돌려보낼까요?",
                        $"{name}{PetText.Josa(name, "이", "가")} 숲으로 돌아가고 칸이 비워져요.\n" +
                        "<size=80%><color=#9A8578>돌려보낸 펫은 되찾을 수 없어요.</color></size>",
                        "돌려보내기", () =>
                        {
                            noticePopup.Close();
                            DoRelease(pet, name);
                        }, "취소", data != null ? data.Icon : null, true);
                    return;
                case ReleaseFail.Working:
                    noticePopup.Show("안내", $"{name}{PetText.Josa(name, "은", "는")} 지금 일하는 중이에요.\n배치를 먼저 빼 주세요.");
                    return;
                default:
                    Refresh();
                    return;
            }
        }

        private void DoRelease(OwnedPet pet, string name)
        {
            var pets = store.OwnedPets;
            int index = -1;
            for (int i = 0; i < pets.Count; i++) if (pets[i].InstanceId == pet.InstanceId) index = i;

            var fail = release.Release(pet.InstanceId);
            if (fail == ReleaseFail.SaveFailed)
            {
                noticePopup.Show("저장하지 못했어요", "펫은 그대로예요.\n잠시 뒤 다시 시도해 주세요.");
                return;
            }
            if (fail == ReleaseFail.None)
            {
                // 같은 자리의 다음 펫(없으면 앞 펫)을 고른다
                pets = store.OwnedPets;
                int next = Mathf.Min(index, pets.Count - 1);
                selectedId = next >= 0 ? pets[next].InstanceId : null;
                ShowToast($"{name}{PetText.Josa(name, "이", "가")} 숲으로 돌아갔어요");
            }
            Refresh();
        }

        private void AskUnlock()
        {
            switch (growth.CheckUnlock())
            {
                case UnlockFail.None:
                    noticePopup.Show("펫 슬롯 해금",
                        "펫 관리 칸 1칸을 열까요?\n" +
                        $"<size=85%><b>{PetSlotRules.UnlockCost:N0}코인 사용</b>  <color=#9A8578>(지금 {store.Gold:N0})</color></size>",
                        "해금", () =>
                        {
                            noticePopup.Close();
                            DoUnlock();
                        }, "취소", art != null ? art.lockBig : null);
                    return;
                case UnlockFail.NotEnoughGold:
                    noticePopup.Show("코인이 부족해요",
                        $"칸을 열려면 {PetSlotRules.UnlockCost:N0}코인이 필요해요.\n지금 코인 {store.Gold:N0}");
                    return;
                case UnlockFail.MaxSlots:
                    noticePopup.Show("안내", "더 열 수 있는 칸이 없어요.");
                    return;
                default:
                    noticePopup.Show("안내", "지금은 칸을 열 수 없어요.");
                    return;
            }
        }

        private void DoUnlock()
        {
            var fail = growth.UnlockSlot();
            if (fail == UnlockFail.None) ShowToast("칸을 1칸 열었어요");
            else if (fail == UnlockFail.SaveFailed)
                noticePopup.Show("저장하지 못했어요", "코인과 칸은 그대로예요.\n잠시 뒤 다시 시도해 주세요.");
            Refresh();
        }

        private void OnClickBack()
        {
            if (showingCatalog) ToggleCatalog();
            else PetScreenRoute.Back(returnScene);
        }

        private string NameOf(OwnedPet pet)
        {
            var data = database != null ? database.Get(pet.PetId) : null;
            return data != null && !string.IsNullOrEmpty(data.DisplayName) ? data.DisplayName : pet.PetId;
        }

        private void ShowToast(string message)
        {
            if (toastRoot == null || toastText == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        private IEnumerator ToastRoutine(string message)
        {
            toastText.text = message;
            toastRoot.SetActive(true);
            toastRoot.transform.SetAsLastSibling();
            yield return new WaitForSeconds(1.6f);
            toastRoot.SetActive(false);
            toastRoutine = null;
        }
    }
}
