using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 밭 해금 팝업: 밭 정보, 필요한 코인, 보유 코인, 해금/취소. 전체 틀은 Frame 이미지, 버튼은 각각 교체.
    /// </summary>
    public class FieldUnlockPopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text fieldInfoText;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text reasonText;
        [SerializeField] private Button unlockButton;
        [SerializeField] private Button cancelButton;
        [Header("문구")]
        [SerializeField] private string titleFormat = "{0} 해금";
        [Tooltip("{0}=페이지 이름, {1}=밭 이름")]
        [SerializeField] private string infoFormat = "{0} · {1}\n해금하면 펫과 씨앗을 배치할 수 있어요.";
        [SerializeField] private string costFormat = "필요한 코인  {0} G";
        [SerializeField] private string goldFormat = "보유 코인  {0} G";

        public string FieldId { get; private set; }
        public bool IsOpen => gameObject.activeSelf;
        public bool CanUnlock => unlockButton.interactable;
        public event Action<string> UnlockRequested;

        private void Awake()
        {
            unlockButton.onClick.AddListener(() => { var id = FieldId; Close(); UnlockRequested?.Invoke(id); });
            cancelButton.onClick.AddListener(Close);
        }

        public void Open(FarmContext ctx, FarmUnlockService unlock, string fieldId)
        {
            FieldId = fieldId;
            var result = unlock.Check(ctx, fieldId, out var def, out string reason);
            ctx.Db.TryGetField(fieldId, out var page, out _);
            if (titleText != null) titleText.text = string.Format(titleFormat, def?.displayName ?? fieldId);
            if (fieldInfoText != null) fieldInfoText.text = string.Format(infoFormat, page?.DisplayName, def?.displayName);
            if (costText != null) costText.text = string.Format(costFormat, (def?.unlockCost ?? 0).ToString("N0"));
            if (goldText != null) goldText.text = string.Format(goldFormat, ctx.Main.player.gold.ToString("N0"));
            bool ok = result == FieldUnlockResult.Success;
            unlockButton.interactable = ok;
            if (reasonText != null) { reasonText.gameObject.SetActive(!ok); reasonText.text = reason; }
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Close() => gameObject.SetActive(false);
    }
}
