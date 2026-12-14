using UnityEngine;

namespace Farm.Data
{
    [CreateAssetMenu(menuName = "Farm/Ingredient", fileName = "Ingredient_")]
    public class IngredientData : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private Element element;

        public string Id => id;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public Element Element => element;

#if UNITY_EDITOR
        public void EditorSetup(string newId, string newName, Element newElement)
        {
            id = newId;
            displayName = newName;
            element = newElement;
        }
#endif
    }
}
