using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>프롤로그 컷 하나. 이미지/내레이션을 컷별로 개별 교체할 수 있다.</summary>
    [System.Serializable]
    public class PrologueCut
    {
        public string cutId = "cut_01";
        public string title = "야근";
        [Tooltip("비워 두면 회색 플레이스홀더가 표시된다.")]
        public Sprite illustration;
        [TextArea(2, 4)] public string narration;
        [Tooltip("플레이스홀더에 표시할 연출 메모(임시)")]
        [TextArea(1, 3)] public string placeholderNote;
    }

    /// <summary>프롤로그 CUT 01~10 구성 데이터.</summary>
    [CreateAssetMenu(menuName = "ProjectA/Content/Prologue Data", fileName = "PrologueData")]
    public class PrologueData : ScriptableObject
    {
        [SerializeField] private List<PrologueCut> cuts = new List<PrologueCut>();
        public IReadOnlyList<PrologueCut> Cuts => cuts;

#if UNITY_EDITOR
        public void EditorSetCuts(List<PrologueCut> newCuts) => cuts = newCuts;
#endif
    }
}
