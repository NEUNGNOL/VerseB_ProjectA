using ProjectA.Platform;
using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>
    /// 이 RectTransform을 기기 Safe Area에 맞춘다. 주요 UI는 이 오브젝트 아래에 둔다.
    /// 배경처럼 화면 끝까지 채워야 하는 요소는 SafeArea 밖(형제)에 둔다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rt;
        private Rect lastApplied;

        private void Awake() => rt = (RectTransform)transform;

        private void OnEnable()
        {
            ScreenWatcher.Changed += Apply;
            Apply();
        }

        private void OnDisable() => ScreenWatcher.Changed -= Apply;

        public void Apply()
        {
            if (rt == null) rt = (RectTransform)transform;
            Rect sa = SafeAreaProvider.GetSafeArea();
            if (sa == lastApplied || Screen.width <= 0 || Screen.height <= 0) return;
            lastApplied = sa;

            Vector2 min = sa.position, max = sa.position + sa.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
