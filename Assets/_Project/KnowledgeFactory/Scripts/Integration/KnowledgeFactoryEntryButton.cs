using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectA.Knowledge
{
    /// <summary>로비의 지식 팩토리 버튼. 누르면 지식 팩토리 씬을 연다.</summary>
    public class KnowledgeFactoryEntryButton : MonoBehaviour
    {
        [Tooltip("Build Settings에 등록된 씬 이름")]
        [SerializeField] private string sceneName = "KnowledgeFactoryScene";

        /// <summary>Button.onClick(Inspector)에 연결된다.</summary>
        public void Open() => SceneManager.LoadScene(sceneName);
    }
}
