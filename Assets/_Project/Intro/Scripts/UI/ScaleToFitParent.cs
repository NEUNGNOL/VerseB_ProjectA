using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>
    /// 고정 크기 패널(팝업 등)이 부모(Safe Area)보다 크면 비율을 유지한 채 축소한다.
    /// 매우 납작한 화면(주소창이 보이는 가로 모드 등)에서도 잘리지 않게 한다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ScaleToFitParent : MonoBehaviour
    {
        [SerializeField] private float margin = 16f;

        private void OnEnable()
        {
            ScreenWatcher.Changed += Fit;
            Fit();
        }

        private void OnDisable() => ScreenWatcher.Changed -= Fit;

        private void OnRectTransformDimensionsChange()
        {
            // 부모 크기 변화(SafeArea 적용 등) 대응. 자신의 크기 변화는 scale만 바꾸므로 재귀하지 않는다.
            if (isActiveAndEnabled) Fit();
        }

        public void Fit()
        {
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            if (parent == null) return;
            Vector2 size = rt.rect.size;
            Vector2 avail = parent.rect.size - new Vector2(margin * 2, margin * 2);
            if (size.x <= 0 || size.y <= 0 || avail.x <= 0 || avail.y <= 0) return;
            float s = Mathf.Min(1f, avail.x / size.x, avail.y / size.y);
            if (!Mathf.Approximately(rt.localScale.x, s)) rt.localScale = new Vector3(s, s, 1f);
        }
    }
}
