using ProjectA.Save;
using TMPro;
using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>시작/로그인 화면.</summary>
    public class TitleScreen : UIScreen
    {
        [SerializeField] private TMP_Text saveStatusText;
        [SerializeField] private TMP_Text versionText;

        [Header("문구")]
        [Tooltip("{0}=Application.version")]
        [SerializeField] private string versionFormat = "v{0} · 프로토타입";
        [Tooltip("{0}=닉네임, {1}=레벨")]
        [SerializeField] private string statusLoadedFormat = "저장된 진행: {0} · Lv.{1}";
        [SerializeField] private string statusInProgress = "저장된 진행이 있어요. 이어서 진행합니다.";
        [SerializeField] private string statusCorrupted = "저장 데이터를 불러오지 못했어요.";
        [SerializeField] private string statusNoData = "저장 데이터 없음 · 처음부터 시작합니다";
        [SerializeField] private string platformLoginMessage = "플랫폼 로그인은 준비 중이에요. 지금은 게스트로 시작해 주세요.";

        [Header("저장 데이터 오류 팝업")]
        [SerializeField] private string corruptedTitle = "저장 데이터 오류";
        [Tooltip("{0}=오류 내용")]
        [TextArea(3, 6)] [SerializeField] private string corruptedBodyFormat = "{0}\n\n기존 데이터는 자동으로 덮어쓰지 않았어요.\n새로 시작하면 손상된 데이터는 백업한 뒤 초기화됩니다.";
        [SerializeField] private string retryLabel = "다시 시도";
        [SerializeField] private string resetLabel = "새로 시작";
        [SerializeField] private string resetConfirmTitle = "새로 시작할까요?";
        [TextArea(2, 4)] [SerializeField] private string resetConfirmBody = "손상된 저장 데이터를 백업하고 처음부터 시작합니다.";
        [SerializeField] private string cancelLabel = "취소";
        [SerializeField] private string resetFailMessage = "초기화에 실패했어요.";

        public override ScreenId Id => ScreenId.Title;

        public override void OnShow()
        {
            if (versionText != null) versionText.text = string.Format(versionFormat, Application.version);
            RefreshSaveStatus();
        }

        private void RefreshSaveStatus()
        {
            var status = Ctx.Save.Load();
            switch (status)
            {
                case SaveLoadStatus.Loaded:
                    var d = Ctx.Save.Data;
                    saveStatusText.text = d.profileComplete
                        ? string.Format(statusLoadedFormat, d.player.nickname, d.player.masteryLevel)
                        : statusInProgress;
                    break;
                case SaveLoadStatus.Corrupted:
                    saveStatusText.text = statusCorrupted;
                    break;
                default:
                    saveStatusText.text = statusNoData;
                    break;
            }
        }

        /// <summary>게스트로 시작: 로컬 저장을 불러와 상태에 맞는 화면으로 이동.</summary>
        public void OnClickGuestStart()
        {
            var status = Ctx.Save.Load();
            if (status == SaveLoadStatus.Corrupted)
            {
                ShowCorruptedPopup();
                return;
            }
            Ctx.Router.Show(Ctx.ResolveEntryScreen());
        }

        /// <summary>플랫폼 로그인: SDK 미연동. 인증 성공처럼 처리하지 않고 안내만 한다.</summary>
        public void OnClickPlatformLogin() => Ctx.Toast.Show(platformLoginMessage);

        public void OnClickSettings() => Ctx.Settings.Open(false);

        private void ShowCorruptedPopup()
        {
            Ctx.Modal.Show(corruptedTitle, string.Format(corruptedBodyFormat, Ctx.Save.LastError),
                retryLabel, () => OnClickGuestStart(),
                resetLabel, ConfirmReset);
        }

        private void ConfirmReset()
        {
            Ctx.Modal.Show(resetConfirmTitle, resetConfirmBody, resetLabel, () =>
            {
                if (Ctx.Save.ResetCorruptedData())
                {
                    RefreshSaveStatus();
                    Ctx.Router.Show(Ctx.ResolveEntryScreen());
                }
                else
                {
                    Ctx.Toast.Show(Ctx.Save.LastError ?? resetFailMessage);
                }
            }, cancelLabel, null);
        }
    }
}
