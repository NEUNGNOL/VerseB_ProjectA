using TMPro;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>보유 골드 표시 (GoldDisplay 프리팹: GoldIcon + GoldText).</summary>
    public class GoldDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text goldText;
        [Tooltip("{0}=골드")]
        [SerializeField] private string format = "{0} G";

        public string Text => goldText.text;

        public void SetGold(int gold) => goldText.text = string.Format(format, gold.ToString("N0"));
    }
}
