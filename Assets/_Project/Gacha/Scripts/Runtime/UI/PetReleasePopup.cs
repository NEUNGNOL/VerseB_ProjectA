using System;
using System.Collections.Generic;
using Gacha.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gacha.UI
{
    /// <summary>
    /// '내 펫' 팝업: 펫 관리 칸을 9칸씩 한 페이지로 보여 주고(좌우 화살표로 넘김), 숲으로 돌려보내기를 한다.
    /// 펫 관리 화면(노션 '시스템 디자인 - 펫 관리')이 생기기 전까지 쓰는 최소 버전이다.
    /// 돌려보내기 규칙은 코어의 PetReleaseService, 저장은 IPetRoster가 맡는다.
    /// </summary>
    public class PetReleasePopup : MonoBehaviour
    {
        public const int SlotsPerPage = 9;
        private const int Columns = 3;
        private static readonly Vector2 Gap = new Vector2(24, 24);

        [SerializeField] private TMP_Text countText;
        [SerializeField] private TMP_Text pageText;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private List<PetSlotView> slots = new List<PetSlotView>();

        private IPetRoster roster;
        private PetReleaseService service;
        private GachaDatabase database;
        private GachaNoticePopup notice;
        private Action<string> onReleased;
        private Action onClosed;
        private int page;

        /// <summary>에디터 씬 빌더에서만 부른다.</summary>
        public static PetReleasePopup Build(Transform parent)
        {
            var root = GachaUi.Stretch(parent, "PetReleasePopup");
            var popup = root.gameObject.AddComponent<PetReleasePopup>();
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = GachaUi.Dim;

            var edge = GachaUi.Box(root, "PanelEdge", Vector2.zero, new Vector2(1400, 900), GachaUi.PanelEdge);
            GachaUi.AddShadow(edge, 10f);
            var panel = GachaUi.Box(edge.transform, "Panel", Vector2.zero, new Vector2(1384, 884), GachaUi.Background);

            var ribbon = GachaUi.Box(panel.transform, "TitleRibbon", new Vector2(0, 392), new Vector2(300, 84), GachaUi.Accent);
            GachaUi.AddShadow(ribbon);
            GachaUi.Label(ribbon.transform, "Title", "내 펫", 46, Vector2.zero, new Vector2(300, 84), Color.white);
            popup.countText = GachaUi.Label(panel.transform, "Count", "칸 0 / 0", 30, new Vector2(0, 318),
                new Vector2(1200, 50), GachaUi.SubInk);
            popup.closeButton = GachaUi.Button(panel.transform, "CloseButton", "X", 38, new Vector2(624, 376),
                new Vector2(84, 84), GachaUi.Panel, GachaUi.Ink);

            var grid = GachaUi.Rect(panel.transform, "Slots", new Vector2(0, -20), new Vector2(1188, 648));
            for (int i = 0; i < SlotsPerPage; i++)
            {
                var slot = PetSlotView.Build(grid, $"PetSlot{i + 1}");
                ((RectTransform)slot.transform).anchoredPosition = CellPosition(i);
                popup.slots.Add(slot);
            }

            popup.prevButton = GachaUi.Button(panel.transform, "PrevButton", "<", 44, new Vector2(-646, -20),
                new Vector2(70, 120), GachaUi.Panel, GachaUi.Ink);
            popup.nextButton = GachaUi.Button(panel.transform, "NextButton", ">", 44, new Vector2(646, -20),
                new Vector2(70, 120), GachaUi.Panel, GachaUi.Ink);
            popup.pageText = GachaUi.Label(panel.transform, "Page", "1 / 1", 28, new Vector2(0, -395),
                new Vector2(300, 44), GachaUi.SubInk);

            root.gameObject.SetActive(false);
            return popup;
        }

        private static Vector2 CellPosition(int index)
        {
            int row = index / Columns;
            int col = index % Columns;
            var step = PetSlotView.Size + Gap;
            return new Vector2((col - 1) * step.x, (1 - row) * step.y);
        }

        private void Awake()
        {
            GachaUi.OnClick(closeButton, Close);
            GachaUi.OnClick(prevButton, () => ShowPage(page - 1));
            GachaUi.OnClick(nextButton, () => ShowPage(page + 1));
        }

        public bool IsOpen => gameObject.activeSelf;

        /// <param name="released">돌려보낸 뒤 부른다 (펫 이름). 화면 숫자 갱신·토스트용.</param>
        public void Open(IPetRoster petRoster, GachaDatabase db, GachaNoticePopup noticePopup,
            Action<string> released, Action closed)
        {
            roster = petRoster;
            service = new PetReleaseService(petRoster);
            database = db;
            notice = noticePopup;
            onReleased = released;
            onClosed = closed;
            page = 0;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ShowPage(0);
        }

        public void Close()
        {
            gameObject.SetActive(false);
            var callback = onClosed;
            onClosed = null;
            onReleased = null;
            callback?.Invoke();
        }

        private void ShowPage(int newPage)
        {
            if (roster == null) return;
            var pets = roster.OwnedPets;
            int slotCount = roster.PetSlots;
            int total = Mathf.Max(slotCount, pets.Count);
            int pageCount = Mathf.Max(1, (total + SlotsPerPage - 1) / SlotsPerPage);
            page = Mathf.Clamp(newPage, 0, pageCount - 1);

            countText.text = $"칸 {pets.Count} / {slotCount} · 필요 없는 펫은 숲으로 돌려보내 칸을 비울 수 있어요";
            pageText.text = $"{page + 1} / {pageCount}";
            prevButton.interactable = page > 0;
            nextButton.interactable = page < pageCount - 1;
            prevButton.gameObject.SetActive(pageCount > 1);
            nextButton.gameObject.SetActive(pageCount > 1);

            for (int i = 0; i < slots.Count; i++)
            {
                int index = page * SlotsPerPage + i;
                if (index < pets.Count)
                {
                    var pet = pets[index];
                    slots[i].BindPet(pet, database != null ? database.Get(pet.PetId) : null, () => AskRelease(pet));
                }
                else if (index < slotCount) slots[i].BindEmpty();
                else slots[i].BindLocked();
            }
        }

        private void AskRelease(OwnedPet pet)
        {
            string name = NameOf(pet);
            switch (service.Check(pet.InstanceId))
            {
                case ReleaseFail.None:
                    notice.Show("숲으로 돌려보낼까요?",
                        $"{name}{PetText.Josa(name, "을", "를")} 숲으로 돌려보내요.\n돌려보낸 펫은 다시 데려올 수 없어요.",
                        "돌려보내기", () =>
                        {
                            notice.Close();
                            DoRelease(pet, name);
                        }, "취소");
                    return;
                case ReleaseFail.Working:
                    notice.Show("안내", $"{name}{PetText.Josa(name, "은", "는")} 지금 일하는 중이에요.\n배치를 먼저 빼 주세요.");
                    return;
                default:
                    ShowPage(page); // 이미 없는 펫이면 목록만 새로 그린다
                    return;
            }
        }

        private void DoRelease(OwnedPet pet, string name)
        {
            var fail = service.Release(pet.InstanceId);
            if (fail == ReleaseFail.SaveFailed)
                notice.Show("저장하지 못했어요", "펫은 그대로예요.\n잠시 뒤 다시 시도해 주세요.");
            ShowPage(page);
            if (fail == ReleaseFail.None) onReleased?.Invoke(name);
        }

        private string NameOf(OwnedPet pet)
        {
            var data = database != null ? database.Get(pet.PetId) : null;
            return data != null && !string.IsNullOrEmpty(data.DisplayName) ? data.DisplayName : pet.PetId;
        }
    }
}
