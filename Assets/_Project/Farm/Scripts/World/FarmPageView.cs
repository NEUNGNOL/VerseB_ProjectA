using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 페이지 하나 (공통 프리팹 FarmPage). 지형·밭·장식물·펫이 모두 이 아래에 있어서 페이지를 옮기면 함께 움직인다.
    /// 밭은 Master(FarmPageData의 밭 목록)대로 만들고 위치를 맞춘다. 화면 표시만 맡고 재배 데이터는 갖지 않는다.
    /// </summary>
    public class FarmPageView : MonoBehaviour
    {
        [SerializeField] private Grid grid;
        [Tooltip("지형 받침 이미지 (페이지 Master에 Terrain Sprite가 있으면 그걸로 바꿈)")]
        [SerializeField] private SpriteRenderer terrainRenderer;
        [SerializeField] private Transform fieldRoot;
        [SerializeField] private Transform decorationsRoot;
        [SerializeField] private Transform petRoot;
        [Tooltip("밭 공통 프리팹 (Master에 있는데 씬에 없는 밭을 만들 때 사용)")]
        [SerializeField] private FarmFieldView fieldPrefab;
        [Tooltip("펫 공통 프리팹")]
        [SerializeField] private FarmPetView petPrefab;

        private readonly List<FarmFieldView> fields = new List<FarmFieldView>();
        private readonly Dictionary<string, FarmPetView> pets = new Dictionary<string, FarmPetView>();

        public Grid Grid => grid;
        public FarmPageData Data { get; private set; }
        public IReadOnlyList<FarmFieldView> Fields => fields;
        public IEnumerable<FarmPetView> PetViews => pets.Values;
        public Transform DecorationsRoot => decorationsRoot;

        public void Bind(FarmPageData data)
        {
            Data = data;
            name = "FarmPage_" + (data != null ? data.PageId : "empty");
            if (data == null) return;
            if (terrainRenderer != null && data.TerrainSprite != null) terrainRenderer.sprite = data.TerrainSprite;
            if (decorationsRoot != null && decorationsRoot.childCount == 0 && data.DecorationsPrefab != null)
            {
                var decor = Instantiate(data.DecorationsPrefab, decorationsRoot);
                decor.name = data.DecorationsPrefab.name;
                // 새로 만든 장식은 이 페이지 Grid의 칸에 맞춘다 (씬에 미리 놓인 장식은 놓인 위치 그대로)
                foreach (var g in decor.GetComponentsInChildren<FarmGridObject>(true)) g.Snap();
            }
            SyncFields();
        }

        /// <summary>Master의 밭 목록에 맞춰 밭을 만들거나 위치를 맞춘다 (없어진 밭은 숨김).</summary>
        public void SyncFields()
        {
            fields.Clear();
            var existing = fieldRoot.GetComponentsInChildren<FarmFieldView>(true).ToList();
            foreach (var def in Data.Fields)
            {
                if (def == null) continue;
                var view = existing.FirstOrDefault(v => v.FieldId == def.fieldId);
                if (view == null && fieldPrefab != null)
                {
                    view = existing.FirstOrDefault(v => !Data.Fields.Any(d => d != null && d.fieldId == v.FieldId));
                    if (view == null) view = Instantiate(fieldPrefab, fieldRoot);
                }
                if (view == null) continue;
                existing.Remove(view);
                view.gameObject.SetActive(true);
                view.Setup(def);
                fields.Add(view);
            }
            foreach (var leftover in existing) leftover.gameObject.SetActive(false);
        }

        public FarmFieldView FindField(string fieldId) => fields.FirstOrDefault(f => f.FieldId == fieldId);

        public FarmFieldView FieldAtWorld(Vector3 world) => fields.FirstOrDefault(f => f.Contains(world));

        /// <summary>이 페이지 밭에 배치된 펫만 보여 준다 (배치하지 않은 펫은 농장에 나타나지 않음).</summary>
        public void RenderFields(FarmContext ctx)
        {
            var wanted = new HashSet<string>();
            foreach (var view in fields)
            {
                var save = ctx.Field(view.FieldId);
                view.Render(ctx, save);
                if (save == null || !save.HasPet || petPrefab == null) continue;
                wanted.Add(save.petInstanceId);
                if (!pets.TryGetValue(save.petInstanceId, out var pv) || pv == null)
                {
                    pv = Instantiate(petPrefab, petRoot);
                    pets[save.petInstanceId] = pv;
                }
                var info = ctx.PetInfo(ctx.GetPet(save.petInstanceId));
                pv.Setup(save.petInstanceId, info);
                // 감정·작업 연출: 재배 중이면 작업(좋아함 신남·싫어함 시무룩), 수확 완료·빈 밭·씨앗 부족이면 대기
                var seed = ctx.Seeds != null && save.HasSeed ? ctx.Seeds.Find(save.seedId) : null;
                pv.SetMood(FarmPetMood.Decide(FarmProductionService.EffectiveState(ctx, save), seed, info));
                var p = view.PetPosition;
                pv.transform.position = new Vector3(p.x, p.y, pv.transform.position.z);
            }
            foreach (var id in pets.Keys.Where(k => !wanted.Contains(k)).ToList())
            {
                if (pets[id] != null) Destroy(pets[id].gameObject);
                pets.Remove(id);
            }
        }
    }
}
