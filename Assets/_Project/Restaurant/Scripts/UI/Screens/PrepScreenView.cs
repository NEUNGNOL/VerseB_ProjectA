using System;
using System.Collections.Generic;
using Farm.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>주방 펫 칸 (노션 1-6): 재료 트레이 2–3, 조리 도구(프라이팬) 1.</summary>
    public enum KitchenSlotKind
    {
        Tray, // 재료 트레이: 펫이 있으면 비었을 때 창고에서 자동 보충
        Pan   // 프라이팬: 펫이 있으면 굽기·볶기 가속
    }

    /// <summary>
    /// 0. 영업 전 · 주방 펫 배치 (스케치 v7).
    /// 펫 카드를 탭해서 고르고 → 오른쪽 칸을 탭하면 배치. 배치된 칸을 다시 탭하면 해제.
    /// 펫 목록: 게임 세이브가 있으면 실행 중에 SetPets로 보유 펫(가챠 펫)을 넣는다 (Farm.Integration.GamePetRoster).
    /// 세이브가 없으면(레스토랑 씬만 바로 플레이) 씬에 저장된 임시 목록을 쓴다.
    /// 카드가 8장이라 펫이 더 많으면 페이지를 넘긴다.
    /// 정렬: 칸(재료 트레이 / 프라이팬·웍)을 누르면 그 칸 기준 노션 4-1 배치 궁합 좋은 순으로 목록이 바뀐다.
    /// 정렬 버튼은 기준을 보여 주고, 누르면 기본 순 → 프라이팬/웍 → 재료 트레이 순으로 바뀐다.
    /// </summary>
    public class PrepScreenView : MonoBehaviour
    {
        [Serializable]
        public class PetInfo
        {
            public string instanceId; // 게임 세이브 펫 고유 번호 (임시 목록은 비어 있음)
            public string displayName;
            public Element element;
            public int affinityLevel;
            public int cookingAccuracy;
            public int refillAccuracy = 100;
            public int cookingSpeedPercent;

            public string Preview()
            {
                string fire = element == Element.Fire ? " · 불 가속" : "";
                string speed = cookingSpeedPercent > 0 ? $" · 속도 +{cookingSpeedPercent}%" : "";
                return $"자동 보충 {refillAccuracy}% · 조리 보정 {cookingAccuracy}%{fire}{speed}";
            }
            public int level;         // 펫 레벨 (0이면 교감 레벨을 보여 준다)
            public Sprite icon;       // 펫 그림 (없으면 속성 그림)
            public bool atFarm; // 농장 배치 중 = 회색, 선택 불가
            public bool locked; // 아직 없는 펫 = "?"
        }

        [Serializable]
        private class PetCard
        {
            public Button button;
            public Image frame;
            public TMP_Text initial;
            public TMP_Text level;
            public Image elementDot;
            public Image orderBadge;
            public TMP_Text orderText;
            public GameObject farmTag;
        }

        [Serializable]
        private class KitchenSlot
        {
            public KitchenSlotKind kind;
            public bool locked;
            public Button button;
            public Image circle;
            public TMP_Text label;
            public Image heart;
        }

        [SerializeField] private List<PetInfo> pets = new List<PetInfo>();
        [SerializeField] private List<PetCard> cards = new List<PetCard>();
        [SerializeField] private List<KitchenSlot> slots = new List<KitchenSlot>();
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private Button startButton;

        public event Action StartPressed;
        /// <summary>펫을 칸에 넣거나 뺄 때 (주방 배치 저장용).</summary>
        public event Action PlacementChanged;

        private int selectedPet = -1;
        private readonly int[] slotPet = { -1, -1, -1, -1, -1, -1, -1, -1 }; // 칸별 배치된 펫 인덱스, -1 = 비어 있음
        private readonly int[] slotOrder = new int[8];
        private int placeCounter;
        private int page;
        private Button prevPageButton;
        private Button nextPageButton;
        private TMP_Text pageText;
        private Button sortButton;
        private KitchenSlotKind? sortKind; // null = 기본 순
        private readonly List<int> viewOrder = new List<int>(); // 화면 순서 → pets 인덱스 (배치·선택은 pets 인덱스 그대로)

        private int PageSize => Mathf.Max(1, cards.Count);
        private int PageCount => Mathf.Max(1, (pets.Count + PageSize - 1) / PageSize);

        // ---------- 에디터 빌드 ----------

        public void Build(List<PetInfo> petList)
        {
            pets = new List<PetInfo>(petList);
            var bg = gameObject.AddComponent<Image>();
            bg.color = UiTheme.Panel;

            // 왼쪽: 펫 카드 4×2
            for (int i = 0; i < 8; i++)
            {
                int col = i % 4, row = i / 4;
                var pos = new Vector2(-820 + col * 190, 270 - row * 220);
                cards.Add(BuildCard(i, pos));
            }
            UiFactory.CreateButton(transform, "SortButton", "정렬: 궁합 좋은 순", new Vector2(-660, -150),
                new Vector2(320, 60), UiTheme.Panel, UiTheme.Text, 22, false, true);

            // 구분선
            UiFactory.Box(transform, "Divider", new Vector2(-60, 60), new Vector2(3, 760), UiTheme.Grey, false);

            // 오른쪽: 주방 칸
            hintText = UiFactory.Tag(transform, "Hint", "왼쪽 목록에서 배치할 펫을 선택하세요", new Vector2(240, 380), 440);

            UiFactory.Label(transform, "Step1Title", "STEP 1  재료 트레이", 26, new Vector2(140, 320),
                new Vector2(400, 40), UiTheme.Text, TextAlignmentOptions.Left);
            for (int i = 0; i < 3; i++)
            {
                slots.Add(BuildSlot($"Tray{i + 1}", KitchenSlotKind.Tray, new Vector2(-10 + i * 150, 230), locked: i == 2));
            }

            UiFactory.Label(transform, "Step2Title", "STEP 2  프라이팬/웍", 26, new Vector2(140, 100),
                new Vector2(400, 40), UiTheme.Text, TextAlignmentOptions.Left);
            slots.Add(BuildSlot("Pan", KitchenSlotKind.Pan, new Vector2(-10, 10), false));

            startButton = UiFactory.CreateButton(transform, "StartButton", "영업 시작", new Vector2(640, -340),
                new Vector2(300, 90), UiTheme.Green, UiTheme.TextLight, 34);
        }

        private PetCard BuildCard(int index, Vector2 pos)
        {
            var frame = UiFactory.Box(transform, $"PetCard{index + 1}", pos, new Vector2(170, 200), UiTheme.Panel, true, true);
            var card = new PetCard
            {
                frame = frame,
                button = frame.gameObject.AddComponent<Button>()
            };
            card.button.targetGraphic = frame;
            var face = UiFactory.Circle(frame.transform, "Face", new Vector2(0, 20), 100, UiTheme.Cream, true);
            card.initial = UiFactory.Label(face.transform, "Initial", "?", 40, Vector2.zero, new Vector2(100, 100), UiTheme.Text);
            card.elementDot = UiFactory.Circle(frame.transform, "Element", new Vector2(60, 75), 28, UiTheme.Grey);
            var lvBg = UiFactory.Box(frame.transform, "LevelBg", new Vector2(0, -65), new Vector2(130, 34), UiTheme.Header);
            card.level = UiFactory.Label(lvBg.transform, "Level", "교감 Lv.1", 18, Vector2.zero, new Vector2(130, 34), UiTheme.TextLight);
            card.orderBadge = UiFactory.Circle(frame.transform, "OrderBadge", new Vector2(-10, 100), 36, UiTheme.Panel, true);
            card.orderText = UiFactory.Label(card.orderBadge.transform, "Order", "1", 20, Vector2.zero, new Vector2(36, 36), UiTheme.Text);
            var farm = UiFactory.Box(frame.transform, "FarmTag", new Vector2(0, -25), new Vector2(130, 30), UiTheme.Green);
            UiFactory.Label(farm.transform, "Text", "농장 배치 중", 16, Vector2.zero, new Vector2(130, 30), UiTheme.TextLight);
            card.farmTag = farm.gameObject;
            return card;
        }

        private KitchenSlot BuildSlot(string name, KitchenSlotKind kind, Vector2 pos, bool locked)
        {
            var button = UiFactory.CreateButton(transform, name, locked ? "잠김" : "+", pos, new Vector2(120, 120),
                locked ? UiTheme.Locked : UiTheme.Panel, locked ? UiTheme.Grey : UiTheme.Text, locked ? 24 : 40, true, true);
            var heart = UiFactory.Box(button.transform, "Heart", new Vector2(0, -66), new Vector2(60, 22), UiTheme.Pink);
            UiFactory.Label(heart.transform, "Text", "♥", 16, Vector2.zero, new Vector2(60, 22), UiTheme.TextLight);
            return new KitchenSlot
            {
                kind = kind,
                locked = locked,
                button = button,
                circle = (Image)button.targetGraphic,
                label = button.GetComponentInChildren<TMP_Text>(),
                heart = heart
            };
        }

        // ---------- 런타임 ----------

        private void Awake()
        {
            UiFactory.HideByName(transform, "TrayNote", "PanNote");
            var step2 = transform.Find("Step2Title");
            var step2Text = step2 != null ? step2.GetComponent<TMP_Text>() : null;
            if (step2Text != null) step2Text.text = "STEP 2  " + KindName(KitchenSlotKind.Pan);
            hintText.fontSizeMin = 13;
            hintText.fontSizeMax = 18;
            hintText.enableAutoSizing = true;
            UiFactory.SetIcon(transform, "PanArt", null, new Vector2(150, 10), 130); // STEP 2 프라이팬 칸 옆 그림은 보이지 않게 (예전 씬에 남은 것도 숨김)
            for (int i = 0; i < cards.Count; i++)
            {
                int captured = i;
                cards[i].button.onClick.AddListener(() => SelectPet(PetIndexAt(page * PageSize + captured)));
            }
            BuildPageButtons();
            var sortT = transform.Find("SortButton");
            sortButton = sortT != null ? sortT.GetComponent<Button>() : null;
            if (sortButton != null)
            {
                var sortLabel = sortButton.GetComponentInChildren<TMP_Text>();
                if (sortLabel != null)
                {
                    sortLabel.enableAutoSizing = true; // "정렬: 재료 트레이 궁합 순"이 버튼 폭을 넘지 않게
                    sortLabel.fontSizeMin = 14;
                    sortLabel.fontSizeMax = 22;
                }
                sortButton.onClick.AddListener(() =>
                {
                    sortKind = sortKind == null ? KitchenSlotKind.Pan
                        : sortKind == KitchenSlotKind.Pan ? KitchenSlotKind.Tray : (KitchenSlotKind?)null;
                    page = 0;
                    Refresh();
                });
            }
            for (int i = 0; i < slots.Count; i++)
            {
                int captured = i;
                slots[i].button.onClick.AddListener(() => TapSlot(captured));
            }
            startButton.onClick.AddListener(() => StartPressed?.Invoke());
        }

        public void Show()
        {
            gameObject.SetActive(true);
            hintText.text = "펫을 선택하면 주방 효과를 볼 수 있어요";
            selectedPet = -1;
            Refresh();
        }

        /// <summary>해당 종류의 index번째 칸(잠긴 칸 포함)에 있는 펫 이름. 없으면 null.</summary>
        public string PetAt(KitchenSlotKind kind, int index = 0) => PetInfoAt(kind, index)?.displayName;

        /// <summary>해당 종류의 index번째 칸(잠긴 칸 포함)에 있는 펫. 없으면 null.</summary>
        public PetInfo PetInfoAt(KitchenSlotKind kind, int index = 0)
        {
            int n = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].kind != kind) continue;
                if (n++ == index) return slotPet[i] >= 0 ? pets[slotPet[i]] : null;
            }
            return null;
        }

        /// <summary>주방에 배치된 펫의 고유 번호 (게임 세이브 펫만).</summary>
        public List<string> PlacedInstanceIds()
        {
            var list = new List<string>();
            for (int i = 0; i < slots.Count; i++)
            {
                if (slotPet[i] >= 0 && !string.IsNullOrEmpty(pets[slotPet[i]].instanceId)) list.Add(pets[slotPet[i]].instanceId);
            }
            return list;
        }

        /// <summary>
        /// 실행 중에 펫 목록을 바꾼다 (게임 세이브의 보유 펫). 배치는 비우므로, 저장된 배치는 이 다음에 ApplyPlacements로 넣는다.
        /// </summary>
        public void SetPets(List<PetInfo> petList)
        {
            pets = new List<PetInfo>(petList ?? new List<PetInfo>());
            for (int i = 0; i < slotPet.Length; i++) slotPet[i] = -1;
            placeCounter = 0;
            selectedPet = -1;
            page = 0;
            Refresh();
        }

        /// <summary>저장용: 지금 배치 (칸 번호 + 펫 이름).</summary>
        public List<Farm.Save.PetPlacement> GetPlacements()
        {
            var list = new List<Farm.Save.PetPlacement>();
            for (int i = 0; i < slots.Count; i++)
            {
                if (slotPet[i] >= 0)
                    list.Add(new Farm.Save.PetPlacement(i, pets[slotPet[i]].displayName) { petInstanceId = pets[slotPet[i]].instanceId ?? "" });
            }
            return list;
        }

        /// <summary>불러오기용: 저장된 배치를 적용한다. 없는 펫·잠긴 칸·농장 배치 중인 펫은 건너뛴다.</summary>
        public void ApplyPlacements(IEnumerable<Farm.Save.PetPlacement> placements)
        {
            for (int i = 0; i < slotPet.Length; i++) slotPet[i] = -1;
            placeCounter = 0;
            if (placements != null)
            {
                foreach (var p in placements)
                {
                    if (p == null || p.slotIndex < 0 || p.slotIndex >= slots.Count || slots[p.slotIndex].locked) continue;
                    // 고유 번호로 찾고, 예전 저장(이름만 있음)이면 이름으로 찾는다
                    int pet = !string.IsNullOrEmpty(p.petInstanceId)
                        ? pets.FindIndex(x => x.instanceId == p.petInstanceId)
                        : pets.FindIndex(x => x.displayName == p.petName);
                    if (pet < 0 || pets[pet].locked || pets[pet].atFarm || SlotOf(pet) >= 0) continue;
                    slotPet[p.slotIndex] = pet;
                    slotOrder[p.slotIndex] = ++placeCounter;
                }
            }
            Refresh();
        }

        /// <summary>해당 종류에서 잠기지 않은 칸 수.</summary>
        public int OpenSlotCount(KitchenSlotKind kind)
        {
            int n = 0;
            foreach (var s in slots) if (s.kind == kind && !s.locked) n++;
            return n;
        }

        private void SelectPet(int index)
        {
            if (index < 0 || index >= pets.Count) return;
            var pet = pets[index];
            if (pet.locked || pet.atFarm)
            {
                hintText.text = pet.locked ? "아직 만나지 못한 펫이에요" : "농장에 배치된 펫이에요";
                return;
            }
            selectedPet = selectedPet == index ? -1 : index;
            hintText.text = selectedPet >= 0
                ? pet.Preview()
                : "왼쪽 목록에서 배치할 펫을 선택하세요";
            Refresh();
        }

        private void TapSlot(int slot)
        {
            if (slots[slot].locked) return;

            if (selectedPet < 0)
            {
                // 선택 없이 탭 = 배치 해제 + 그 칸 기준 궁합 좋은 순으로 목록 정렬
                bool had = slotPet[slot] >= 0;
                slotPet[slot] = -1;
                if (sortKind != slots[slot].kind) page = 0;
                sortKind = slots[slot].kind;
                hintText.text = $"{KindName(sortKind.Value)}에 궁합 좋은 펫부터 보여 줘요";
                Refresh();
                if (had) PlacementChanged?.Invoke();
                return;
            }

            // 펫은 한 칸에만 (같은 펫이 다른 칸에 있으면 옮긴다)
            for (int i = 0; i < slots.Count; i++)
            {
                if (slotPet[i] == selectedPet) slotPet[i] = -1;
            }
            slotPet[slot] = selectedPet;
            slotOrder[slot] = ++placeCounter;
            selectedPet = -1;
            var placed = pets[slotPet[slot]];
            hintText.text = slots[slot].kind == KitchenSlotKind.Tray
                ? $"{placed.displayName} · 자동 보충 {placed.refillAccuracy}%"
                : $"{placed.displayName} · 조리 보정 {placed.cookingAccuracy}% · 익힘 속도 +{placed.cookingSpeedPercent}%" + (placed.element == Element.Fire ? " · 불 가속" : "");
            Refresh();
            PlacementChanged?.Invoke();
        }

        private static Sprite ArtOf(PetInfo pet) => pet.icon != null ? pet.icon : PetArt.Get(pet.element);

        private void Refresh()
        {
            RebuildViewOrder();
            page = Mathf.Clamp(page, 0, PageCount - 1);
            RefreshPageButtons();
            for (int c = 0; c < cards.Count; c++)
            {
                var card = cards[c];
                int i = PetIndexAt(page * PageSize + c); // 이 카드가 보여 주는 펫 번호 (pets 인덱스, 없으면 -1)
                bool has = i >= 0;
                var pet = has ? pets[i] : null;
                bool unknown = !has || pet.locked;

                var art = unknown ? null : ArtOf(pet);
                UiFactory.SetIcon(card.initial.transform.parent, "PetIcon", art, Vector2.zero, 130);
                card.initial.text = unknown ? "?" : (art != null ? string.Empty : UiFactory.FirstLetter(pet.displayName));
                // 그림이 있으면 원형 바탕을 지우고 그림만 보여준다 (잠긴 칸은 원형 그대로)
                ShowCircle(card.initial.transform.parent.GetComponent<Image>(), art == null, UiTheme.Cream);
                card.level.text = !has ? "빈 칸" : pet.locked ? "잠김"
                    : pet.level > 0 ? $"Lv.{pet.level}" : $"교감 Lv.{pet.affinityLevel}";
                card.elementDot.gameObject.SetActive(!unknown);
                if (!unknown) card.elementDot.color = UiTheme.ElementColor(pet.element);
                card.farmTag.SetActive(has && pet.atFarm);
                card.frame.color = unknown || (has && pet.atFarm) ? UiTheme.Locked : UiTheme.Panel;

                int placedSlot = SlotOf(i);
                card.orderBadge.gameObject.SetActive(placedSlot >= 0);
                if (placedSlot >= 0) card.orderText.text = slotOrder[placedSlot].ToString();

                var outline = card.frame.GetComponent<Outline>();
                if (outline != null)
                {
                    outline.effectColor = i == selectedPet ? UiTheme.Orange : (placedSlot >= 0 ? UiTheme.Green : UiTheme.Line);
                    outline.effectDistance = i == selectedPet || placedSlot >= 0 ? new Vector2(4, -4) : new Vector2(2, -2);
                }
            }

            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                if (s.locked)
                {
                    s.heart.gameObject.SetActive(false);
                    continue;
                }
                bool filled = slotPet[i] >= 0;
                var slotArt = filled ? ArtOf(pets[slotPet[i]]) : null;
                UiFactory.SetIcon(s.circle.transform, "PetIcon", slotArt, Vector2.zero, s.circle.rectTransform.rect.width * 0.9f);
                s.label.text = filled ? (slotArt != null ? string.Empty : UiFactory.FirstLetter(pets[slotPet[i]].displayName)) : "+";
                ShowCircle(s.circle, slotArt == null, filled ? UiTheme.Cream : UiTheme.Panel);
                s.heart.gameObject.SetActive(filled);
            }
        }

        // ---------- 정렬 (노션 4-1 배치 궁합) ----------

        /// <summary>
        /// 노션 4-1 속성별 좋아하는 곳 · 싫어하는 곳 중 주방 칸만: +1 좋아함, 0 보통, -1 싫어함.
        /// 불: 프라이팬 좋아함 / 물: 재료 트레이 좋아함, 프라이팬 싫어함 / 대지: 프라이팬 싫어함 / 바람: 재료 트레이 좋아함 / 빛: 미정(보통).
        /// </summary>
        public static int PlaceAffinity(Element element, KitchenSlotKind kind)
        {
            switch (element)
            {
                case Element.Fire:  return kind == KitchenSlotKind.Pan ? 1 : 0;
                case Element.Water: return kind == KitchenSlotKind.Tray ? 1 : -1;
                case Element.Earth: return kind == KitchenSlotKind.Pan ? -1 : 0;
                case Element.Wind:  return kind == KitchenSlotKind.Tray ? 1 : 0;
                default:            return 0;
            }
        }

        /// <summary>
        /// 고른 칸 기준 궁합 좋은 순 (노션에 목록 정렬 규칙이 없어 순서는 임의로 정함):
        /// 1) 고를 수 있는 펫 먼저 (농장 배치 중·잠긴 펫은 뒤)  2) 좋아함 → 보통 → 싫어함  3) 원래 순서.
        /// 프라이팬/웍: 불 → 바람·빛 → 물·대지 / 재료 트레이: 물·바람 → 불·대지·빛.
        /// </summary>
        private void RebuildViewOrder()
        {
            viewOrder.Clear();
            for (int i = 0; i < pets.Count; i++) viewOrder.Add(i);
            if (sortKind != null)
            {
                var kind = sortKind.Value;
                viewOrder.Sort((a, b) =>
                {
                    int c = Unusable(pets[a]).CompareTo(Unusable(pets[b]));
                    if (c != 0) return c;
                    c = PlaceAffinity(pets[b].element, kind).CompareTo(PlaceAffinity(pets[a].element, kind));
                    return c != 0 ? c : a.CompareTo(b);
                });
            }
            var label = sortButton != null ? sortButton.GetComponentInChildren<TMP_Text>() : null;
            if (label != null) label.text = sortKind == null ? "정렬: 기본 순" : $"정렬: {KindName(sortKind.Value)} 궁합 순";
        }

        private static string KindName(KitchenSlotKind kind) => kind == KitchenSlotKind.Pan ? "프라이팬/웍" : "재료 트레이";

        private static int Unusable(PetInfo pet) => pet.locked || pet.atFarm ? 1 : 0;

        private int PetIndexAt(int position) => position >= 0 && position < viewOrder.Count ? viewOrder[position] : -1;

        // ---------- 페이지 (카드 8장보다 펫이 많을 때) ----------

        private void BuildPageButtons()
        {
            // 예전 씬에도 붙도록 실행 중에 만든다. 런타임에는 UiFactory.Font가 비어 있으므로 화면 글자의 폰트를 빌려 쓴다.
            var sample = GetComponentInChildren<TMP_Text>(true);
            var font = sample != null ? sample.font : null;
            prevPageButton = UiFactory.CreateButton(transform, "PrevPageButton", "<", new Vector2(-370, -150), new Vector2(56, 60),
                UiTheme.Panel, UiTheme.Text, 26, true, true);
            pageText = UiFactory.Label(transform, "PageText", "1 / 1", 22, new Vector2(-300, -150), new Vector2(80, 40), UiTheme.Text);
            nextPageButton = UiFactory.CreateButton(transform, "NextPageButton", ">", new Vector2(-230, -150), new Vector2(56, 60),
                UiTheme.Panel, UiTheme.Text, 26, true, true);
            if (font != null)
            {
                pageText.font = font;
                prevPageButton.GetComponentInChildren<TMP_Text>().font = font;
                nextPageButton.GetComponentInChildren<TMP_Text>().font = font;
            }
            prevPageButton.onClick.AddListener(() => { page--; Refresh(); });
            nextPageButton.onClick.AddListener(() => { page++; Refresh(); });
        }

        private void RefreshPageButtons()
        {
            if (prevPageButton == null) return;
            bool show = PageCount > 1;
            prevPageButton.gameObject.SetActive(show);
            nextPageButton.gameObject.SetActive(show);
            pageText.gameObject.SetActive(show);
            prevPageButton.interactable = page > 0;
            nextPageButton.interactable = page < PageCount - 1;
            pageText.text = $"{page + 1} / {PageCount}";
        }

        /// <summary>원형 바탕(과 테두리)을 보이거나 숨긴다. 숨겨도 탭은 그대로 받는다.</summary>
        private static void ShowCircle(Image circle, bool visible, Color color)
        {
            if (circle == null) return;
            circle.color = visible ? color : Color.clear;
            var outline = circle.GetComponent<Outline>();
            if (outline != null) outline.enabled = visible;
        }

        private int SlotOf(int petIndex)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slotPet[i] == petIndex) return i;
            }
            return -1;
        }
    }
}
