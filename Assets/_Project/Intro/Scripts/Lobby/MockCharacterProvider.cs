using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Lobby
{
    /// <summary>가데이터 공급자. 지식팩토리가 만들어지면 실제 획득 데이터 공급자로 교체한다.</summary>
    public class MockCharacterProvider : CharacterCollectionProvider
    {
        [SerializeField] private MockCharacterCollection collection;

        public override IReadOnlyList<string> OwnedCharacterIds =>
            collection != null ? collection.OwnedCharacterIds : Array.Empty<string>();

        protected override string DefaultCharacterId => collection != null ? collection.DefaultCharacterId : null;

        private void OnEnable() { if (collection != null) collection.Changed += RaiseCollectionChanged; }
        private void OnDisable() { if (collection != null) collection.Changed -= RaiseCollectionChanged; }
    }
}
