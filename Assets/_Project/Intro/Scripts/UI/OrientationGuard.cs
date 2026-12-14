using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>
    /// 세로 화면이면 "가로로 돌려 주세요" 안내를 덮어 입력을 막는다.
    /// 브라우저의 강제 회전(Screen Orientation Lock API)에 의존하지 않는다.
    /// </summary>
    public class OrientationGuard : MonoBehaviour
    {
        [SerializeField] private GameObject rotateOverlay;
        [Tooltip("가로/세로 비율이 이 값보다 작으면 세로로 판단")]
        [SerializeField] private float minLandscapeAspect = 1.0f;

        private void OnEnable()
        {
            ScreenWatcher.Changed += Evaluate;
            Evaluate();
        }

        private void OnDisable() => ScreenWatcher.Changed -= Evaluate;

        public void Evaluate()
        {
            if (rotateOverlay == null || Screen.height <= 0) return;
            bool portrait = (float)Screen.width / Screen.height < minLandscapeAspect;
            if (rotateOverlay.activeSelf != portrait) rotateOverlay.SetActive(portrait);
            if (portrait) rotateOverlay.transform.SetAsLastSibling();
        }
    }
}
