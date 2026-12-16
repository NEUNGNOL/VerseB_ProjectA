using System.Collections.Generic;
using ProjectA.Data.Save;
using ProjectA.Lobby;
using ProjectA.Save;
using UnityEngine;

namespace ProjectA.Knowledge
{
    /// <summary>
    /// 로비 캐릭터 공급자. 성별에 맞는 플레이어 캐릭터를 맨 앞에 두고,
    /// 기본 캐릭터 목록과 공통 저장의 획득 캐릭터(지식 팩토리 5단계 보상)를 이어 붙인다.
    /// </summary>
    public class KnowledgeCharacterProvider : CharacterCollectionProvider
    {
        [Tooltip("처음부터 가진 것으로 칠 캐릭터와 기본 로비 캐릭터 (지금은 M1 가데이터)")]
        [SerializeField] private MockCharacterCollection baseCollection;

        [Header("플레이어 캐릭터 (캐릭터 생성 때 고른 성별로 기본 보유)")]
        [Tooltip("남자를 골랐을 때 가지는 캐릭터 ID (MasterDatabase의 CharacterData)")]
        [SerializeField] private string maleCharacterId = "char_player_male";
        [Tooltip("여자를 골랐을 때 가지는 캐릭터 ID (MasterDatabase의 CharacterData)")]
        [SerializeField] private string femaleCharacterId = "char_player_female";

        private Gender lastGender;

        public override IReadOnlyList<string> OwnedCharacterIds
        {
            get
            {
                var owned = new List<string>();
                string player = PlayerCharacterId;
                if (!string.IsNullOrEmpty(player)) owned.Add(player);
                if (baseCollection != null) Add(owned, baseCollection.OwnedCharacterIds);
                if (Save?.Data != null) Add(owned, Save.Data.ownedCharacterIds);
                return owned;
            }
        }

        protected override string DefaultCharacterId
        {
            get
            {
                string fromBase = baseCollection != null ? baseCollection.DefaultCharacterId : null;
                return !string.IsNullOrEmpty(fromBase) ? fromBase : PlayerCharacterId;
            }
        }

        /// <summary>저장된 성별에 맞는 플레이어 캐릭터. 성별을 아직 안 골랐으면 없음.</summary>
        private string PlayerCharacterId
        {
            get
            {
                var gender = Save?.Data?.player != null ? Save.Data.player.gender : Gender.None;
                return gender == Gender.Female ? femaleCharacterId
                     : gender == Gender.Male ? maleCharacterId
                     : null;
            }
        }

        public override void Initialize(SaveService save)
        {
            if (Save != null) Save.DataChanged -= OnDataChanged;
            base.Initialize(save);
            lastGender = save?.Data?.player != null ? save.Data.player.gender : Gender.None;
            if (save != null) save.DataChanged += OnDataChanged;
        }

        /// <summary>프로필에서 성별을 바꾸면 플레이어 캐릭터도 바뀌므로 목록을 다시 알린다.</summary>
        private void OnDataChanged(SaveData data)
        {
            var gender = data?.player != null ? data.player.gender : Gender.None;
            if (gender == lastGender) return;
            lastGender = gender;
            RaiseCollectionChanged();
        }

        private static void Add(List<string> owned, IReadOnlyList<string> ids)
        {
            foreach (string id in ids)
                if (!string.IsNullOrEmpty(id) && !owned.Contains(id)) owned.Add(id);
        }

        private void OnEnable() { if (baseCollection != null) baseCollection.Changed += RaiseCollectionChanged; }
        private void OnDisable() { if (baseCollection != null) baseCollection.Changed -= RaiseCollectionChanged; }

        private void OnDestroy() { if (Save != null) Save.DataChanged -= OnDataChanged; }
    }
}
