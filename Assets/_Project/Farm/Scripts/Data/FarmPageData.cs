using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>밭 해금 조건 종류. 저장·에셋에 숫자로 남으므로 새 종류는 뒤에 추가한다.</summary>
    public enum FieldUnlockRule
    {
        /// <summary>코인만 있으면 해금</summary>
        None = 0,
        /// <summary>플레이어 레벨(숙련도)이 Value 이상</summary>
        PlayerLevel = 1,
        /// <summary>RequiredFieldId 밭이 먼저 해금되어 있어야 함</summary>
        FieldUnlocked = 2,
    }

    /// <summary>밭 해금 조건 (코인 외 추가 조건).</summary>
    [Serializable]
    public struct FieldUnlockCondition
    {
        public FieldUnlockRule rule;
        [Tooltip("PlayerLevel: 필요한 레벨")]
        [Min(0)] public int value;
        [Tooltip("FieldUnlocked: 먼저 해금되어야 하는 밭 ID")]
        public string requiredFieldId;

        public static FieldUnlockCondition Always => new FieldUnlockCondition { rule = FieldUnlockRule.None };
    }

    /// <summary>
    /// 밭 하나의 Master 데이터. FieldId는 모든 페이지를 통틀어 고유해야 한다 (저장 데이터가 이 ID로 밭을 찾음).
    /// 밭 자체에는 속성이 없다 (재배 효율은 작물 속성과 펫 속성으로만 계산).
    /// </summary>
    [Serializable]
    public class FieldDefinition
    {
        [Tooltip("고유 ID (예: field_01). 한 번 정하면 바꾸지 마세요")]
        public string fieldId = "field_01";
        [Tooltip("밭 이름 (해금 팝업 등에 표시)")]
        public string displayName = "밭 1";
        [Tooltip("밭이 시작하는 칸 (페이지 Grid 좌표)")]
        public Vector2Int cell = Vector2Int.zero;
        [Tooltip("밭 크기 (칸 수)")]
        public Vector2Int size = new Vector2Int(2, 2);
        [Tooltip("처음부터 해금된 밭인지")]
        public bool initiallyUnlocked;
        [Tooltip("해금 비용 (코인). 임시 테스트 값")]
        [Min(0)] public int unlockCost = 100;
        [Tooltip("코인 외 해금 조건")]
        public FieldUnlockCondition unlockCondition = FieldUnlockCondition.Always;
    }

    /// <summary>
    /// 농장 페이지 하나의 Master 데이터 (FarmDatabase의 Pages 목록에 넣는다).
    /// 페이지를 추가하려면 이 에셋을 하나 더 만들고 FarmDatabase에 넣으면 된다 (코드 수정 없음).
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Farm/Farm Page", fileName = "farmpage_")]
    public class FarmPageData : ScriptableObject
    {
        [Tooltip("페이지 고유 ID (예: farm_page_01)")]
        [SerializeField] private string pageId = "farm_page_01";
        [Tooltip("페이지 이름 (농장 제목 옆 표시)")]
        [SerializeField] private string displayName = "기본 농장";
        [Tooltip("표시 순서. 작은 숫자가 왼쪽(앞) 페이지")]
        [SerializeField] private int displayOrder;
        [Header("이미지 (비우면 페이지 프리팹에 들어 있는 이미지를 그대로 씀)")]
        [Tooltip("지형 받침·옆면 이미지")]
        [SerializeField] private Sprite terrainSprite;
        [Tooltip("장식물 묶음 프리팹 (나무·덤불·오두막 등). 페이지의 Decorations 아래에 만들어진다")]
        [SerializeField] private GameObject decorationsPrefab;
        [Header("밭")]
        [SerializeField] private List<FieldDefinition> fields = new List<FieldDefinition>();

        public string PageId => pageId;
        public string DisplayName => displayName;
        public int DisplayOrder => displayOrder;
        public Sprite TerrainSprite => terrainSprite;
        public GameObject DecorationsPrefab => decorationsPrefab;
        public IReadOnlyList<FieldDefinition> Fields => fields;

        public void Validate(List<string> errors)
        {
            string who = string.IsNullOrEmpty(pageId) ? name : pageId;
            if (string.IsNullOrWhiteSpace(pageId)) errors.Add($"{name}: 페이지 ID가 비어 있어요.");
            if (fields.Count == 0) errors.Add($"{who}: 밭이 하나도 없어요.");
            foreach (var f in fields)
            {
                if (f == null) { errors.Add($"{who}: 빈 밭 항목이 있어요."); continue; }
                if (string.IsNullOrWhiteSpace(f.fieldId)) errors.Add($"{who}: 밭 ID가 비어 있어요.");
                if (f.size.x < 1 || f.size.y < 1) errors.Add($"{who}/{f.fieldId}: 밭 크기는 1칸 이상이어야 해요.");
                if (f.unlockCost < 0) errors.Add($"{who}/{f.fieldId}: 해금 비용은 0 이상이어야 해요.");
                if (f.unlockCondition.rule == FieldUnlockRule.FieldUnlocked && string.IsNullOrWhiteSpace(f.unlockCondition.requiredFieldId))
                    errors.Add($"{who}/{f.fieldId}: 먼저 해금할 밭 ID가 비어 있어요.");
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(string id, string newName, int order, List<FieldDefinition> newFields, GameObject decorations = null, Sprite terrain = null)
        {
            pageId = id; displayName = newName; displayOrder = order; fields = newFields;
            decorationsPrefab = decorations; terrainSprite = terrain;
        }
#endif
    }
}
