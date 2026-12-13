using System.Collections.Generic;
using UnityEngine;

namespace ProjectA.Data.Master
{
    /// <summary>
    /// 로비 대표 캐릭터 정의. ID·이름·설명은 공통 베이스(MasterDataEntry)에 있다.
    /// 카드 이미지와 로비 전신 이미지는 서로 독립적으로 교체한다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Master/Character", fileName = "char_")]
    public class CharacterData : MasterDataEntry
    {
        [Header("캐릭터 선택 카드")]
        [Tooltip("선택 팝업 카드에 나오는 세로형 일러스트")]
        [SerializeField] private Sprite cardSprite;
        [Tooltip("카드 일러스트 뒤 배경. 비우면 카드 프리팹의 기본 배경")]
        [SerializeField] private Sprite cardBackgroundSprite;

        [Header("로비 전신 이미지")]
        [Tooltip("투명 배경 PNG 권장. 배경이 불투명하면 로비에 사각형이 보인다")]
        [SerializeField] private Sprite lobbySprite;

        [Header("로비 이미지 보정 (이 캐릭터에만 적용)")]
        [Tooltip("1 = 원래 크기. 발밑을 기준으로 커진다")]
        [Min(0.01f)] [SerializeField] private float lobbyScale = 1f;
        [SerializeField] private float lobbyOffsetX;
        [SerializeField] private float lobbyOffsetY;

        [Header("로비 대사")]
        [Tooltip("위에서부터 차례로 나오고, 끝나면 처음으로 돌아간다. + / - 로 추가·삭제, 왼쪽 손잡이를 끌어 순서 변경")]
        [TextArea(2, 3)] [SerializeField] private List<string> lobbyLines = new List<string>();

        public IReadOnlyList<string> LobbyLines => lobbyLines;
        public Sprite CardSprite => cardSprite;
        public Sprite CardBackgroundSprite => cardBackgroundSprite;
        public Sprite LobbySprite => lobbySprite;
        public float LobbyScale => lobbyScale;
        public Vector2 LobbyOffset => new Vector2(lobbyOffsetX, lobbyOffsetY);
    }
}
