using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Knowledge
{
    /// <summary>보상 아이콘 한 칸 (RewardSlot 프리팹).</summary>
    public class RewardSlotView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text countText;
        [Tooltip("{0}=수량")]
        [SerializeField] private string countFormat = "x{0}";
        [Tooltip("받은 보상에 켜지는 표시")]
        [SerializeField] private GameObject claimedMark;

        public RewardType Type { get; private set; }
        public Sprite Icon => icon.sprite;
        public string CountText => countText.text;

        public void Bind(KnowledgeRewardData reward, Sprite sprite, bool claimed)
        {
            Type = reward.rewardType;
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            countText.text = string.Format(countFormat, reward.quantity.ToString("N0"));
            claimedMark.SetActive(claimed);
        }
    }
}
