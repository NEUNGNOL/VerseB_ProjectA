using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Lobby
{
    /// <summary>테스트용 획득 캐릭터 목록. 실제 플레이어 저장 데이터와는 별개다.</summary>
    [CreateAssetMenu(menuName = "ProjectA/Lobby/Mock Character Collection", fileName = "MockCharacterCollection")]
    public class MockCharacterCollection : ScriptableObject
    {
        [Tooltip("획득한 것으로 칠 캐릭터 ID. 여기서 추가·삭제하면 팝업 카드도 늘고 준다")]
        [SerializeField] private List<string> ownedCharacterIds = new List<string>();
        [Tooltip("아직 고른 적이 없을 때 로비에 세울 캐릭터 ID")]
        [SerializeField] private string defaultCharacterId;

        public IReadOnlyList<string> OwnedCharacterIds => ownedCharacterIds;
        public string DefaultCharacterId => defaultCharacterId;

        /// <summary>플레이 중 Inspector에서 목록을 고쳤을 때.</summary>
        public event Action Changed;

#if UNITY_EDITOR
        // OnValidate 안에서는 UI를 만들 수 없어 다음 틱에 알린다
        private void OnValidate() => UnityEditor.EditorApplication.delayCall += () => Changed?.Invoke();
#endif
    }
}
