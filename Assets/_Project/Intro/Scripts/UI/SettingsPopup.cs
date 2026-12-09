using ProjectA.Core;
using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>설정 팝업(프로토타입): 사운드 등은 준비 중, 개발용 데이터 삭제와 타이틀 복귀만 제공.</summary>
    public class SettingsPopup : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private GameObject backToTitleButton;

        [Header("문구")]
        [SerializeField] private string soundFeatureName = "사운드 설정";
        [SerializeField] private string deleteTitle = "저장 데이터 삭제 (개발용)";
        [TextArea(2, 4)] [SerializeField] private string deleteBody = "이 브라우저에 저장된 진행 상황을 모두 삭제합니다.\n삭제 후에는 되돌릴 수 없어요.";
        [SerializeField] private string deleteConfirmLabel = "삭제";
        [SerializeField] private string cancelLabel = "취소";
        [SerializeField] private string deletedToast = "저장 데이터를 삭제했어요.";

        private GameContext ctx;

        public void Initialize(GameContext context)
        {
            ctx = context;
            root.SetActive(false);
        }

        public void Open(bool showBackToTitle)
        {
            backToTitleButton.SetActive(showBackToTitle);
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void Close() => root.SetActive(false);

        public void OnClickSound() => ctx.Toast.ShowComingSoon(soundFeatureName);

        public void OnClickBackToTitle()
        {
            Close();
            ctx.Router.Show(ScreenId.Title);
        }

        public void OnClickDeleteSave()
        {
            ctx.Modal.Show(deleteTitle, deleteBody, deleteConfirmLabel, () =>
            {
                ctx.Save.DeleteAll();
                Close();
                ctx.Router.Show(ScreenId.Title);
                ctx.Toast.Show(deletedToast);
            }, cancelLabel, null);
        }
    }
}
