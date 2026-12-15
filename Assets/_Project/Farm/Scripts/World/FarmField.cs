using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ProjectA.Farm
{
    /// <summary>
    /// 밭(재배 영역) 하나. 아이소메트릭 Grid 위의 칸 범위(시작 칸 + 크기)로 정의한다.
    /// - Inspector에서 Origin / Size를 바꾸면 에디터에서 밭 타일이 다시 칠해진다.
    /// - 밭 이미지는 Field Tile(Tile 에셋)의 Sprite를 바꾸면 된다.
    /// - 밭에는 속성이 없다. 씨앗 심기·작물·펫 배치는 아직 없고, 나중에 Cells / GetCellCenterWorld로 칸 위치를 쓴다.
    /// 실행 중에는 타일을 다시 칠하지 않는다 (에디터에서 칠한 그대로 저장됨).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Tilemap))]
    public class FarmField : MonoBehaviour
    {
        [Tooltip("밭 고유 ID (나중에 저장 데이터가 이 ID로 밭을 찾는다). 한 번 정하면 바꾸지 마세요")]
        [SerializeField] private string fieldId = "field_01";
        [Tooltip("밭 이름 (기획 확인용)")]
        [SerializeField] private string displayName = "밭";
        [Tooltip("밭이 시작하는 칸 (Grid 좌표)")]
        [SerializeField] private Vector2Int origin;
        [Tooltip("밭 크기 (칸 수)")]
        [SerializeField] private Vector2Int size = new Vector2Int(3, 3);
        [Tooltip("밭 한 칸에 칠할 타일 (이미지를 바꾸려면 이 Tile 에셋의 Sprite를 교체)")]
        [SerializeField] private TileBase fieldTile;

        private Tilemap tilemap;

        public string FieldId => fieldId;
        public string DisplayName => displayName;
        public Vector2Int Origin => origin;
        public Vector2Int Size => size;
        public Tilemap Tilemap => tilemap != null ? tilemap : tilemap = GetComponent<Tilemap>();

        /// <summary>밭에 속한 칸들 (Grid 좌표).</summary>
        public IEnumerable<Vector3Int> Cells
        {
            get
            {
                for (int y = 0; y < size.y; y++)
                for (int x = 0; x < size.x; x++)
                    yield return new Vector3Int(origin.x + x, origin.y + y, 0);
            }
        }

        public bool ContainsCell(Vector3Int cell) =>
            cell.x >= origin.x && cell.x < origin.x + size.x && cell.y >= origin.y && cell.y < origin.y + size.y;

        /// <summary>칸 가운데의 월드 좌표 (작물·펫을 놓을 자리).</summary>
        public Vector3 GetCellCenterWorld(Vector3Int cell) => Tilemap.GetCellCenterWorld(cell);

        /// <summary>밭 전체의 가운데 월드 좌표.</summary>
        public Vector3 CenterWorld
        {
            get
            {
                var a = Tilemap.GetCellCenterWorld(new Vector3Int(origin.x, origin.y, 0));
                var b = Tilemap.GetCellCenterWorld(new Vector3Int(origin.x + size.x - 1, origin.y + size.y - 1, 0));
                return (a + b) * 0.5f;
            }
        }

        /// <summary>Master 데이터(밭 위치·크기)로 밭을 정한다. 바뀐 경우에만 다시 칠한다.</summary>
        public void Configure(string id, string newName, Vector2Int newOrigin, Vector2Int newSize)
        {
            fieldId = id;
            displayName = newName;
            newSize = Vector2Int.Max(newSize, Vector2Int.one);
            bool moved = origin != newOrigin || size != newSize;
            origin = newOrigin;
            size = newSize;
            if (moved || !IsPainted()) Repaint();
        }

        public TileBase FieldTile => fieldTile;

        /// <summary>Origin/Size대로 타일을 다시 칠한다 (에디터 전용으로 쓰는 걸 권장).</summary>
        [ContextMenu("밭 타일 다시 칠하기")]
        public void Repaint()
        {
            var map = Tilemap;
            map.ClearAllTiles();
            if (fieldTile == null || size.x <= 0 || size.y <= 0) return;
            foreach (var cell in Cells) map.SetTile(cell, fieldTile);
        }

        /// <summary>지금 칠해진 타일이 Origin/Size와 같은지 (같으면 다시 칠하지 않아 씬이 괜히 바뀌지 않음).</summary>
        public bool IsPainted()
        {
            var map = Tilemap;
            int expected = fieldTile == null ? 0 : size.x * size.y;
            int count = 0;
            foreach (var pos in map.cellBounds.allPositionsWithin)
            {
                var t = map.GetTile(pos);
                if (t == null) continue;
                if (t != fieldTile || !ContainsCell(pos)) return false;
                count++;
            }
            return count == expected;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            size = Vector2Int.Max(size, Vector2Int.one);
            if (Application.isPlaying) return;
            // OnValidate 안에서는 타일을 바로 바꿀 수 없어서 한 프레임 뒤에 칠한다.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null || Application.isPlaying || IsPainted()) return;
                Repaint();
            };
        }
#endif
    }
}
