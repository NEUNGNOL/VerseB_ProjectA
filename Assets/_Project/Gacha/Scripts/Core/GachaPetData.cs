using System.Collections.Generic;
using UnityEngine;

namespace Gacha.Core
{
    /// <summary>
    /// 가챠에서 나오는 펫 1종 (펫 1종 = 에셋 1개).
    /// 팀 PetData(Master)에는 속성·잘하는 일이 없어서, 씨앗(SeedDatabase)처럼 팀 공통 DB와 합의 전까지 따로 둔다.
    /// id는 팀 규칙(pet_영문)을 따르므로 나중에 팀 DB로 합쳐도 세이브(PetState.petId)는 그대로다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Gacha/Pet", fileName = "pet_")]
    public class GachaPetData : ScriptableObject
    {
        [Tooltip("고유 ID. 세이브의 PetState.petId에 이 값이 들어간다. (예: pet_hwarong)")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [Tooltip("모티프 · 외형")]
        [TextArea] [SerializeField] private string description;
        [SerializeField] private PetGrade grade;
        [Tooltip("노멀 1개, 희귀 1~2개, 신화 2개")]
        [SerializeField] private List<PetElement> elements = new List<PetElement>();
        [Tooltip("노멀·희귀 1개, 신화 2개")]
        [SerializeField] private List<PetWork> goodAt = new List<PetWork>();
        [SerializeField] private PetWork likes;
        [SerializeField] private PetWork dislikes;
        [Tooltip("없으면 카드에 등급 색 + 이름 첫 글자로 표시")]
        [SerializeField] private Sprite icon;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public PetGrade Grade => grade;
        public IReadOnlyList<PetElement> Elements => elements;
        public IReadOnlyList<PetWork> GoodAt => goodAt;
        public PetWork Likes => likes;
        public PetWork Dislikes => dislikes;
        public Sprite Icon => icon;

        /// <summary>첫 번째 속성 (카드 아이콘 색 등). 없으면 None.</summary>
        public PetElement MainElement => elements != null && elements.Count > 0 ? elements[0] : PetElement.None;

        /// <summary>에디터 도구와 테스트에서 값을 채울 때만 쓴다.</summary>
        public void Setup(string newId, string newName, PetGrade newGrade, PetElement[] newElements,
            PetWork[] newGoodAt, PetWork newLikes, PetWork newDislikes, string newDescription = "")
        {
            id = newId;
            displayName = newName;
            grade = newGrade;
            elements = new List<PetElement>(newElements ?? new PetElement[0]);
            goodAt = new List<PetWork>(newGoodAt ?? new PetWork[0]);
            likes = newLikes;
            dislikes = newDislikes;
            description = newDescription;
        }

        /// <summary>에디터 도구에서 그림을 연결할 때만 쓴다.</summary>
        public void SetIcon(Sprite sprite) => icon = sprite;
    }
}
