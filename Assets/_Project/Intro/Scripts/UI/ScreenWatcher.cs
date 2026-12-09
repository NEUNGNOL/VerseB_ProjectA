using System;
using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>
    /// 루트 Canvas에 붙어 화면 크기 변화(회전·브라우저 리사이즈)를 감지해 이벤트로 알린다.
    /// 매 프레임 Update로 폴링하지 않는다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ScreenWatcher : MonoBehaviour
    {
        public static event Action Changed;

        private int lastW = -1, lastH = -1;

        private void OnEnable() => Check();

        private void OnRectTransformDimensionsChange() => Check();

        private void Check()
        {
            if (Screen.width == lastW && Screen.height == lastH) return;
            lastW = Screen.width;
            lastH = Screen.height;
            Changed?.Invoke();
            // 브라우저는 회전 직후 safe-area 값이 늦게 갱신될 수 있어 한 번 더 알린다.
            if (isActiveAndEnabled) { CancelInvoke(nameof(Raise)); Invoke(nameof(Raise), 0.3f); }
        }

        private void Raise() => Changed?.Invoke();
    }
}
