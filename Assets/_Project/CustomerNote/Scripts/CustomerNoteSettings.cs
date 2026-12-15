using System;
using System.Collections.Generic;
using Farm.Data;
using ProjectA.Data.Master;
using ProjectA.Knowledge;
using UnityEngine;

namespace ProjectA.CustomerNotes
{
    /// <summary>
    /// 손님 노트 설정. 종족 이름·아이콘·선호/비선호 재료는 지식 팩토리의 RaceMaster에 있고,
    /// 여기에는 레스토랑 손님과 종족의 연결, 정보별 해금 조건, 문구만 둔다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Customer Note/Settings", fileName = "CustomerNoteSettings")]
    public class CustomerNoteSettings : ScriptableObject
    {
        [Serializable]
        public class SpeciesLink
        {
            [Tooltip("레스토랑 CustomerData의 종족")] public Species species;
            [Tooltip("지식 팩토리 RaceMaster의 ID (race_human)")] public string raceId;
        }

        [Serializable]
        public class CustomerLink
        {
            [Tooltip("레스토랑 CustomerData의 ID (mungchi)")] public string customerId;
            [Tooltip("지식 팩토리 RaceMaster의 ID (race_elf)")] public string raceId;
        }

        [Header("Master 데이터")]
        public KnowledgeFactoryDatabase knowledgeDatabase;
        public MasterDatabase masterDatabase;

        [Header("레스토랑 손님 → 종족")]
        public List<SpeciesLink> speciesLinks = new List<SpeciesLink>();
        [Tooltip("손님 한 명만 다른 종족으로 보여 줄 때. 위 종족 연결보다 우선한다")]
        public List<CustomerLink> customerLinks = new List<CustomerLink>();

        [Header("정보별 해금 조건 (몇 단계에서 열리는지는 know_* 에셋의 Feature Unlocks가 정한다)")]
        public FeatureType raceInfoFeature = FeatureType.RestaurantRaceInfo;
        public FeatureType preferredFeature = FeatureType.RestaurantPreferredIngredientGuide;
        public FeatureType dislikedFeature = FeatureType.RestaurantDislikedIngredientGuide;

        [Header("문구")]
        [Tooltip("{race}=종족, {name}=손님 이름")]
        public string guestFormat = "{race} · {name}";
        [Tooltip("{ingredient}=재료 이름. {을/를}처럼 쓰면 앞 글자 받침에 맞는 쪽이 나온다")]
        public string preferredLine = "{ingredient}{을/를} 좋아해요";
        public string dislikedLine = "{ingredient}{을/를} 싫어해요";

        [Header("문구: 아직 해금하지 않았을 때")]
        public string lockedRaceText = "???";
        public string lockedPreferredText = "아직 몰라요";
        public string lockedDislikedText = "아직 몰라요";

        [Header("문구: 해금했지만 등록된 재료가 없을 때")]
        public string emptyPreferredText = "없음";
        public string emptyDislikedText = "없음";

        [Header("재료 Master에 없는 재료")]
        [Tooltip("MasterDatabase에 재료가 없으면 농장 씨앗 이름에서 이 글자를 뺀 값을 쓴다 (당근 씨앗 → 당근)")]
        public string seedNameSuffix = " 씨앗";

        /// <summary>손님의 종족 ID. 연결이 없으면 null.</summary>
        public string GetRaceId(CustomerData customer)
        {
            if (customer == null) return null;
            var one = customerLinks.Find(x => x.customerId == customer.Id);
            if (one != null) return one.raceId;
            return speciesLinks.Find(x => x.species == customer.Species)?.raceId;
        }

        /// <summary>재료 이름·아이콘. 재료 Master → 씨앗 데이터 순서로 찾고, 둘 다 없으면 false.</summary>
        public bool TryGetIngredient(string ingredientId, out string displayName, out Sprite icon)
        {
            displayName = null;
            icon = null;
            if (string.IsNullOrEmpty(ingredientId)) return false;

            var data = masterDatabase != null ? masterDatabase.Get<ProjectA.Data.Master.IngredientData>(ingredientId) : null;
            if (data != null)
            {
                displayName = data.DisplayName;
                icon = data.icon;
            }
            var seeds = knowledgeDatabase != null ? knowledgeDatabase.Seeds : null;
            if (seeds != null && (data == null || icon == null))
                foreach (var seed in seeds.Seeds)
                {
                    if (seed == null || seed.CropId != ingredientId) continue;
                    if (icon == null) icon = seed.CropIcon;
                    if (data == null) displayName = RemoveSuffix(seed.DisplayName, seedNameSuffix);
                    break;
                }
            return !string.IsNullOrEmpty(displayName);
        }

        private static string RemoveSuffix(string text, string suffix) =>
            !string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(suffix) && text.EndsWith(suffix, StringComparison.Ordinal)
                ? text.Substring(0, text.Length - suffix.Length) : text;

        /// <summary>빠지거나 잘못된 값을 찾는다. 문제가 없으면 빈 목록.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (knowledgeDatabase == null) { errors.Add("Knowledge Database가 비어 있어요."); return errors; }
            if (masterDatabase == null) errors.Add("Master Database가 비어 있어요.");

            foreach (Species species in Enum.GetValues(typeof(Species)))
                if (!speciesLinks.Exists(x => x.species == species)) errors.Add($"레스토랑 종족 {species}의 연결이 없어요.");
            foreach (var x in speciesLinks)
                if (knowledgeDatabase.FindRace(x.raceId) == null) errors.Add($"종족 연결 {x.species}: '{x.raceId}' 종족이 없어요.");
            foreach (var x in customerLinks)
                if (knowledgeDatabase.FindRace(x.raceId) == null) errors.Add($"손님 연결 {x.customerId}: '{x.raceId}' 종족이 없어요.");

            foreach (var race in knowledgeDatabase.Races)
            {
                if (race == null) continue;
                foreach (var feature in new[] { raceInfoFeature, preferredFeature, dislikedFeature })
                    if (!IsOpenedByAnyStage(feature, race.Id)) errors.Add($"{race.Id}: {feature}를 여는 지식 단계가 없어요.");
                foreach (string id in race.PreferredIngredientIds) CheckIngredient(race.Id, id, errors);
                foreach (string id in race.DislikedIngredientIds) CheckIngredient(race.Id, id, errors);
            }
            return errors;
        }

        private void CheckIngredient(string raceId, string id, List<string> errors)
        {
            if (!TryGetIngredient(id, out _, out _)) errors.Add($"{raceId}: 재료 '{id}'를 찾을 수 없어요.");
        }

        private bool IsOpenedByAnyStage(FeatureType feature, string raceId)
        {
            foreach (var race in knowledgeDatabase.Races)
                if (race != null)
                    foreach (var stage in race.Stages)
                        if (stage != null)
                            foreach (var f in stage.FeatureUnlocks)
                                if (f.featureType == feature && f.targetId == raceId) return true;
            return false;
        }
    }
}
