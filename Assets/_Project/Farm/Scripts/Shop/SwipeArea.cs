using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectA.Farm
{
    /// <summary>
    /// 좌우 스와이프 감지 (모바일 터치·PC 마우스 드래그 모두).
    /// 카드(Button)는 드래그를 처리하지 않아서 카드 위에서 밀어도 이 영역으로 전달된다.
    /// 끌기 시작하면 Unity가 해당 카드 클릭을 취소하므로 밀다가 잘못 선택되지 않는다.
    /// </summary>
    public class SwipeArea : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Tooltip("이 영역 너비 대비 이만큼 이상 밀어야 페이지가 넘어간다 (0~1)")]
        [Range(0.02f, 0.5f)] [SerializeField] private float thresholdRatio = 0.12f;

        private Vector2 start;
        private bool dragging;

        /// <summary>왼쪽으로 밀기 = 다음 페이지.</summary>
        public event Action SwipedLeft;
        /// <summary>오른쪽으로 밀기 = 이전 페이지.</summary>
        public event Action SwipedRight;

        public void OnBeginDrag(PointerEventData e) { start = e.position; dragging = true; }
        public void OnDrag(PointerEventData e) { }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;
            Vector2 delta = e.position - start;
            if (Mathf.Abs(delta.x) < Mathf.Abs(delta.y)) return; // 세로로 민 건 무시
            float width = ((RectTransform)transform).rect.width;
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            if (Mathf.Abs(delta.x) < width * scale * thresholdRatio) return;
            if (delta.x < 0) SwipedLeft?.Invoke(); else SwipedRight?.Invoke();
        }
    }
}
