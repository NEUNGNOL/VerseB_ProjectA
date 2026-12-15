using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.CustomerNotes
{
    /// <summary>내용 높이만큼 늘어나다가 최대 높이에 닿으면 멈춘다. 넘친 내용은 ScrollRect로 본다.</summary>
    [ExecuteAlways]
    public class CappedScrollHeight : MonoBehaviour, ILayoutElement
    {
        [SerializeField] private RectTransform content;
        [Min(0f)] [SerializeField] private float maxHeight = 230f;

        public float minWidth => -1;
        public float preferredWidth => -1;
        public float flexibleWidth => -1;
        public float minHeight => preferredHeight;
        public float preferredHeight => content != null ? Mathf.Min(LayoutUtility.GetPreferredHeight(content), maxHeight) : -1;
        public float flexibleHeight => -1;
        public int layoutPriority => 2;

        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }

        private void OnValidate() => LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
    }
}
