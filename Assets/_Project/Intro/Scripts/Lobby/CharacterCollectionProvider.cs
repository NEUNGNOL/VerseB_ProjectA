using System;
using System.Collections.Generic;
using ProjectA.Save;
using UnityEngine;

namespace ProjectA.Lobby
{
    /// <summary>
    /// 공급자 공통 베이스. 로비 캐릭터 선택·저장·기본값 대체는 여기서 처리하고,
    /// 자식 클래스는 "획득 목록"과 "기본 캐릭터"만 정한다.
    /// 지식팩토리 연동 시 이 클래스를 상속한 컴포넌트를 LobbySystems의 MockCharacterProvider 자리에 넣으면 된다.
    /// </summary>
    public abstract class CharacterCollectionProvider : MonoBehaviour, ICharacterCollectionProvider
    {
        protected SaveService Save { get; private set; }

        public abstract IReadOnlyList<string> OwnedCharacterIds { get; }
        protected abstract string DefaultCharacterId { get; }

        public event Action CollectionChanged;
        public event Action<string> LobbyCharacterChanged;

        public virtual void Initialize(SaveService save) => Save = save;

        public bool IsOwned(string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return false;
            foreach (string id in OwnedCharacterIds)
                if (id == characterId) return true;
            return false;
        }

        public string LobbyCharacterId
        {
            get
            {
                string saved = Save?.Data?.lobbyCharacterId;
                if (IsOwned(saved)) return saved;
                // 저장값은 지우지 않는다. 획득 목록이 나중에 돌아오면 원래 선택도 돌아온다.
                if (IsOwned(DefaultCharacterId)) return DefaultCharacterId;
                foreach (string id in OwnedCharacterIds)
                    if (!string.IsNullOrEmpty(id)) return id;
                return null;
            }
        }

        public bool SelectLobbyCharacter(string characterId)
        {
            if (Save == null || !IsOwned(characterId)) return false;
            if (!Save.SetLobbyCharacter(characterId)) return false;
            LobbyCharacterChanged?.Invoke(characterId);
            return true;
        }

        protected void RaiseCollectionChanged() => CollectionChanged?.Invoke();
    }
}
