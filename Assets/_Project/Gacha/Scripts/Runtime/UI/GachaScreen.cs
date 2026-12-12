using System.Collections;
using Gacha.Core;
using Gacha.Integration;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gacha.UI
{
    /// <summary>
    /// 가챠 메인 화면 (노션 '시스템 디자인 - 가챠' 2. UI 레퍼런스):
    /// 좌상단 뒤로 가기, 우상단 상자(광고) 버튼 + 티켓 보유량, 중앙 배너, 우하단 1회 · 10회 뽑기.
    /// </summary>
    public class GachaScreen : MonoBehaviour
    {
        [Header("데이터")]
        [SerializeField] private GachaDatabase database;

        [Header("이동")]
        [Tooltip("뒤로 가기로 돌아갈 씬 (로비가 있는 Entry 씬)")]
        [SerializeField] private string entrySceneName = "Entry";

        [Header("화면 (빌더가 연결)")]
        [SerializeField] private Button backButton;
        [SerializeField] private Button adButton;
        [SerializeField] private TMP_Text ticketText;
        [SerializeField] private Image bannerImage;
        [SerializeField] private Button singleButton;
        [SerializeField] private Button multiButton;
        [SerializeField] private GachaResultPopup resultPopup;
        [SerializeField] private GachaNoticePopup noticePopup;
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TMP_Text toastText;

        private SaveServiceGachaStore store;
        private GachaService service;
        private bool busy;
        private Coroutine toastRoutine;

        /// <summary>에디터 씬 빌더에서만 부른다. Canvas 아래 전체 화면을 만든다.</summary>
        public void Build(GachaDatabase db)
        {
            database = db;
            var root = (RectTransform)transform;

            var bg = gameObject.AddComponent<Image>();
            bg.color = GachaUi.Background;

            // 중앙 배너 (그림이 생기면 bannerImage.sprite만 바꾸면 된다)
            bannerImage = GachaUi.Box(root, "Banner", new Vector2(-120, 0), new Vector2(1240, 700),
                new Color32(0xFF, 0xE1, 0xC7, 0xFF));
            GachaUi.Label(bannerImage.transform, "BannerTitle", "펫 뽑기", 96, new Vector2(0, 90),
                new Vector2(1100, 140), GachaUi.Ink);
            GachaUi.Label(bannerImage.transform, "BannerSub", "숲의 친구 25종이 기다리고 있어요", 40, new Vector2(0, -10),
                new Vector2(1100, 70), GachaUi.SubInk);
            GachaUi.Label(bannerImage.transform, "Rates", "노멀 80% · 희귀 17% · 신화 3%", 32, new Vector2(0, -260),
                new Vector2(1100, 60), GachaUi.SubInk);

            // 좌측 상단: 뒤로 가기
            backButton = GachaUi.Button(root, "BackButton", "<", 56, Vector2.zero, new Vector2(110, 110),
                GachaUi.Panel, GachaUi.Ink);
            GachaUi.Anchor((RectTransform)backButton.transform, new Vector2(0, 1), new Vector2(40, -40));

            // 우측 상단: 티켓 보유량, 그 왼쪽에 상자(광고) 버튼
            var ticketPill = GachaUi.Box(root, "TicketPill", Vector2.zero, new Vector2(300, 90), GachaUi.Panel);
            GachaUi.Anchor((RectTransform)ticketPill.transform, new Vector2(1, 1), new Vector2(-40, -50));
            GachaUi.Box(ticketPill.transform, "TicketIcon", new Vector2(-105, 0), new Vector2(60, 44), GachaUi.Accent);
            ticketText = GachaUi.Label(ticketPill.transform, "TicketText", "0", 40, new Vector2(30, 0),
                new Vector2(200, 80), GachaUi.Ink, TextAlignmentOptions.Right);

            adButton = GachaUi.Button(root, "AdButton", "광고", 30, Vector2.zero, new Vector2(110, 90),
                GachaUi.Panel, GachaUi.AccentDark);
            GachaUi.Anchor((RectTransform)adButton.transform, new Vector2(1, 1), new Vector2(-370, -50));

            // 우측 하단: 1회 · 10회 뽑기
            multiButton = GachaUi.Button(root, "MultiButton", "10회 뽑기\n티켓 10", 36, Vector2.zero,
                new Vector2(300, 150), GachaUi.Accent, Color.white);
            GachaUi.Anchor((RectTransform)multiButton.transform, new Vector2(1, 0), new Vector2(-40, 50));
            singleButton = GachaUi.Button(root, "SingleButton", "1회 뽑기\n티켓 1", 36, Vector2.zero,
                new Vector2(300, 150), GachaUi.Panel, GachaUi.AccentDark);
            GachaUi.Anchor((RectTransform)singleButton.transform, new Vector2(1, 0), new Vector2(-360, 50));

            // 토스트 ('준비 중' 안내)
            var toastBg = GachaUi.Box(root, "Toast", new Vector2(0, -420), new Vector2(760, 80),
                new Color(0f, 0f, 0f, 0.7f));
            toastBg.raycastTarget = false;
            toastRoot = toastBg.gameObject;
            toastText = GachaUi.Label(toastBg.transform, "ToastText", "", 34, Vector2.zero, new Vector2(740, 80),
                Color.white);
            toastRoot.SetActive(false);

            resultPopup = GachaResultPopup.Build(root);
            noticePopup = GachaNoticePopup.Build(root);
            toastRoot.transform.SetAsLastSibling();
        }

        private void Awake()
        {
            GachaUi.OnClick(backButton, OnClickBack);
            GachaUi.OnClick(adButton, OnClickAd);
            GachaUi.OnClick(singleButton, () => OnClickDraw(GachaService.SingleCount));
            GachaUi.OnClick(multiButton, () => OnClickDraw(GachaService.MultiCount));
        }

        private void Start()
        {
            if (!GachaStoreFactory.TryOpen(out store))
            {
                SetDrawButtons(false);
                noticePopup.Show("안내", "저장 데이터를 불러오지 못했어요.\n로비에서 다시 들어와 주세요.");
                Debug.LogWarning($"[Gacha] 세이브를 열지 못했어요: {GachaStoreFactory.LastError}");
                RefreshTickets();
                return;
            }

            service = new GachaService(database, store, new SystemRandomSource());
            if (service.DataError != null)
            {
                SetDrawButtons(false);
                Debug.LogError($"[Gacha] 데이터 오류: {service.DataError}");
                noticePopup.Show("안내", "가챠 데이터에 문제가 있어요.\n" + service.DataError);
            }
            RefreshTickets();
        }

        private void OnClickDraw(int count)
        {
            if (busy || service == null || resultPopup.IsOpen || noticePopup.IsOpen) return;

            switch (service.Check(count))
            {
                case DrawFail.None:
                    break;
                case DrawFail.NotEnoughTickets:
                    noticePopup.Show("티켓이 부족해요",
                        $"{count}회 뽑기에는 티켓 {GachaService.TicketCost(count)}장이 필요해요.\n" +
                        $"지금 티켓 {store.TicketCount}장 · 광고를 보면 티켓을 받을 수 있어요.",
                        "광고 보기", OnClickAd);
                    return;
                case DrawFail.NotEnoughSlots:
                    noticePopup.Show("펫 관리 칸이 부족해요",
                        $"{count}회 뽑기에는 빈 칸 {count}칸이 필요해요.\n지금 빈 칸 {store.FreePetSlots}칸");
                    return;
                default:
                    noticePopup.Show("안내", "지금은 뽑을 수 없어요.");
                    return;
            }

            busy = true;
            SetDrawButtons(false);
            var result = service.Draw(count);
            RefreshTickets();

            if (!result.Success)
            {
                busy = false;
                SetDrawButtons(true);
                noticePopup.Show("저장하지 못했어요", "티켓과 펫은 그대로예요.\n잠시 뒤 다시 시도해 주세요.");
                Debug.LogWarning($"[Gacha] 뽑기 실패: {result.Fail} {GachaStoreFactory.LastError}");
                return;
            }

            resultPopup.Show(result.Pets, OnClickDetail, () =>
            {
                busy = false;
                SetDrawButtons(true);
            });
        }

        // 펫 관리 화면이 아직 없다 (노션 펫 관리 문서). 생기면 여기서 이동한다.
        private void OnClickDetail(GachaPetData pet) => ShowToast("펫 관리는 준비 중이에요");

        // 광고 SDK 연결 전. 연결하면 시청 완료 콜백에서 store.TryAddTickets(database.AdTicketReward)를 부른다
        // (하루 database.AdDailyLimit번까지).
        private void OnClickAd() => ShowToast("광고 보기는 준비 중이에요");

        private void OnClickBack()
        {
            if (busy) return;
            GachaStoreFactory.RequestLobbyOnNextEntry();
            SceneManager.LoadScene(entrySceneName);
        }

        private void RefreshTickets()
        {
            if (ticketText != null) ticketText.text = store != null ? store.TicketCount.ToString("N0") : "-";
        }

        private void SetDrawButtons(bool interactable)
        {
            if (singleButton != null) singleButton.interactable = interactable;
            if (multiButton != null) multiButton.interactable = interactable;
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

        /// <summary>개발 메뉴에서 세이브를 바꾼 뒤 화면 숫자를 다시 읽을 때 쓴다.</summary>
        public void RefreshFromSave() => RefreshTickets();
    }
}
