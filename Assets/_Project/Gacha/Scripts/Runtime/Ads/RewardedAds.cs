using System;
using System.Collections;
using Gacha.Core;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Gacha.Ads
{
    /// <summary>
    /// 보상형 광고를 띄우고 결과를 한 번만 돌려준다.
    ///
    /// - 에디터: 가짜 광고 (EditorFakeDelay초 뒤 EditorFakeResult). 개발 메뉴에서 결과를 바꿀 수 있다.
    /// - WebGL 빌드: RewardedAds.jslib → 웹 페이지의 window.ProjectARewardedAd.show(placementId).
    ///   페이지에 그 함수가 없으면 NotReady ("준비 중"). Verse8 편집창에서 그 함수 안에 Verse8 광고를 붙인다
    ///   (WebBridge/RewardedAdBridge.js, WebBridge/README.md).
    /// - 그 밖의 플랫폼: NotReady (광고 연결 없음).
    ///
    /// 안정성:
    /// - 한 번에 광고 1개. 보는 중에 또 부르면 바로 NotReady.
    /// - 요청마다 번호를 붙여, 늦게 오거나 두 번 온 결과는 버린다 → 보상이 두 번 나가지 않는다.
    /// - timeoutSeconds 안에 결과가 없으면 Failed로 끝낸다 (버튼이 잠긴 채 남지 않게).
    /// - 결과는 항상 메인 스레드에서 콜백한다 (SendMessage · 코루틴).
    /// - 보는 동안 게임 소리를 끈다.
    /// </summary>
    public sealed class RewardedAds : MonoBehaviour
    {
        /// <summary>jslib가 SendMessage로 찾는 게임오브젝트 이름.</summary>
        public const string ReceiverName = "ProjectARewardedAds";

        /// <summary>결과가 이 시간(초, 실제 시간) 안에 안 오면 Failed.</summary>
        public static float TimeoutSeconds = 90f;

#if UNITY_EDITOR
        /// <summary>에디터 가짜 광고의 결과 (개발 메뉴에서 바꾼다).</summary>
        public static AdShowResult EditorFakeResult = AdShowResult.Completed;
        public static float EditorFakeDelay = 1.5f;
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void ProjectARewardedAd_Show(string placementId, string receiver, int requestId);
#endif

        private static RewardedAds instance;

        private int requestId;
        private Action<AdShowResult> pending;
        private Coroutine timeoutRoutine;
        private bool audioPausedBefore;

        /// <summary>광고를 보는 중인지.</summary>
        public static bool IsShowing => instance != null && instance.pending != null;

        /// <summary>
        /// 광고를 띄운다. done은 반드시 한 번, 메인 스레드에서 불린다.
        /// 광고를 끝까지 본 경우에만 AdShowResult.Completed.
        /// </summary>
        public static void Show(string placementId, Action<AdShowResult> done)
        {
            if (done == null) return;
            var host = GetOrCreate();
            if (host.pending != null)
            {
                Debug.LogWarning("[RewardedAds] 이미 광고를 보는 중이에요.");
                done(AdShowResult.NotReady);
                return;
            }
            host.Begin(placementId ?? "", done);
        }

        private static RewardedAds GetOrCreate()
        {
            if (instance != null) return instance;
            var go = new GameObject(ReceiverName);
            DontDestroyOnLoad(go);
            instance = go.AddComponent<RewardedAds>();
            return instance;
        }

        private void Begin(string placementId, Action<AdShowResult> done)
        {
            requestId++;
            pending = done;
            audioPausedBefore = AudioListener.pause;
            AudioListener.pause = true;
            timeoutRoutine = StartCoroutine(Timeout(requestId));
            Debug.Log($"[RewardedAds] 광고 요청 #{requestId} ({placementId})");

#if UNITY_EDITOR
            StartCoroutine(EditorFake(requestId));
#elif UNITY_WEBGL
            try
            {
                ProjectARewardedAd_Show(placementId, ReceiverName, requestId);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RewardedAds] 광고를 부르지 못했어요: {e.Message}");
                Finish(requestId, AdShowResult.Failed);
            }
#else
            Finish(requestId, AdShowResult.NotReady);
#endif
        }

#if UNITY_EDITOR
        private IEnumerator EditorFake(int id)
        {
            yield return new WaitForSecondsRealtime(EditorFakeDelay);
            Finish(id, EditorFakeResult);
        }
#endif

        private IEnumerator Timeout(int id)
        {
            yield return new WaitForSecondsRealtime(TimeoutSeconds);
            timeoutRoutine = null;
            if (id == requestId && pending != null) Debug.LogWarning($"[RewardedAds] 광고 #{id} 결과가 {TimeoutSeconds}초 동안 오지 않았어요.");
            Finish(id, AdShowResult.Failed);
        }

        /// <summary>jslib가 SendMessage로 부른다. 값: "요청번호|결과" (completed / skipped / notready / failed).</summary>
        public void OnAdResult(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            int bar = message.IndexOf('|');
            if (bar <= 0 || !int.TryParse(message.Substring(0, bar), out int id))
            {
                Debug.LogWarning($"[RewardedAds] 알 수 없는 광고 결과: {message}");
                return;
            }
            Finish(id, Parse(message.Substring(bar + 1)));
        }

        /// <summary>브리지가 돌려준 글자를 결과로. 모르는 값은 보상이 없는 Failed.</summary>
        public static AdShowResult Parse(string value)
        {
            switch ((value ?? "").Trim().ToLowerInvariant())
            {
                case "completed": return AdShowResult.Completed;
                case "skipped": return AdShowResult.Skipped;
                case "notready":
                case "unavailable": return AdShowResult.NotReady;
                default: return AdShowResult.Failed;
            }
        }

        // 지금 요청의 첫 결과만 받는다. 지난 요청 · 두 번째 결과는 버린다.
        private void Finish(int id, AdShowResult result)
        {
            if (id != requestId || pending == null)
            {
                Debug.Log($"[RewardedAds] 지난 광고 결과는 버려요: #{id} {result}");
                return;
            }

            var done = pending;
            pending = null;
            if (timeoutRoutine != null)
            {
                StopCoroutine(timeoutRoutine);
                timeoutRoutine = null;
            }
            AudioListener.pause = audioPausedBefore;
            Debug.Log($"[RewardedAds] 광고 #{id} 결과: {result}");

            try { done(result); }
            catch (Exception e) { Debug.LogException(e); }
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            if (pending != null) AudioListener.pause = audioPausedBefore;
            pending = null;
        }
    }
}
