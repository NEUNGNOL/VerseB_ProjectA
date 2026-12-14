using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>
    /// 속성별 아이콘·이름 모음 (이미지 담당자가 Inspector에서 교체).
    /// 씨앗 창고 카드(SeedWarehouseItem)가 이 에셋을 참조한다. 아이콘을 바꾸면 모든 카드에 적용된다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Farm/Element Icon Set", fileName = "ElementIconSet")]
    public class ElementIconSet : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public CropElement element;
            [Tooltip("화면에 쓰는 속성 이름. 예: 흙")]
            public string displayName;
            [Tooltip("속성 아이콘 (투명 배경 PNG 권장)")]
            public Sprite icon;
            [Tooltip("아이콘에 곱할 색. 실제 이미지를 넣으면 흰색으로 두세요")]
            public Color tint = Color.white;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>속성에 맞는 항목. 없으면 null.</summary>
        public Entry Get(CropElement element)
        {
            foreach (var e in entries)
                if (e != null && e.element == element) return e;
            return null;
        }

#if UNITY_EDITOR
        public void EditorSet(List<Entry> newEntries) => entries = newEntries;
#endif
    }
}
