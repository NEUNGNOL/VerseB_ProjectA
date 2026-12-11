using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 전체 Master 데이터: 페이지 목록, 펫 농장 정보, 재배 효율 수치.
    /// 페이지 수와 페이지별 밭 수는 여기 데이터로만 정해진다 (코드에 고정 값 없음).
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Farm/Farm Database", fileName = "FarmDatabase")]
    public class FarmDatabase : ScriptableObject
    {
        [Tooltip("농장 페이지 (Display Order 순으로 왼쪽부터 배치)")]
        [SerializeField] private List<FarmPageData> pages = new List<FarmPageData>();
        [Tooltip("농장에서 쓰는 펫 정보")]
        [SerializeField] private List<FarmPetProfile> pets = new List<FarmPetProfile>();
        [Tooltip("첫 농장 방문 때 기본 배치되는 튜토리얼 펫 (Pet Id)")]
        [SerializeField] private string tutorialPetId = "pet_mochi";
        [Tooltip("튜토리얼 펫을 놓을 밭 (비우면 첫 페이지의 첫 해금 밭)")]
        [SerializeField] private string tutorialFieldId = "";
        [SerializeField] private FarmBalance balance = new FarmBalance();

        public IReadOnlyList<FarmPageData> Pages => pages;
        public IReadOnlyList<FarmPetProfile> Pets => pets;
        public string TutorialPetId => tutorialPetId;
        public FarmBalance Balance => balance;

        /// <summary>표시 순서대로 정렬한 페이지 (빈 칸 제외).</summary>
        public List<FarmPageData> GetPagesSorted() =>
            pages.Where(p => p != null).Select((p, i) => (p, i)).OrderBy(x => x.p.DisplayOrder).ThenBy(x => x.i).Select(x => x.p).ToList();

        public IEnumerable<(FarmPageData page, FieldDefinition field)> AllFields()
        {
            foreach (var p in GetPagesSorted())
                foreach (var f in p.Fields)
                    if (f != null) yield return (p, f);
        }

        public bool TryGetField(string fieldId, out FarmPageData page, out FieldDefinition field)
        {
            foreach (var (p, f) in AllFields())
                if (f.fieldId == fieldId) { page = p; field = f; return true; }
            page = null; field = null; return false;
        }

        public int GetPageIndex(string pageId) => GetPagesSorted().FindIndex(p => p.PageId == pageId);

        public FarmPetProfile GetPet(string petId) => pets.FirstOrDefault(p => p != null && p.PetId == petId);

        public string TutorialFieldId
        {
            get
            {
                if (!string.IsNullOrEmpty(tutorialFieldId)) return tutorialFieldId;
                var first = GetPagesSorted().FirstOrDefault();
                return first?.Fields.FirstOrDefault(f => f != null && f.initiallyUnlocked)?.fieldId;
            }
        }

        /// <summary>데이터 문제 목록 (비어 있으면 정상).</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (pages.All(p => p == null)) errors.Add("농장 페이지가 하나도 없어요.");
            var pageIds = new HashSet<string>();
            var fieldIds = new HashSet<string>();
            foreach (var p in pages)
            {
                if (p == null) { errors.Add("페이지 목록에 빈 칸이 있어요."); continue; }
                p.Validate(errors);
                if (!pageIds.Add(p.PageId)) errors.Add($"페이지 ID가 겹쳐요: {p.PageId}");
                foreach (var f in p.Fields)
                    if (f != null && !fieldIds.Add(f.fieldId)) errors.Add($"밭 ID가 겹쳐요 (페이지가 달라도 고유해야 함): {f.fieldId}");
            }
            foreach (var (_, f) in AllFields())
                if (f.unlockCondition.rule == FieldUnlockRule.FieldUnlocked && !fieldIds.Contains(f.unlockCondition.requiredFieldId))
                    errors.Add($"{f.fieldId}: 먼저 해금할 밭 '{f.unlockCondition.requiredFieldId}'이(가) 없어요.");
            var petIds = new HashSet<string>();
            foreach (var pet in pets)
            {
                if (pet == null) { errors.Add("펫 목록에 빈 칸이 있어요."); continue; }
                if (string.IsNullOrWhiteSpace(pet.PetId)) errors.Add($"{pet.name}: Pet Id가 비어 있어요.");
                else if (!petIds.Add(pet.PetId)) errors.Add($"Pet Id가 겹쳐요: {pet.PetId}");
            }
            if (!string.IsNullOrEmpty(tutorialPetId) && GetPet(tutorialPetId) == null)
                errors.Add($"튜토리얼 펫 '{tutorialPetId}' 정보가 펫 목록에 없어요.");
            return errors;
        }

#if UNITY_EDITOR
        public void EditorSetup(List<FarmPageData> newPages, List<FarmPetProfile> newPets, string tutorialPet)
        {
            pages = newPages; pets = newPets; tutorialPetId = tutorialPet;
        }
#endif
    }
}
