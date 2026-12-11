using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 월드를 누르는 투명한 전체 화면 영역 (FarmCanvas 맨 아래). 터치·마우스를 모두 받아 FarmPageController에 전달한다.
    /// HUD 버튼과 팝업은 이 위에 있어서, 버튼이나 팝업을 누를 때는 농장이 반응하지 않는다.
    /// </summary>
    public class FarmInputArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private FarmPageController controller;
        private int pointerId = int.MinValue;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointerId != int.MinValue) return; // 두 번째 손가락은 무시
            pointerId = e.pointerId;
            controller.PointerDown(e.position);
        }

        public void OnBeginDrag(PointerEventData e) { }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == pointerId) controller.PointerDrag(e.position);
        }

        public void OnEndDrag(PointerEventData e) { }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            pointerId = int.MinValue;
            controller.PointerUp(e.position);
        }

        private void OnDisable() => pointerId = int.MinValue;
    }
}
