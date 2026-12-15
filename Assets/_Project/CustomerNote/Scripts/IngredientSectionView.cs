using System.Collections.Generic;
using ProjectA.Knowledge;
using TMPro;
using UnityEngine;

namespace ProjectA.CustomerNotes
{
    /// <summary>손님 노트의 선호·금기 한 줄. 재료 수만큼 슬롯을 만든다.</summary>
    public class IngredientSectionView : MonoBehaviour
    {
        [SerializeField] private Transform slotContainer;
        [SerializeField] private IngredientInfoSlot slotPrefab;
        [Tooltip("재료 옆에 붙는 표시 (하트 / 싫어함)")]
        [SerializeField] private Sprite markSprite;
        [Tooltip("해금 전이거나 재료가 없을 때 나오는 줄")]
        [SerializeField] private GameObject messageRow;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private TMP_Text messageText;

        private readonly List<IngredientInfoSlot> slots = new List<IngredientInfoSlot>();

        public void Bind(NoteSection section)
        {
            bool listed = section.State == NoteSectionState.Listed;
            UIListUtil.Resize(slots, slotContainer, slotPrefab, listed ? section.Items.Count : 0);
            for (int i = 0; listed && i < section.Items.Count; i++) slots[i].Bind(section.Items[i], markSprite);

            slotContainer.gameObject.SetActive(listed);
            messageRow.SetActive(!listed);
            lockIcon.SetActive(section.State == NoteSectionState.Locked);
            if (!listed) messageText.text = section.Message;
        }
    }
}
