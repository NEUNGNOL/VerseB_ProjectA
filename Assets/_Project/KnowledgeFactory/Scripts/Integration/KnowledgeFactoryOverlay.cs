using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace ProjectA.Knowledge
{
    /// <summary>
    /// 다른 씬(레스토랑 등)을 그대로 둔 채 지식 팩토리 씬을 그 위에 띄운다(Additive).
    /// 닫으면 지식 팩토리만 내려가므로 원래 씬의 진행 상태는 바뀌지 않는다.
    /// </summary>
    public static class KnowledgeFactoryOverlay
    {
        private const string SceneName = "KnowledgeFactoryScene";
        private const int SortingOrder = 100; // 원래 씬의 Canvas보다 위

        private static bool closing;

        public static bool IsOpen { get; private set; }
        /// <summary>처음 선택할 종족. 비어 있으면 첫 번째 종족.</summary>
        internal static string StartRaceId { get; private set; }

        /// <summary>띄워 둔 지식 팩토리에서 해금했을 때. 인자는 종족 ID.</summary>
        public static event Action<string> KnowledgeChanged;
        public static event Action Closed;

        /// <summary>열었으면 true. 이미 열려 있거나 씬이 Build Settings에 없으면 false.</summary>
        public static bool Open(string raceId)
        {
            if (IsOpen) return false;
            if (!Application.CanStreamedLevelBeLoaded(SceneName))
            {
                Debug.LogWarning($"[지식 팩토리] {SceneName}이 Build Settings에 없어 열 수 없어요.");
                return false;
            }
            IsOpen = true;
            closing = false;
            StartRaceId = raceId;
            SceneManager.sceneLoaded += OnLoaded;
            SceneManager.sceneUnloaded += OnUnloaded;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            return true;
        }

        /// <summary>띄운 상태였다면 닫고 true. 로비에서 씬으로 들어온 경우는 false.</summary>
        internal static bool TryClose()
        {
            if (!IsOpen) return false;
            if (!closing)
            {
                closing = true;
                SceneManager.UnloadSceneAsync(SceneName);
            }
            return true;
        }

        internal static void NotifyChanged(string raceId)
        {
            if (IsOpen) KnowledgeChanged?.Invoke(raceId);
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != SceneName) return;
            SceneManager.sceneLoaded -= OnLoaded;
            foreach (var root in scene.GetRootGameObjects())
            {
                // 카메라·소리·입력은 원래 씬의 것을 계속 쓴다
                if (root.GetComponent<Camera>() != null || root.GetComponent<EventSystem>() != null) root.SetActive(false);
                if (root.TryGetComponent(out Canvas canvas)) canvas.sortingOrder = SortingOrder;
            }
        }

        private static void OnUnloaded(Scene scene)
        {
            if (scene.name != SceneName) return;
            Reset();
            Closed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Reset();
            KnowledgeChanged = null;
            Closed = null;
        }

        private static void Reset()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneUnloaded -= OnUnloaded;
            IsOpen = closing = false;
            StartRaceId = null;
        }
    }
}
