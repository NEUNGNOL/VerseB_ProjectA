using System;
using System.Collections;
using Gacha.Ads;
using Gacha.Core;
using Gacha.Integration;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Gacha.UI
{
    /// <summary>
    /// 가챠 메인 화면 (노션 '시스템 디자인 - 가챠' 2. UI 레퍼런스):
    /// 좌상단 뒤로 가기, 우상단 상자(광고) 버튼 + 티켓 보유량, 중앙 배너, 우하단 1회 · 10회 뽑기.
    /// 티켓 아래 '내 펫' 버튼과 카드의 상세보기는 펫 관리 씬(PetManage)으로 간다.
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
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TMP_Text toastText;
        [Tooltip("티켓 바 왼쪽 상점 버튼 (없으면 무시)")]
        [SerializeField] private Button shopButton;

        [Header("광고 보고 티켓 받기")]
        [Tooltip("웹 페이지 window.ProjectARewardedAd.show()에 넘기는 광고 자리 이름 (하루 횟수도 이 이름으로 센다)")]
        [SerializeField] private string adPlacementId = AdRewardRules.GachaTicketPlacement;

        [Header("뽑기 영상 (뽑은 펫 중 가장 높은 등급 영상을 튼다)")]
        [SerializeField] private VideoClip normalVideo;
        [SerializeField] private VideoClip rareVideo;
        [SerializeField] private VideoClip mythVideo;
        [Tooltip("영상 준비가 이 시간(초)보다 오래 걸리면 영상 없이 결과를 보여 준다")]
        [SerializeField] private float videoPrepareTimeout = 3f;

        private SaveServiceGachaStore store;
        private GachaService service;
        private AdRewardService adService;
        private bool busy;
        private Coroutine toastRoutine;

        private GameObject videoRoot;
        private RawImage videoImage;
        private VideoPlayer videoPlayer;
        private RenderTexture videoTexture;
        private bool videoDone;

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
            GachaUi.OnClick(shopButton, () => ShowToast("상점은 준비 중이에요"));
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
            adService = new AdRewardService(database, store, () => DateTime.Now, adPlacementId);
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
                    bool canWatch = adService != null && adService.Check() == AdClaimFail.None;
                    noticePopup.Show("티켓이 부족해요",
                        $"{count}회 뽑기에는 티켓 {GachaService.TicketCost(count)}장이 필요해요.\n" +
                        (canWatch
                            ? $"지금 티켓 {store.TicketCount}장 · 광고를 보면 티켓 {adService.Reward}장을 받아요."
                            : $"지금 티켓 {store.TicketCount}장"),
                        canWatch ? "광고 보기" : null, canWatch ? OnClickAd : (Action)null);
                    return;
                case DrawFail.NotEnoughSlots:
                    noticePopup.Show("펫 관리 칸이 부족해요",
                        $"{count}회 뽑기에는 빈 칸 {count}칸이 필요해요.\n지금 빈 칸 {store.FreePetSlots}칸\n" +
                        "필요 없는 펫을 숲으로 돌려보내면 칸이 비어요.",
                        "펫 관리로", () =>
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

            var pets = result.Pets;
            StartCoroutine(PlayDrawVideo(PickVideo(pets), () =>
                resultPopup.Show(pets, OnClickDetail, () =>
                {
                    busy = false;
                    SetDrawButtons(true);
                })));
        }

        // 뽑은 펫 중 가장 높은 등급의 영상 (예: 노멀 9 + 희귀 1 → 희귀 영상)
        private VideoClip PickVideo(System.Collections.Generic.IReadOnlyList<GachaPetData> pets)
        {
            var best = PetGrade.Normal;
            if (pets != null)
                foreach (var p in pets)
                    if (p != null && p.Grade > best) best = p.Grade;
            switch (best)
            {
                case PetGrade.Mythic: return mythVideo != null ? mythVideo : (rareVideo != null ? rareVideo : normalVideo);
                case PetGrade.Rare: return rareVideo != null ? rareVideo : normalVideo;
                default: return normalVideo;
            }
        }

        // 전체 화면 영상. 화면을 탭하면 건너뛴다. 영상이 없거나 준비에 실패하면 바로 결과로 간다.
        private IEnumerator PlayDrawVideo(VideoClip clip, System.Action done)
        {
            if (clip == null) { done(); yield break; }
            EnsureVideoOverlay();

            videoDone = false;
            videoPlayer.clip = clip;
            videoImage.enabled = false;
            videoRoot.SetActive(true);
            videoRoot.transform.SetAsLastSibling();
            videoPlayer.Prepare();

            float wait = 0f;
            while (!videoPlayer.isPrepared && !videoDone && wait < videoPrepareTimeout)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }

            if (videoPlayer.isPrepared && !videoDone)
            {
                videoImage.enabled = true;
                videoPlayer.Play();
                while (!videoDone) yield return null;
            }

            videoPlayer.Stop();
            videoRoot.SetActive(false);
            done();
        }

        private void EnsureVideoOverlay()
        {
            if (videoRoot != null) return;

            var bg = GachaUi.Stretch(transform, "DrawVideo");
            var black = bg.gameObject.AddComponent<Image>();
            black.color = Color.black;
            var skip = bg.gameObject.AddComponent<Button>();
            skip.transition = Selectable.Transition.None;
            skip.onClick.AddListener(() => videoDone = true);
            videoRoot = bg.gameObject;

            var imgRt = GachaUi.Stretch(bg, "Video");
            videoImage = imgRt.gameObject.AddComponent<RawImage>();
            videoImage.raycastTarget = false;
            var fit = imgRt.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;

            var hint = GachaUi.Label(bg, "SkipHint", "화면을 누르면 건너뛰어요", 28, Vector2.zero,
                new Vector2(600, 60), GachaUi.WithAlpha(Color.white, 0.7f), TextAlignmentOptions.Right);
            GachaUi.Anchor((RectTransform)hint.transform, new Vector2(1, 0), new Vector2(-40, 30));
            hint.raycastTarget = false;
            if (ticketText != null) hint.font = ticketText.font; // 한글 폰트

            videoTexture = new RenderTexture(1280, 720, 0);
            videoImage.texture = videoTexture;

            videoPlayer = videoRoot.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = videoTexture;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            videoPlayer.loopPointReached += vp => videoDone = true;
            videoPlayer.errorReceived += (vp, msg) =>
            {
                Debug.LogWarning($"[Gacha] 뽑기 영상 오류: {msg}");
                videoDone = true;
            };

            videoRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (videoTexture != null) videoTexture.Release();
        }

        // 상세보기: 펫 관리 화면에서 방금 얻은 그 펫을 골라 둔다 (노션 가챠 1. 시스템 플로우)
        private void OnClickDetail(GachaPetData pet)
        {
            if (pet == null) return;
            PetScreenRoute.Open(SceneManager.GetActiveScene().name, pet.Id);
        }

        // 광고 보고 티켓 받기: 확인 → 광고 → 끝까지 봤을 때만 티켓 + 오늘 횟수를 한 번에 저장.
        // 광고를 보는 동안에는 뽑기 · 뒤로 가기 · 내 펫 · 광고 버튼이 모두 막힌다 (busy).
        private void OnClickAd()
        {
            if (busy || resultPopup.IsOpen) return;
            if (noticePopup.IsOpen) noticePopup.Close(); // '티켓이 부족해요' 팝업의 '광고 보기'
            if (adService == null)
            {
                ShowToast("지금은 광고를 볼 수 없어요");
                return;
            }

            switch (adService.Check())
            {
                case AdClaimFail.None:
                    break;
                case AdClaimFail.DailyLimitReached:
                    ShowToast($"오늘 광고 보상을 다 받았어요 (하루 {adService.DailyLimit}번)");
                    return;
                default:
                    ShowToast("지금은 광고를 볼 수 없어요");
                    return;
            }

            busy = true;
            SetDrawButtons(false);
            if (adButton != null) adButton.interactable = false;
            RewardedAds.Show(adPlacementId, OnAdFinished);
        }

        private void OnAdFinished(AdShowResult result)
        {
            if (this == null) // 광고를 보는 동안 씬이 바뀜
            {
                Debug.LogWarning($"[Gacha] 광고가 끝났지만 가챠 화면이 이미 닫혀 보상을 주지 않았어요: {result}");
                return;
            }

            busy = false;
            if (adButton != null) adButton.interactable = true;
            switch (result)
            {
                case AdShowResult.Completed:
                    GiveAdReward();
                    break;
                case AdShowResult.Skipped:
                    ShowToast("광고를 끝까지 보면 티켓을 받아요");
                    break;
                case AdShowResult.NotReady:
                    ShowToast("지금 볼 수 있는 광고가 없어요");
                    break;
                default:
                    ShowToast("광고를 불러오지 못했어요. 잠시 뒤 다시 시도해 주세요");
                    break;
            }

            SetDrawButtons(service != null && service.DataError == null);
            RefreshTickets();
        }

        private void GiveAdReward()
        {
            var fail = adService.Claim();
            if (fail == AdClaimFail.SaveFailed) fail = adService.Claim(); // 저장 실패는 한 번 더 (실패하면 되돌려져 있어 안전)

            switch (fail)
            {
                case AdClaimFail.None:
                    ShowToast($"티켓 {adService.Reward}장을 받았어요 · 오늘 남은 광고 {adService.Remaining}번");
                    break;
                case AdClaimFail.DailyLimitReached:
                    ShowToast($"오늘 광고 보상을 다 받았어요 (하루 {adService.DailyLimit}번)");
                    break;
                default:
                    noticePopup.Show("저장하지 못했어요", "광고 보상을 저장하지 못했어요.\n티켓은 그대로예요. 잠시 뒤 다시 시도해 주세요.");
                    Debug.LogWarning($"[Gacha] 광고 보상 실패: {fail} {GachaStoreFactory.LastError}");
                    break;
            }
        }

        // 내 펫: 펫 관리 화면 (칸 목록 · 레벨업 · 숲으로 돌려보내기)
        private void OnClickMyPets()
        {
            if (busy || resultPopup.IsOpen) return;
            PetScreenRoute.Open(SceneManager.GetActiveScene().name);
        }

        private void OnClickBack()
        {
            if (busy) return;
            GachaStoreFactory.RequestLobbyOnNextEntry();
            SceneManager.LoadScene(entrySceneName);
        }

        private void RefreshTickets()
        {
            if (ticketText != null) ticketText.text = store != null ? "× " + store.TicketCount.ToString("N0") : "× -";
            if (adButton != null)
            {
                // 남은 횟수 / 하루 횟수 (예: 광고 7/10). 세이브 · 데이터 문제면 숫자 없이.
                // 씬에서 광고 버튼을 그림 버튼으로 바꿔 Text를 꺼 두었다면 보이지 않는다 (받은 뒤 토스트에도 남은 횟수가 나온다).
                var check = adService != null ? adService.Check() : AdClaimFail.StoreUnavailable;
                bool counted = check == AdClaimFail.None || check == AdClaimFail.DailyLimitReached;
                GachaUi.SetButtonText(adButton, counted ? $"광고\n{adService.Remaining}/{adService.DailyLimit}" : "광고");
            }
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
