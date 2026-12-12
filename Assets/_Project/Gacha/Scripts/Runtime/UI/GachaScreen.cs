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
    /// 티켓 아래 '내 펫' 버튼은 펫 관리 칸을 보여 주고 숲으로 돌려보내기를 한다 (펫 관리 화면이 생기기 전 임시 입구).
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
        [SerializeField] private Button myPetsButton;
        [SerializeField] private Image bannerImage;
        [SerializeField] private Button singleButton;
        [SerializeField] private Button multiButton;
        [SerializeField] private GachaResultPopup resultPopup;
        [SerializeField] private GachaNoticePopup noticePopup;
        [SerializeField] private PetReleasePopup petPopup;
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

            // 배경: 크림 → 살구 그라데이션 (그림이 없으면 크림 단색)
            var bg = gameObject.AddComponent<Image>();
            bg.sprite = GachaUi.GradientSprite;
            bg.color = GachaUi.GradientSprite != null ? Color.white : GachaUi.Background;

            // 중앙 배너 (그림이 생기면 bannerImage.sprite만 바꾸면 된다)
            GachaUi.Glow(root, "BannerGlow", new Vector2(-120, 20), new Vector2(1500, 900),
                GachaUi.WithAlpha(GachaUi.Accent, 0.35f));
            var bannerEdge = GachaUi.Box(root, "BannerEdge", new Vector2(-120, 0), new Vector2(1240, 700), GachaUi.PanelEdge);
            GachaUi.AddShadow(bannerEdge, 10f);
            bannerImage = GachaUi.Box(bannerEdge.transform, "Banner", Vector2.zero, new Vector2(1224, 684), GachaUi.Banner);
            GachaUi.Label(bannerImage.transform, "BannerTitle", "펫 뽑기", 88, new Vector2(0, 230),
                new Vector2(1100, 120), GachaUi.Ink);
            GachaUi.Label(bannerImage.transform, "BannerSub", "숲의 친구 25종이 기다리고 있어요", 36, new Vector2(0, 150),
                new Vector2(1100, 60), GachaUi.SubInk);
            BuildBannerPets(bannerImage.transform, db);
            var rates = GachaUi.Box(bannerImage.transform, "RatesPill", new Vector2(0, -270), new Vector2(560, 64), GachaUi.Panel);
            GachaUi.Label(rates.transform, "Rates", "노멀 80% · 희귀 17% · 신화 3%", 28, Vector2.zero,
                new Vector2(560, 64), GachaUi.SubInk);

            // 좌측 상단: 뒤로 가기
            backButton = GachaUi.Button(root, "BackButton", "<", 56, Vector2.zero, new Vector2(110, 110),
                GachaUi.Panel, GachaUi.Ink);
            GachaUi.Anchor((RectTransform)backButton.transform, new Vector2(0, 1), new Vector2(40, -40));

            // 우측 상단: 티켓 보유량, 그 왼쪽에 상자(광고) 버튼
            var ticketPill = GachaUi.Box(root, "TicketPill", Vector2.zero, new Vector2(300, 90), GachaUi.Panel);
            GachaUi.AddShadow(ticketPill);
            GachaUi.Anchor((RectTransform)ticketPill.transform, new Vector2(1, 1), new Vector2(-40, -50));
            GachaUi.Box(ticketPill.transform, "TicketIcon", new Vector2(-105, 0), new Vector2(60, 44), GachaUi.Accent);
            ticketText = GachaUi.Label(ticketPill.transform, "TicketText", "0", 40, new Vector2(30, 0),
                new Vector2(200, 80), GachaUi.Ink, TextAlignmentOptions.Right);

            // 티켓 아래: 내 펫 (칸 수 표시 + 숲으로 돌려보내기)
            myPetsButton = GachaUi.Button(root, "MyPetsButton", "내 펫 0 / 0", 32, Vector2.zero, new Vector2(300, 80),
                GachaUi.Panel, GachaUi.Ink);
            GachaUi.Anchor((RectTransform)myPetsButton.transform, new Vector2(1, 1), new Vector2(-40, -165));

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
                GachaUi.WithAlpha(GachaUi.Ink, 0.85f));
            toastBg.raycastTarget = false;
            toastRoot = toastBg.gameObject;
            toastText = GachaUi.Label(toastBg.transform, "ToastText", "", 34, Vector2.zero, new Vector2(740, 80),
                Color.white);
            toastRoot.SetActive(false);

            resultPopup = GachaResultPopup.Build(root);
            petPopup = PetReleasePopup.Build(root);
            noticePopup = GachaNoticePopup.Build(root);
            toastRoot.transform.SetAsLastSibling();
        }

        /// <summary>배너 가운데에 그림이 있는 펫을 등급 높은 순으로 5마리까지 늘어놓는다 (뒤에 등급 빛).</summary>
        private static void BuildBannerPets(Transform banner, GachaDatabase db)
        {
            if (db == null) return;
            var picks = new System.Collections.Generic.List<GachaPetData>();
            foreach (var grade in new[] { PetGrade.Mythic, PetGrade.Rare, PetGrade.Normal })
                foreach (var p in db.PetsOf(grade))
                    if (p.Icon != null && picks.Count < 5) picks.Add(p);

            const float step = 210f;
            for (int i = 0; i < picks.Count; i++)
            {
                var pos = new Vector2((i - (picks.Count - 1) * 0.5f) * step, -40);
                GachaUi.Glow(banner, $"PetGlow{i + 1}", pos, new Vector2(300, 300),
                    GachaUi.WithAlpha(GachaUi.GradeColor(picks[i].Grade), 0.8f));
                var art = GachaUi.Box(banner, $"Pet{i + 1}", pos, new Vector2(200, 200), Color.white, false);
                art.sprite = picks[i].Icon;
                art.preserveAspect = true;
                art.raycastTarget = false;
            }
        }

        private void Awake()
        {
            GachaUi.OnClick(backButton, OnClickBack);
            GachaUi.OnClick(adButton, OnClickAd);
            GachaUi.OnClick(myPetsButton, OnClickMyPets);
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
            if (busy || service == null || resultPopup.IsOpen || noticePopup.IsOpen || PetPopupOpen) return;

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
                        $"{count}회 뽑기에는 빈 칸 {count}칸이 필요해요.\n지금 빈 칸 {store.FreePetSlots}칸\n" +
                        "필요 없는 펫을 숲으로 돌려보내면 칸이 비어요.",
                        "펫 돌려보내기", () =>
                        {
                            noticePopup.Close();
                            OnClickMyPets();
                        });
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

        private bool PetPopupOpen => petPopup != null && petPopup.IsOpen;

        // 내 펫: 칸 목록 + 숲으로 돌려보내기
        private void OnClickMyPets()
        {
            if (busy || store == null || petPopup == null || resultPopup.IsOpen) return;
            petPopup.Open(store, database, noticePopup,
                petName =>
                {
                    RefreshTickets();
                    ShowToast($"{petName}{PetText.Josa(petName, "이", "가")} 숲으로 돌아갔어요");
                },
                RefreshTickets);
        }

        private void OnClickBack()
        {
            if (busy) return;
            GachaStoreFactory.RequestLobbyOnNextEntry();
            SceneManager.LoadScene(entrySceneName);
        }

        private void RefreshTickets()
        {
            if (ticketText != null) ticketText.text = store != null ? store.TicketCount.ToString("N0") : "-";
            if (myPetsButton != null)
                GachaUi.SetButtonText(myPetsButton,
                    store != null ? $"내 펫 {store.OwnedPets.Count} / {store.PetSlots}" : "내 펫 -");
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
