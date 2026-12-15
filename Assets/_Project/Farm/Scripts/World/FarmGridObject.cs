using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 아이소메트릭 Grid의 칸 좌표에 맞춰 놓이는 오브젝트 (펫·장식 등).
    /// Inspector의 Cell 값을 바꾸면 에디터에서 위치가 칸에 맞춰진다. Snap To Grid를 끄면 자유롭게 옮길 수 있다.
    /// 실행 중에는 위치를 바꾸지 않는다 (에디터에서 놓은 위치 그대로).
    /// 나중에 펫 배치 기능이 이 Cell 값을 쓴다.
    /// </summary>
    [ExecuteAlways]
    public class FarmGridObject : MonoBehaviour
    {
        [Tooltip("기준 Grid (비우면 부모에서 찾음)")]
        [SerializeField] private Grid grid;
        [Tooltip("놓일 칸 좌표. 소수도 가능 (예: 4.5 = 두 칸 사이)")]
        [SerializeField] private Vector2 cell;
        [Tooltip("켜면 Cell 값에 맞춰 위치를 정한다")]
        [SerializeField] private bool snapToGrid = true;
        [Tooltip("칸 가운데에서 더 옮길 양 (월드 단위)")]
        [SerializeField] private Vector2 offset;

        public Vector2 Cell => cell;
        public Grid Grid => grid != null ? grid : grid = FindGrid();

        private Grid FindGrid()
        {
            var g = GetComponentInParent<Grid>();
            if (g != null) return g;
            // 농장 페이지 안의 장식·펫은 그 페이지의 Grid를 쓴다 (페이지가 여러 개라 씬 전체에서 찾으면 안 됨)
            var page = GetComponentInParent<FarmPageView>();
            if (page != null && page.Grid != null) return page.Grid;
            return FindObjectOfType<Grid>();
        }

        /// <summary>칸 좌표(소수 가능)의 가운데 월드 좌표.</summary>
        public static Vector3 CellToWorldCenter(Grid grid, Vector2 cell)
        {
            Vector3 local = grid.CellToLocalInterpolated(new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0));
            return grid.transform.TransformPoint(local);
        }

        [ContextMenu("칸 위치로 맞추기")]
        public void Snap()
        {
            var g = Grid;
            if (g == null || !snapToGrid) return;
            var p = CellToWorldCenter(g, cell) + (Vector3)offset;
            var target = new Vector3(p.x, p.y, transform.position.z);
            if ((transform.position - target).sqrMagnitude > 1e-8f) transform.position = target;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            UnityEditor.EditorApplication.delayCall += () => { if (this != null && !Application.isPlaying) Snap(); };
        }
#endif
    }
}
