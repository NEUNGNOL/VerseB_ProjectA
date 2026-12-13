using System.Collections.Generic;
using ProjectA.Lobby;
using ProjectA.Save;
using UnityEngine;

namespace ProjectA.Knowledge
{
    /// <summary>
    /// 로비 캐릭터 공급자. 기본 캐릭터 목록 뒤에 공통 저장의 획득 캐릭터(지식 팩토리 5단계 보상)를 이어 붙인다.
    /// </summary>
    public class KnowledgeCharacterProvider : CharacterCollectionProvider
    {
        [Tooltip("처음부터 가진 것으로 칠 캐릭터와 기본 로비 캐릭터 (지금은 M1 가데이터)")]
        [SerializeField] private MockCharacterCollection baseCollection;

        public override IReadOnlyList<string> OwnedCharacterIds
        {
            get
            {
                var owned = new List<string>();
                if (baseCollection != null) Add(owned, baseCollection.OwnedCharacterIds);
                if (Save?.Data != null) Add(owned, Save.Data.ownedCharacterIds);
                return owned;
            }
        }

        protected override string DefaultCharacterId => baseCollection != null ? baseCollection.DefaultCharacterId : null;

        private static void Add(List<string> owned, IReadOnlyList<string> ids)
        {
            foreach (string id in ids)
                if (!string.IsNullOrEmpty(id) && !owned.Contains(id)) owned.Add(id);
        }

        private void OnEnable() { if (baseCollection != null) baseCollection.Changed += RaiseCollectionChanged; }
        private void OnDisable() { if (baseCollection != null) baseCollection.Changed -= RaiseCollectionChanged; }
    }
}
