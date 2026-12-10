using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>아직 구현되지 않은 콘텐츠 버튼. 누르면 "준비 중" 안내를 띄운다.</summary>
    public class ComingSoonButton : MonoBehaviour
    {
        [Tooltip("안내 문구에 들어갈 기능 이름")]
        [SerializeField] private string featureName = "이 기능";
        [Tooltip("비워 두면 씬의 ToastView를 자동으로 사용")]
        [SerializeField] private ToastView toast;

        public string FeatureName => featureName;

        /// <summary>Button.onClick(Inspector)에 연결된다.</summary>
        public void Notify()
        {
            var t = toast != null ? toast : ToastView.Current;
            if (t != null) t.ShowComingSoon(featureName);
        }
    }
}
