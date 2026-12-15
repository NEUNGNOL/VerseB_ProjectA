using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.CustomerNotes
{
    /// <summary>재료 하나: 재료 아이콘 + 선호/비선호 표시 + 설명 (IngredientInfoSlot 프리팹).</summary>
    public class IngredientInfoSlot : MonoBehaviour
    {
        [Tooltip("프리팹에 넣어 둔 Sprite는 재료 아이콘이 없을 때 쓰는 기본 이미지다")]
        [SerializeField] private Image ingredientIcon;
        [SerializeField] private Image markIcon;
        [SerializeField] private TMP_Text descriptionText;

        private Sprite defaultIcon;
        private bool captured;

        public void Bind(NoteSection.Item item, Sprite mark)
        {
            if (!captured)
            {
                captured = true;
                defaultIcon = ingredientIcon.sprite;
            }
            ingredientIcon.sprite = item.icon != null ? item.icon : defaultIcon;
            markIcon.sprite = mark;
            markIcon.enabled = mark != null;
            descriptionText.text = item.text;
        }
    }
}
