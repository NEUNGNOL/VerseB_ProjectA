using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 구매 수량 조절 (QuantitySelector 프리팹): MIN / − / 수량 / + / MAX.
    /// MAX 값(보유 골드·구매 제한 기준)은 구매 팝업이 정해 준다.
    /// </summary>
    public class QuantitySelector : MonoBehaviour
    {
        [SerializeField] private Button minButton;
        [SerializeField] private Button minusButton;
        [SerializeField] private TMP_Text quantityText;
        [SerializeField] private Button plusButton;
        [SerializeField] private Button maxButton;

        private int min = 1, limit = 99, maxTarget = 1;
        private bool locked;

        public int Value { get; private set; } = 1;
        public event Action<int> Changed;

        /// <summary>범위를 정한다. limit=1회 구매 제한, maxTarget=MAX 버튼이 바꿔 줄 값.</summary>
        public void Configure(int minValue, int limitValue, int maxTargetValue, bool interactable)
        {
            min = Mathf.Max(1, minValue);
            limit = Mathf.Max(min, limitValue);
            maxTarget = Mathf.Clamp(maxTargetValue, min, limit);
            locked = !interactable;
            SetValue(Value, false);
        }

        public void ResetValue() => SetValue(min, false);

        public void SetValue(int value, bool notify = true)
        {
            int clamped = Mathf.Clamp(value, min, limit);
            bool changed = clamped != Value;
            Value = clamped;
            quantityText.text = Value.ToString();
            minButton.interactable = !locked && Value > min;
            minusButton.interactable = !locked && Value > min;
            plusButton.interactable = !locked && Value < limit;
            maxButton.interactable = !locked && Value != maxTarget;
            if (notify && changed) Changed?.Invoke(Value);
        }

        // ---------- Button onClick (프리팹에서 연결) ----------
        public void OnClickMin() => SetValue(min);
        public void OnClickMinus() => SetValue(Value - 1);
        public void OnClickPlus() => SetValue(Value + 1);
        public void OnClickMax() => SetValue(maxTarget);
    }
}
