using System.Collections.Generic;
using ProjectA.Data.Master;
using UnityEngine;

namespace ProjectA.Knowledge
{
    /// <summary>
    /// 지식 팩토리에서 다루는 종족. ID·이름은 공통 베이스(MasterDataEntry)에 있다.
    /// 종족 ID는 공통 RaceData의 ID(race_human)와 같은 값을 쓴다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Knowledge/Race", fileName = "race_")]
    public class RaceMaster : MasterDataEntry
    {
        [Header("이미지 (탭 이미지를 비우면 프리팹의 기본 이미지)")]
        [SerializeField] private Sprite raceIcon;
        [SerializeField] private Sprite tabBackgroundSprite;
        [SerializeField] private Sprite selectedTabSprite;

        [Header("지식 단계 (1단계부터 순서대로)")]
        [SerializeField] private List<KnowledgeStageMaster> stages = new List<KnowledgeStageMaster>();

        [Header("연결 ID")]
        [Tooltip("재료 ID (ing_tomato)")]
        [SerializeField] private List<string> preferredIngredientIds = new List<string>();
        [Tooltip("재료 ID (ing_tomato). 레스토랑 비선호 재료 안내에 쓴다")]
        [SerializeField] private List<string> dislikedIngredientIds = new List<string>();
        [Tooltip("친해지는 법을 해금하면 로비에 세울 수 있게 되는 캐릭터 ID (CharacterData). 종족 ID와 다른 값이다")]
        [SerializeField] private List<string> lobbyCharacterIds = new List<string>();

        public Sprite RaceIcon => raceIcon;
        public Sprite TabBackgroundSprite => tabBackgroundSprite;
        public Sprite SelectedTabSprite => selectedTabSprite;
        public IReadOnlyList<KnowledgeStageMaster> Stages => stages;
        public IReadOnlyList<string> PreferredIngredientIds => preferredIngredientIds;
        public IReadOnlyList<string> DislikedIngredientIds => dislikedIngredientIds;
        public IReadOnlyList<string> LobbyCharacterIds => lobbyCharacterIds;

#if UNITY_EDITOR
        /// <summary>에디터 도구·테스트에서 초기값을 채울 때만 사용한다.</summary>
        public void EditorSetup(Sprite icon, List<KnowledgeStageMaster> newStages, List<string> preferred,
            List<string> disliked, List<string> characters)
        {
            raceIcon = icon; stages = newStages; preferredIngredientIds = preferred;
            dislikedIngredientIds = disliked; lobbyCharacterIds = characters;
        }
#endif
    }
}
