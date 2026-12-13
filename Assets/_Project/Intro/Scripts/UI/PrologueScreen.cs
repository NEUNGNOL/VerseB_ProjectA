using System.Collections;
using System.IO;
using ProjectA.Data.Master;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ProjectA.UI
{
    /// <summary>
    /// 프롤로그. 기본은 영상 재생이고, 영상이 없거나 재생에 실패하면 기존 컷(PrologueData: 이미지·내레이션) 방식으로 보여 준다.
    /// - 영상 파일: Assets/StreamingAssets/ 아래 (기본 Prologue/Prologue.mp4). 같은 이름으로 덮어쓰면 바로 교체된다.
    ///   다른 파일을 쓰려면 Inspector의 Video File 칸만 바꾼다. (WebGL에서도 재생되도록 VideoClip이 아니라 파일 주소로 재생)
    /// - 영상이 끝나거나 SKIP을 누르면 프롤로그 완료를 저장하고 캐릭터 생성으로 넘어간다.
    /// - 브라우저가 소리 있는 자동 재생을 막으면 "터치하여 재생" 안내를 띄우고, 누르면 재생한다.
    /// </summary>
    public class PrologueScreen : UIScreen
    {
        [Header("영상")]
        [Tooltip("StreamingAssets 기준 경로. 비우면 컷 방식으로 진행")]
        [SerializeField] private string videoFile = "Prologue/Prologue.mp4";
        [SerializeField] private VideoPlayer videoPlayer;
        [Tooltip("영상이 그려지는 RawImage")]
        [SerializeField] private RawImage videoImage;
        [Tooltip("RawImage의 비율 맞춤. 영상 비율은 재생 시 자동으로 넣는다 (Fit In Parent = 전체 보이기, Envelope Parent = 화면 꽉 채우기)")]
        [SerializeField] private AspectRatioFitter videoAspect;
        [Tooltip("영상 모드에서만 켜는 묶음 (검은 배경 + 영상)")]
        [SerializeField] private GameObject videoLayer;
        [Tooltip("불러오는 중 표시 (비워도 됨)")]
        [SerializeField] private GameObject loadingIndicator;
        [Tooltip("자동 재생이 막혔을 때 보여 줄 '터치하여 재생' 버튼 (비워도 됨)")]
        [SerializeField] private GameObject tapToPlay;
        [Tooltip("WebGL: 재생을 시작했는데 이 시간(초) 안에 화면이 움직이지 않으면 '터치하여 재생'을 띄운다")]
        [Min(0.2f)] [SerializeField] private float autoplayCheckSeconds = 1.5f;
        [Tooltip("불러오기가 이 시간(초)을 넘으면 실패로 보고 컷 방식으로 바꾼다")]
        [Min(1f)] [SerializeField] private float prepareTimeoutSeconds = 15f;
        [Range(0f, 1f)] [SerializeField] private float volume = 1f;

        [Header("컷 방식 (영상이 없을 때 대체)")]
        [Tooltip("컷 방식에서만 켜는 오브젝트들 (일러스트, 대사창)")]
        [SerializeField] private GameObject[] cutModeObjects;
        [SerializeField] private ImagePlaceholder illustration;
        [SerializeField] private TMP_Text narrationText;
        [Tooltip("대사창 우측 하단의 진행 안내 문구")]
        [SerializeField] private TMP_Text continueHint;

        [Header("문구")]
        [Tooltip("{0}=현재 컷 번호, {1}=전체 컷 수")]
        [SerializeField] private string continueText = "터치하여 계속 ▼";
        [SerializeField] private string lastCutText = "터치하여 시작 ▶";
        [Tooltip("이미지가 없을 때 플레이스홀더 라벨. {0}=컷 번호, {1}=연출 메모")]
        [SerializeField] private string placeholderFormat = "CUT {0:00} 일러스트\n<size=70%>{1}</size>";
        [SerializeField] private string saveFailTitle = "저장 실패";
        [SerializeField] private string saveFailBody = "진행 상황을 저장하지 못했어요.";
        [SerializeField] private string okLabel = "확인";

        private int index;
        private bool finishing;
        private RenderTexture target;
        private Coroutine videoRoutine;
        private bool userTapped;

        public override ScreenId Id => ScreenId.Prologue;
        private int Count => Ctx.Prologue != null ? Ctx.Prologue.Cuts.Count : 0;

        /// <summary>지금 영상으로 진행 중인지 (false = 컷 방식)</summary>
        public bool IsVideoMode { get; private set; }
        public VideoPlayer Player => videoPlayer;
        public string VideoFile { get => videoFile; set => videoFile = value; }

        /// <summary>StreamingAssets 기준 경로 → 재생 주소 (WebGL은 http 주소, 그 외는 파일 경로)</summary>
        public static string ResolveUrl(string relative)
        {
            if (string.IsNullOrWhiteSpace(relative)) return null;
            string root = Application.streamingAssetsPath;
            string path = relative.Replace('\\', '/').TrimStart('/');
            return root.Contains("://") ? root + "/" + path : Path.Combine(root, path);
        }

        public override void OnShow()
        {
            index = 0;
            finishing = false;
            string url = ResolveUrl(videoFile);
            bool canTry = videoPlayer != null && videoImage != null && url != null
                          && (url.Contains("://") || File.Exists(url));
            if (canTry) StartVideo(url);
            else
            {
                if (videoPlayer != null && !string.IsNullOrWhiteSpace(videoFile))
                    Debug.LogWarning($"[Prologue] 영상 파일이 없어 컷 방식으로 진행합니다: {url}");
                StartCuts();
            }
        }

        public override void OnHide() => StopVideo();

        private void OnDestroy() => StopVideo();

        // ---------------------------------------------------------------- 영상
        private void StartVideo(string url)
        {
            IsVideoMode = true;
            SetCutMode(false);
            if (videoLayer != null) videoLayer.SetActive(true);
            if (tapToPlay != null) tapToPlay.SetActive(false);
            if (loadingIndicator != null) loadingIndicator.SetActive(true);
            videoImage.enabled = false; // 첫 프레임 전에는 흰 화면 대신 검은 배경

            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = url;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            videoPlayer.SetDirectAudioVolume(0, volume);
            videoPlayer.errorReceived -= OnVideoError;
            videoPlayer.errorReceived += OnVideoError;
            videoPlayer.loopPointReached -= OnVideoEnd;
            videoPlayer.loopPointReached += OnVideoEnd;

            userTapped = false;
            if (videoRoutine != null) StopCoroutine(videoRoutine);
            videoRoutine = StartCoroutine(PrepareAndPlay());
        }

        private IEnumerator PrepareAndPlay()
        {
            videoPlayer.Prepare();
            float waited = 0f;
            while (!videoPlayer.isPrepared)
            {
                waited += Time.unscaledDeltaTime;
                if (waited > prepareTimeoutSeconds)
                {
                    Debug.LogWarning("[Prologue] 영상 준비 시간이 초과되어 컷 방식으로 진행합니다.");
                    FallbackToCuts();
                    yield break;
                }
                yield return null;
            }

            int w = Mathf.Max(2, (int)videoPlayer.width), h = Mathf.Max(2, (int)videoPlayer.height);
            if (target == null || target.width != w || target.height != h)
            {
                ReleaseTarget();
                target = new RenderTexture(w, h, 0) { name = "PrologueVideo" };
            }
            videoPlayer.targetTexture = target;
            videoImage.texture = target;
            if (videoAspect != null) videoAspect.aspectRatio = (float)w / h;

            videoPlayer.Play();
            // 첫 프레임이 나올 때까지 검은 화면 + '불러오는 중'. 브라우저(WebGL)는 소리 있는 자동 재생을 막을 수 있어서,
            // 일정 시간 안에 시작되지 않으면 '터치하여 재생'을 함께 띄운다 (재생이 시작되면 자동으로 숨김).
            float t = 0f, retry = 0f;
            while (videoPlayer.frame <= 0)
            {
                t += Time.unscaledDeltaTime;
                retry += Time.unscaledDeltaTime;
                // 준비는 끝났는데 일시정지 상태로 멈춰 있으면 다시 재생 요청 (포커스 전환 등으로 시작이 묻히는 경우 대비)
                if (retry > 0.5f && videoPlayer.isPaused && (userTapped || tapToPlay == null || !tapToPlay.activeSelf))
                {
                    retry = 0f;
                    videoPlayer.Play();
                }
#if UNITY_WEBGL && !UNITY_EDITOR
                if (!userTapped && t > autoplayCheckSeconds && tapToPlay != null && !tapToPlay.activeSelf) tapToPlay.SetActive(true);
#endif
                if (t > prepareTimeoutSeconds + autoplayCheckSeconds && !userTapped && (tapToPlay == null || !tapToPlay.activeSelf))
                {
                    Debug.LogWarning("[Prologue] 영상이 시작되지 않아 컷 방식으로 진행합니다.");
                    FallbackToCuts();
                    yield break;
                }
                yield return null;
            }
            if (tapToPlay != null) tapToPlay.SetActive(false);
            if (loadingIndicator != null) loadingIndicator.SetActive(false);
            videoImage.enabled = true;
            videoRoutine = null;
        }

        /// <summary>'터치하여 재생' 버튼 (프리팹에서 연결).</summary>
        public void OnClickTapToPlay()
        {
            if (!IsVideoMode || videoPlayer == null) return;
            userTapped = true;
            if (tapToPlay != null) tapToPlay.SetActive(false);
            videoPlayer.Play();
        }

        private void OnVideoEnd(VideoPlayer vp) => Finish();

        private void OnVideoError(VideoPlayer vp, string message)
        {
            Debug.LogWarning($"[Prologue] 영상 재생 오류, 컷 방식으로 진행합니다: {message}");
            FallbackToCuts();
        }

        private void FallbackToCuts()
        {
            if (finishing) return;
            StopVideo();
            StartCuts();
        }

        private void StopVideo()
        {
            if (videoRoutine != null) { StopCoroutine(videoRoutine); videoRoutine = null; }
            if (videoPlayer != null)
            {
                videoPlayer.errorReceived -= OnVideoError;
                videoPlayer.loopPointReached -= OnVideoEnd;
                if (videoPlayer.isPlaying || videoPlayer.isPrepared) videoPlayer.Stop();
                videoPlayer.targetTexture = null;
            }
            if (videoImage != null) videoImage.texture = null;
            ReleaseTarget();
        }

        private void ReleaseTarget()
        {
            if (target == null) return;
            target.Release();
            Destroy(target);
            target = null;
        }

        // ---------------------------------------------------------------- 컷 방식
        private void StartCuts()
        {
            IsVideoMode = false;
            if (videoLayer != null) videoLayer.SetActive(false);
            if (tapToPlay != null) tapToPlay.SetActive(false);
            if (loadingIndicator != null) loadingIndicator.SetActive(false);
            SetCutMode(true);
            index = 0;
            if (Count == 0)
            {
                Debug.LogWarning("[Prologue] 컷 데이터가 없어 건너뜁니다.");
                Finish();
                return;
            }
            Render();
        }

        private void SetCutMode(bool on)
        {
            if (cutModeObjects == null) return;
            foreach (var go in cutModeObjects)
                if (go != null && go.activeSelf != on) go.SetActive(on);
        }

        private void Render()
        {
            PrologueCut cut = Ctx.Prologue.Cuts[index];
            narrationText.text = cut.narration;
            illustration.SetSprite(cut.illustration, string.Format(placeholderFormat, index + 1, cut.placeholderNote));
            continueHint.text = index == Count - 1 ? lastCutText : continueText;
        }

        /// <summary>대사창(NarrationPanel) 클릭/터치 시 다음 컷으로 진행.</summary>
        public void OnClickNext()
        {
            if (IsVideoMode) return;
            if (index < Count - 1) { index++; Render(); }
            else Finish();
        }

        public void OnClickSkip() => Finish();

        private void Finish()
        {
            if (finishing) return;
            finishing = true;
            StopVideo();
            if (!Ctx.Save.CompletePrologue())
            {
                finishing = false;
                Ctx.Modal.Show(saveFailTitle, Ctx.Save.LastError ?? saveFailBody, okLabel, null);
                return;
            }
            Ctx.Router.Show(ScreenId.CharacterCreate);
        }
    }
}
