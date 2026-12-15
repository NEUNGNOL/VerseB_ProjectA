using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 밭 한 칸의 화면 (공통 프리팹 FarmField). 위치·크기는 Master(FieldDefinition)에서 받는다.
    /// - 잠긴 밭: Locked 타일맵 (Locked Tile 이미지 교체)
    /// - 배치 가능 강조: Highlight 타일맵 (Highlight Tile 이미지 교체, 색은 Highlight Color)
    /// - 작물: Crop SpriteRenderer (씨앗의 성장 단계 이미지, 없으면 Default Growth Sprites)
    /// 밭에는 속성이 없다.
    /// </summary>
    [RequireComponent(typeof(FarmField))]
    public class FarmFieldView : MonoBehaviour
    {
        [SerializeField] private Tilemap lockedTilemap;
        [Tooltip("잠긴 밭 이미지 (Tile 에셋)")]
        [SerializeField] private TileBase lockedTile;
        [SerializeField] private Tilemap highlightTilemap;
        [Tooltip("배치 가능 밭 강조 이미지 (Tile 에셋)")]
        [SerializeField] private TileBase highlightTile;
        [SerializeField] private Color highlightColor = new Color(1f, 0.92f, 0.35f, 0.75f);
        [Tooltip("강조 깜빡임 속도 (0 = 깜빡이지 않음)")]
        [Min(0f)] [SerializeField] private float highlightPulseSpeed = 3f;
        [SerializeField] private SpriteRenderer cropRenderer;
        [Tooltip("같은 작물 이미지를 함께 보여 줄 추가 자리 (밭 위 여러 포기). 위치는 Crop Offset 기준이 아니라 각자 놓인 자리")]
        [SerializeField] private List<SpriteRenderer> extraCropRenderers = new List<SpriteRenderer>();
        [Tooltip("씨앗에 성장 이미지가 없을 때 쓰는 기본 이미지 (0번 = 막 심음 → 마지막 = 수확 가능)")]
        [SerializeField] private List<Sprite> defaultGrowthSprites = new List<Sprite>();
        [Tooltip("펫이 서는 자리 (비우면 밭 가운데)")]
        [SerializeField] private Transform petAnchor;
        [Tooltip("밭 가운데에서 펫 자리까지 (월드 단위)")]
        [SerializeField] private Vector2 petOffset = new Vector2(-0.3f, -0.08f);
        [Tooltip("밭 가운데에서 작물 자리까지 (월드 단위)")]
        [SerializeField] private Vector2 cropOffset = new Vector2(0.18f, 0.04f);

        private FarmField field;
        private bool highlighted;

        public FarmField Field => field != null ? field : field = GetComponent<FarmField>();
        public string FieldId => Field.FieldId;
        public FieldDefinition Definition { get; private set; }
        public bool Highlighted => highlighted;
        public Vector3 Center => Field.CenterWorld;
        public Vector3 PetPosition => petAnchor != null ? petAnchor.position : Center + (Vector3)petOffset;
        public SpriteRenderer CropRenderer => cropRenderer;
        public bool LockedVisible => lockedTilemap != null && lockedTilemap.gameObject.activeSelf;

        public void Setup(FieldDefinition def)
        {
            Definition = def;
            name = "Field_" + def.fieldId.Replace("field_", "");
            Field.Configure(def.fieldId, def.displayName, def.cell, def.size);
            Paint(lockedTilemap, lockedTile);
            Paint(highlightTilemap, highlightTile);
            var c = Center;
            if (cropRenderer != null)
            {
                var old = cropRenderer.transform.position;
                cropRenderer.transform.position = new Vector3(c.x + cropOffset.x, c.y + cropOffset.y, old.z);
            }
            if (petAnchor != null) petAnchor.position = new Vector3(c.x + petOffset.x, c.y + petOffset.y, petAnchor.position.z);
        }

        private void Paint(Tilemap map, TileBase tile)
        {
            if (map == null) return;
            map.ClearAllTiles();
            var t = tile != null ? tile : Field.FieldTile;
            if (t == null) return;
            foreach (var cell in Field.Cells) map.SetTile(cell, t);
        }

        /// <summary>저장 상태대로 그린다 (잠금·작물 단계).</summary>
        public void Render(FarmContext ctx, FieldSave save)
        {
            bool unlocked = save != null && save.unlocked;
            if (lockedTilemap != null && lockedTilemap.gameObject.activeSelf == unlocked) lockedTilemap.gameObject.SetActive(!unlocked);
            if (cropRenderer == null) return;
            ApplyCrop(ctx, save, unlocked);
            foreach (var r in extraCropRenderers)
                if (r != null) { r.sprite = cropRenderer.sprite; r.enabled = cropRenderer.enabled; }
        }

        private void ApplyCrop(FarmContext ctx, FieldSave save, bool unlocked)
        {
            var state = FarmProductionService.EffectiveState(ctx, save);
            if (!unlocked || state == FieldState.Empty || state == FieldState.Reserved) { cropRenderer.enabled = false; return; }
            var seed = ctx.Seeds != null ? ctx.Seeds.Find(save.seedId) : null;
            IReadOnlyList<Sprite> stages = seed != null && seed.GrowthStageSprites.Count > 0 ? seed.GrowthStageSprites : defaultGrowthSprites;
            if (stages == null || stages.Count == 0) { cropRenderer.enabled = false; return; }
            int last = stages.Count - 1;
            int i = state == FieldState.Ready ? last : Mathf.Min(last - 1 < 0 ? 0 : last - 1, (int)(FarmProductionService.Progress(ctx, save) * last));
            cropRenderer.sprite = stages[Mathf.Clamp(i, 0, last)];
            cropRenderer.enabled = cropRenderer.sprite != null;
        }

        public void SetHighlight(bool on)
        {
            highlighted = on;
            if (highlightTilemap == null) return;
            highlightTilemap.gameObject.SetActive(on);
            highlightTilemap.color = highlightColor;
        }

        private void Update()
        {
            if (!highlighted || highlightTilemap == null || highlightPulseSpeed <= 0f) return;
            var c = highlightColor;
            c.a *= 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * highlightPulseSpeed));
            highlightTilemap.color = c;
        }

        public bool Contains(Vector3 world)
        {
            var grid = Field.Tilemap.layoutGrid;
            if (grid == null) return false;
            var cell = grid.WorldToCell(world);
            return Field.ContainsCell(new Vector3Int(cell.x, cell.y, 0));
        }
    }
}
