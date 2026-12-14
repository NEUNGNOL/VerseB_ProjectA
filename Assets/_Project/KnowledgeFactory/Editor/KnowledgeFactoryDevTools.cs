using ProjectA.Core;
using ProjectA.Data.Master;
using ProjectA.Save;
using UnityEditor;
using UnityEngine;

namespace ProjectA.Knowledge.EditorTools
{
    /// <summary>지식 팩토리 데이터 검사와 테스트용 메뉴.</summary>
    public static class KnowledgeFactoryDevTools
    {
        [MenuItem("ProjectA/Knowledge/데이터 검사")]
        public static void Validate()
        {
            var master = Load<MasterDatabase>();
            int problems = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(KnowledgeFactoryDatabase)))
            {
                var db = AssetDatabase.LoadAssetAtPath<KnowledgeFactoryDatabase>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (string e in db.Validate(master)) { problems++; Debug.LogWarning("[지식 팩토리] " + e, db); }
            }
            Debug.Log(problems == 0 ? "[지식 팩토리] 데이터에 문제가 없어요." : $"[지식 팩토리] 확인할 곳이 {problems}개 있어요.");
        }

        [MenuItem("ProjectA/Knowledge/개발: 코인 +20,000")]
        public static void AddCoins()
        {
            var save = GetSave();
            Debug.Log(save.AddGold(20000)
                ? $"[지식 팩토리] 코인 {save.Data.player.gold:N0}. 지식 팩토리를 열어 둔 상태면 종족 탭을 누르면 표시가 바뀌어요."
                : "[지식 팩토리] 코인을 넣지 못했어요: " + save.LastError);
        }

        [MenuItem("ProjectA/Knowledge/개발: 지식 진행도 초기화")]
        public static void ResetProgress()
        {
            var save = GetSave();
            var db = Load<KnowledgeFactoryDatabase>();
            if (save.Data == null || db == null) return;
            save.Data.knowledge.RemoveAll(k => db.FindStage(k.knowledgeId) != null);
            foreach (var race in db.Races)
                foreach (string id in race.LobbyCharacterIds) save.Data.ownedCharacterIds.Remove(id);
            Debug.Log(save.Save() ? "[지식 팩토리] 해금·수령 기록과 해금 캐릭터를 지웠어요. 코인과 받은 아이템은 그대로예요."
                : "[지식 팩토리] 초기화하지 못했어요: " + save.LastError);
        }

        private static SaveService GetSave()
        {
            // Play 중이면 게임이 쓰는 저장 서비스를, 아니면 저장된 데이터를 새로 불러와 쓴다
            var save = EditorApplication.isPlaying ? GameSession.GetOrCreateSave() : new SaveService(new LocalSaveStore());
            if (save.Status == SaveLoadStatus.NotLoaded) save.Load();
            return save;
        }

        private static T Load<T>() where T : Object
        {
            var guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }
    }
}
