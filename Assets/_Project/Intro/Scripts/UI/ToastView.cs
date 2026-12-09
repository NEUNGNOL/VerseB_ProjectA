using System.Collections;
using TMPro;
using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>짧은 안내 메시지. 입력을 막지 않는다(CanvasGroup.blocksRaycasts=false).</summary>
    public class ToastView : MonoBehaviour
    {
        /// <summary>씬에 있는 토스트. 프리팹 안의 버튼들이 씬 참조 없이 찾을 수 있게 한다.</summary>
        public static ToastView Current { get; private set; }

        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private float duration = 1.8f;
        [Tooltip("{0}=기능 이름, {1}=은/는 (받침에 따라 자동)")]
        [SerializeField] private string comingSoonFormat = "{0}{1} 준비 중이에요.";

        private Coroutine routine;

        private void Awake()
        {
            Current = this;
            if (root != null) root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public void Show(string message)
        {
            if (root == null) return;
            messageText.text = message;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(HideLater());
        }

        public void ShowComingSoon(string featureName) =>
            Show(string.Format(comingSoonFormat, featureName, TopicParticle(featureName)));

        /// <summary>마지막 글자의 받침 유무에 따라 "은"/"는"을 고른다.</summary>
        public static string TopicParticle(string word)
        {
            if (string.IsNullOrEmpty(word)) return "은(는)";
            char last = word[word.Length - 1];
            if (last < '가' || last > '힣') return "은(는)";
            return (last - 0xAC00) % 28 == 0 ? "는" : "은";
        }

        private IEnumerator HideLater()
        {
            yield return new WaitForSecondsRealtime(duration);
            root.SetActive(false);
            routine = null;
        }
    }
}
