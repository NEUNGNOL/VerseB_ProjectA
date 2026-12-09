using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// GridLayoutGroup 칸 크기를 영역에 맞춰 자동 계산한다 (열 × 행 고정, 카드 비율 유지).
    /// 화면 비율이 바뀌어도 4×3 카드가 영역 밖으로 나가거나 겹치지 않게 한다.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(GridLayoutGroup))]
    public class FitGridCells : MonoBehaviour
    {
        [Min(1)] [SerializeField] private int columns = 4;
        [Min(1)] [SerializeField] private int rows = 3;
        [Tooltip("카드 가로/세로 비율")]
        [Min(0.1f)] [SerializeField] private float cellAspect = 0.72f;

        private GridLayoutGroup grid;
        private Vector2 lastSize = new Vector2(-1, -1);

        public int Columns => columns;
        public int Rows => rows;
        public int PerPage => columns * rows;

        private void OnEnable() => Fit();
        private void OnRectTransformDimensionsChange() => Fit();

        public void Fit()
        {
            if (grid == null) grid = GetComponent<GridLayoutGroup>();
            var rt = (RectTransform)transform;
            Vector2 size = rt.rect.size;
            if (size == lastSize || size.x <= 0 || size.y <= 0) return;
            lastSize = size;

            float w = (size.x - grid.padding.horizontal - grid.spacing.x * (columns - 1)) / columns;
            float h = (size.y - grid.padding.vertical - grid.spacing.y * (rows - 1)) / rows;
            if (w <= 0 || h <= 0) return;
            if (w / h > cellAspect) w = h * cellAspect; else h = w / cellAspect;
            grid.cellSize = new Vector2(Mathf.Floor(w), Mathf.Floor(h));
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
        }
    }
}
