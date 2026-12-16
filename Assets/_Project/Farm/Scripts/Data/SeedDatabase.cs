using System.Collections.Generic;
using Gacha.Core;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 전체 씨앗 Master 데이터 목록. 씨앗 상점과 농장이 같은 에셋을 참조한다.
    /// - 씨앗 추가: 씨앗 에셋을 만들고 Seeds 목록에 넣으면 상점 카드·페이지 수가 자동으로 바뀐다.
    /// - 상점 순서: 각 씨앗의 Display Order (같으면 이 목록 순서).
    /// - 판매 중지: 씨앗의 Is Visible을 끈다 (목록에서 빼거나 에셋을 지우는 것보다 안전).
    /// 팀 공통 MasterDatabase와 아직 합의 전이라 M3 전용으로 따로 둔다 (같은 MasterDataEntry 베이스 사용).
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Farm/Seed Database", fileName = "SeedDatabase")]
    public class SeedDatabase : ScriptableObject
    {
        [SerializeField] private List<SeedData> seeds = new List<SeedData>();

        private Dictionary<string, SeedData> lookup;

        /// <summary>등록된 모든 씨앗 (숨김 포함, 목록 순서).</summary>
        public IReadOnlyList<SeedData> Seeds => seeds;

        /// <summary>ID로 씨앗을 찾는다. 없으면 null (예: 데이터에서 지운 씨앗).</summary>
        public SeedData Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (lookup == null) BuildLookup();
            return lookup.TryGetValue(id, out var s) ? s : null;
        }

        /// <summary>이 펫 일(예: 감자 농사)로 키우는 씨앗. 없으면 null (조리처럼 농사가 아닌 일 포함).</summary>
        public SeedData FindByWork(PetWork work)
        {
            if (work == PetWork.None) return null;
            foreach (var s in seeds)
                if (s != null && s.FarmWork == work) return s;
            return null;
        }

        /// <summary>상점에 보여 줄 씨앗: 노출 켜짐 + 표시 순서대로. 빈 칸·ID 없는 항목·중복 ID는 뺀다.</summary>
        public List<SeedData> GetShopSeeds() => Sorted(true);

        /// <summary>표시 순서대로 정렬한 전체 씨앗 (숨김 포함). 씨앗 가방처럼 이미 가진 씨앗을 보여 줄 때 쓴다.</summary>
        public List<SeedData> GetAllSorted() => Sorted(false);

        private List<SeedData> Sorted(bool visibleOnly)
        {
            var list = new List<(SeedData seed, int index)>();
            var seen = new HashSet<string>();
            for (int i = 0; i < seeds.Count; i++)
            {
                var s = seeds[i];
                if (s == null || string.IsNullOrEmpty(s.Id) || (visibleOnly && !s.IsVisible) || !seen.Add(s.Id)) continue;
                list.Add((s, i));
            }
            list.Sort((a, b) => a.seed.DisplayOrder != b.seed.DisplayOrder
                ? a.seed.DisplayOrder.CompareTo(b.seed.DisplayOrder)
                : a.index.CompareTo(b.index));
            var result = new List<SeedData>(list.Count);
            foreach (var x in list) result.Add(x.seed);
            return result;
        }

        /// <summary>
        /// 데이터 검사: 빈 칸, ID 중복, 필수 값 누락, 잘못된 가격·성장 시간·수확량.
        /// 문제가 없으면 빈 목록. Inspector 상단과 메뉴(ProjectA/Farm/씨앗 데이터 검사)에서도 보여 준다.
        /// </summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            var ids = new Dictionary<string, string>();
            for (int i = 0; i < seeds.Count; i++)
            {
                var s = seeds[i];
                if (s == null) { errors.Add($"Seeds {i}번 칸이 비어 있어요."); continue; }
                s.Validate(errors);
                if (string.IsNullOrWhiteSpace(s.Id)) continue;
                if (ids.TryGetValue(s.Id, out var other))
                    errors.Add($"ID 중복: '{s.Id}' ({other}, {s.name}). 씨앗 ID는 서로 달라야 해요.");
                else ids.Add(s.Id, s.name);
            }
            return errors;
        }

        private void BuildLookup()
        {
            lookup = new Dictionary<string, SeedData>();
            foreach (var s in seeds)
                if (s != null && !string.IsNullOrEmpty(s.Id) && !lookup.ContainsKey(s.Id)) lookup.Add(s.Id, s);
        }

        private void OnEnable() => lookup = null;

#if UNITY_EDITOR
        private void OnValidate() => lookup = null;

        public void EditorSetSeeds(List<SeedData> list) { seeds = list; lookup = null; }
#endif
    }
}
