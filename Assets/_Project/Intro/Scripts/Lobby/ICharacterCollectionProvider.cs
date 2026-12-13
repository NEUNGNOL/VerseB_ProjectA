using System;
using System.Collections.Generic;

namespace ProjectA.Lobby
{
    /// <summary>
    /// "플레이어가 어떤 캐릭터를 가졌고, 로비에 누구를 세웠는가"를 알려 주는 창구.
    /// UI는 이 인터페이스만 본다. 데이터가 가데이터인지 지식팩토리인지는 모른다.
    /// </summary>
    public interface ICharacterCollectionProvider
    {
        /// <summary>획득한 캐릭터 ID 목록(표시 순서).</summary>
        IReadOnlyList<string> OwnedCharacterIds { get; }

        bool IsOwned(string characterId);

        /// <summary>현재 로비 캐릭터 ID. 저장값이 없거나 보유하지 않은 ID면 기본 캐릭터. 보유 캐릭터가 없으면 null.</summary>
        string LobbyCharacterId { get; }

        /// <summary>로비 캐릭터를 바꾸고 저장한다. 보유하지 않은 캐릭터이거나 저장에 실패하면 false(기존 값 유지).</summary>
        bool SelectLobbyCharacter(string characterId);

        /// <summary>획득 목록이 바뀌었을 때.</summary>
        event Action CollectionChanged;

        /// <summary>로비 캐릭터가 바뀌었을 때. 인자는 새 캐릭터 ID.</summary>
        event Action<string> LobbyCharacterChanged;
    }
}
