using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>
    /// 모든 Master 데이터를 모아 ID로 조회하는 읽기 전용 DB.
    /// UI/서비스는 이 DB를 조회만 하고 값을 수정하지 않는다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Master/Master Database", fileName = "MasterDatabase")]
    public class MasterDatabase : ScriptableObject
    {
        [SerializeField] private List<DayData> days = new List<DayData>();
        [SerializeField] private List<CustomerNPCData> customers = new List<CustomerNPCData>();
        [SerializeField] private List<RaceData> races = new List<RaceData>();
        [SerializeField] private List<KnowledgeData> knowledge = new List<KnowledgeData>();
        [SerializeField] private List<RecipeData> recipes = new List<RecipeData>();
        [SerializeField] private List<IngredientData> ingredients = new List<IngredientData>();
        [SerializeField] private List<PetData> pets = new List<PetData>();
        [SerializeField] private List<StationData> stations = new List<StationData>();
        [SerializeField] private List<CharacterData> characters = new List<CharacterData>();

        private Dictionary<string, MasterDataEntry> lookup;

        public IReadOnlyList<DayData> Days => days;
        public IReadOnlyList<CustomerNPCData> Customers => customers;
        public IReadOnlyList<RaceData> Races => races;
        public IReadOnlyList<KnowledgeData> Knowledge => knowledge;
        public IReadOnlyList<RecipeData> Recipes => recipes;
        public IReadOnlyList<IngredientData> Ingredients => ingredients;
        public IReadOnlyList<PetData> Pets => pets;
        public IReadOnlyList<StationData> Stations => stations;
        public IReadOnlyList<CharacterData> Characters => characters;

        /// <summary>ID로 마스터 데이터를 찾는다. 타입이 다르거나 없으면 null.</summary>
        public T Get<T>(string id) where T : MasterDataEntry
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (lookup == null) BuildLookup();
            return lookup.TryGetValue(id, out var data) ? data as T : null;
        }

        public bool Contains(string id)
        {
            if (lookup == null) BuildLookup();
            return !string.IsNullOrEmpty(id) && lookup.ContainsKey(id);
        }

        private void BuildLookup()
        {
            lookup = new Dictionary<string, MasterDataEntry>();
            foreach (var item in AllEntries())
            {
                if (item == null || string.IsNullOrEmpty(item.Id)) continue;
                if (lookup.ContainsKey(item.Id))
                {
                    Debug.LogError($"[MasterDatabase] 중복 ID: {item.Id} ({item.name})");
                    continue;
                }
                lookup.Add(item.Id, item);
            }
        }

        private IEnumerable<MasterDataEntry> AllEntries()
        {
            foreach (var x in days) yield return x;
            foreach (var x in customers) yield return x;
            foreach (var x in races) yield return x;
            foreach (var x in knowledge) yield return x;
            foreach (var x in recipes) yield return x;
            foreach (var x in ingredients) yield return x;
            foreach (var x in pets) yield return x;
            foreach (var x in stations) yield return x;
            foreach (var x in characters) yield return x;
        }

        private void OnEnable() => lookup = null;

#if UNITY_EDITOR
        private void OnValidate()
        {
            lookup = null;
            var seen = new HashSet<string>();
            foreach (var item in AllEntries())
            {
                if (item == null) continue;
                if (string.IsNullOrEmpty(item.Id))
                    Debug.LogWarning($"[MasterDatabase] ID가 비어 있음: {item.name}", item);
                else if (!seen.Add(item.Id))
                    Debug.LogError($"[MasterDatabase] 중복 ID: {item.Id}", item);
            }
        }

        public void EditorSetEntries(List<DayData> d, List<CustomerNPCData> c, List<RaceData> r, List<KnowledgeData> k,
            List<RecipeData> rc, List<IngredientData> i, List<PetData> p, List<StationData> s)
        {
            days = d; customers = c; races = r; knowledge = k; recipes = rc; ingredients = i; pets = p; stations = s;
            lookup = null;
        }
#endif
    }
}
