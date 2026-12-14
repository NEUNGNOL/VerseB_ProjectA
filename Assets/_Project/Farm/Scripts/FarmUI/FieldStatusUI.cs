using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 밭 위에 떠 있는 상태 표시 (공통 프리팹 FieldStatusUI). 누르기는 밭 자체가 받으므로 여기는 표시만 한다.
    /// - Locked: 자물쇠 아이콘 + 해금 비용 / 해금 가능 여부
    /// - Plus: 씨앗 배치 + 버튼 (빈 밭)
    /// - Growing: 진행 막대 + 남은 시간 / Reserved: 펫 대기 / Ready: 수확 아이콘 / Stopped: 씨앗 부족
    /// </summary>
    public class FieldStatusUI : MonoBehaviour
    {
        [SerializeField] private GameObject lockGroup;
        [SerializeField] private TMP_Text costText;
        [Tooltip("해금 가능할 때 켜지는 표시 (예: 반짝임)")]
        [SerializeField] private GameObject unlockableMark;
        [SerializeField] private GameObject plusGroup;
        [SerializeField] private GameObject growGroup;
        [SerializeField] private Image progressFill;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private GameObject readyGroup;
        [SerializeField] private Image readyIcon;
        [SerializeField] private GameObject reservedGroup;
        [SerializeField] private GameObject stoppedGroup;
        [Tooltip("{0}=비용")]
        [SerializeField] private string costFormat = "{0} G";

        public string FieldId { get; private set; }
        public FieldState ShownState { get; private set; }
        public bool ShowsLock => lockGroup != null && lockGroup.activeSelf;
        public bool ShowsPlus => plusGroup != null && plusGroup.activeSelf;

        public void Bind(string fieldId) { FieldId = fieldId; name = "Status_" + fieldId; }

        public void Render(FarmContext ctx, FieldSave save, FieldDefinition def, bool unlockable)
        {
            bool unlocked = save != null && save.unlocked;
            var state = FarmProductionService.EffectiveState(ctx, save);
            ShownState = state;
            Set(lockGroup, !unlocked);
            if (!unlocked)
            {
                if (costText != null && def != null) costText.text = string.Format(costFormat, def.unlockCost.ToString("N0"));
                Set(unlockableMark, unlockable);
            }
            Set(plusGroup, unlocked && state == FieldState.Empty && !save.autoStopped);
            Set(stoppedGroup, unlocked && state == FieldState.Empty && save.autoStopped);
            Set(reservedGroup, unlocked && state == FieldState.Reserved);
            Set(growGroup, unlocked && state == FieldState.Growing);
            Set(readyGroup, unlocked && state == FieldState.Ready);
            if (unlocked && state == FieldState.Growing)
            {
                if (progressFill != null) progressFill.fillAmount = FarmProductionService.Progress(ctx, save);
                if (timeText != null) timeText.text = FormatTime(FarmProductionService.RemainingSeconds(ctx, save));
            }
            if (unlocked && state == FieldState.Ready && readyIcon != null && ctx.Seeds != null)
            {
                var seed = ctx.Seeds.Find(save.seedId);
                var icon = seed != null ? (seed.CropIcon != null ? seed.CropIcon : seed.Icon) : null;
                if (icon != null) readyIcon.sprite = icon;
            }
        }

        public static string FormatTime(long seconds)
        {
            if (seconds >= 3600) return $"{seconds / 3600}시간 {seconds % 3600 / 60}분";
            if (seconds >= 60) return $"{seconds / 60}분 {seconds % 60}초";
            return $"{seconds}초";
        }

        private static void Set(GameObject go, bool on) { if (go != null && go.activeSelf != on) go.SetActive(on); }
    }
}
