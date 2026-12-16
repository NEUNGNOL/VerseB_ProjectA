using Farm.Data;
using Farm.Restaurant;
using ProjectA.CustomerNotes;
using UnityEngine;

namespace Farm.Integration
{
    // 손님 노트와 같은 종족 매핑을 읽는다. 지식 해금은 힌트 노출에만 영향을 준다.
    [CreateAssetMenu(menuName = "Restaurant/Race Rules")]
    public sealed class RestaurantRaceRules : ScriptableObject, IRaceTaboo
    {
        [SerializeField] private CustomerNoteSettings settings;
        [SerializeField] private bool exemptHumans = true;

        public bool IsTaboo(CustomerData customer, IngredientData ingredient)
        {
            if (customer == null || ingredient == null || settings == null ||
                settings.knowledgeDatabase == null || (exemptHumans && customer.Species == Species.Human))
                return false;
            string id = settings.GetRaceId(customer);
            if (string.IsNullOrEmpty(id)) return false;
            var race = settings.knowledgeDatabase.FindRace(id);
            if (race == null || race.DislikedIngredientIds == null) return false;
            foreach (string item in race.DislikedIngredientIds)
                if (!string.IsNullOrEmpty(item) && item == ingredient.InventoryItemId) return true;
            return false;
        }
    }
}
