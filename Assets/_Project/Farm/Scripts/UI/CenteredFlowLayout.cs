using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 자식을 같은 크기 칸으로 가로로 나란히 놓고, 한 줄에 다 안 들어가면 다음 줄로 넘긴다.
    /// GridLayoutGroup과 달리 줄마다(마지막 줄 포함) 가운데 정렬된다. (획득 카드 목록용)
    /// 칸 크기·간격·한 줄 최대 개수는 Inspector에서 바꾼다.
    /// </summary>
    [AddComponentMenu("Layout/Centered Flow Layout (ProjectA)")]
    public class CenteredFlowLayout : LayoutGroup
    {
        [SerializeField] private Vector2 cellSize = new Vector2(200, 240);
        [SerializeField] private Vector2 spacing = new Vector2(28, 28);
        [Tooltip("한 줄 최대 개수 (0 = 너비에 맞춰 자동)")]
        [Min(0)] [SerializeField] private int maxPerRow = 0;

        public Vector2 CellSize { get => cellSize; set { cellSize = value; SetDirty(); } }
        public int MaxPerRow { get => maxPerRow; set { maxPerRow = Mathf.Max(0, value); SetDirty(); } }

        /// <summary>현재 너비에서 한 줄에 들어가는 개수</summary>
        public int PerRow
        {
            get
            {
                float width = rectTransform.rect.width - padding.horizontal;
                int fit = Mathf.Max(1, Mathf.FloorToInt((width + spacing.x) / (cellSize.x + spacing.x)));
                return maxPerRow > 0 ? Mathf.Min(fit, maxPerRow) : fit;
            }
        }

        public int RowCount => rectChildren.Count == 0 ? 0 : Mathf.CeilToInt(rectChildren.Count / (float)PerRow);

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            float min = padding.horizontal + cellSize.x;
            int n = maxPerRow > 0 ? Mathf.Min(maxPerRow, rectChildren.Count) : rectChildren.Count;
            float pref = padding.horizontal + n * cellSize.x + Mathf.Max(0, n - 1) * spacing.x;
            SetLayoutInputForAxis(min, Mathf.Max(min, pref), -1, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            int rows = RowCount;
            float h = padding.vertical + rows * cellSize.y + Mathf.Max(0, rows - 1) * spacing.y;
            SetLayoutInputForAxis(h, h, -1, 1);
        }

        public override void SetLayoutHorizontal() => Place();
        public override void SetLayoutVertical() => Place();

        private void Place()
        {
            int count = rectChildren.Count;
            if (count == 0) return;
            int perRow = PerRow;
            int rows = Mathf.CeilToInt(count / (float)perRow);
            float blockH = rows * cellSize.y + (rows - 1) * spacing.y;
            float startY = GetStartOffset(1, blockH);
            float innerW = rectTransform.rect.width - padding.horizontal;
            for (int i = 0; i < count; i++)
            {
                int row = i / perRow, col = i % perRow;
                int inRow = Mathf.Min(perRow, count - row * perRow);
                float rowW = inRow * cellSize.x + (inRow - 1) * spacing.x;
                float x = padding.left + (innerW - rowW) * 0.5f + col * (cellSize.x + spacing.x);
                float y = startY + row * (cellSize.y + spacing.y);
                SetChildAlongAxis(rectChildren[i], 0, x, cellSize.x);
                SetChildAlongAxis(rectChildren[i], 1, y, cellSize.y);
            }
        }
    }
}
