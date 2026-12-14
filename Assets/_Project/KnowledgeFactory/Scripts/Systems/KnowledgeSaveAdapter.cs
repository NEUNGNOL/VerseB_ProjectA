using System;
using ProjectA.Data.Save;
using ProjectA.Save;
using UnityEngine;

namespace ProjectA.Knowledge
{
    /// <summary>
    /// 지식 팩토리와 공통 저장 데이터 사이의 창구. 코인·인벤토리·지식 진행도 모두 공통 SaveData를 그대로 쓴다.
    /// </summary>
    public class KnowledgeSaveAdapter
    {
        private readonly SaveService save;
        private bool busy;

        public KnowledgeSaveAdapter(SaveService save) => this.save = save ?? throw new ArgumentNullException(nameof(save));

        public bool IsAvailable => save.Data != null && !save.IsWriteBlocked;
        public SaveData Data => save.Data;
        public int Gold => save.Data != null ? save.Data.player.gold : 0;

        public KnowledgeState Find(string knowledgeId) =>
            save.Data?.knowledge.Find(k => k != null && k.knowledgeId == knowledgeId);

        /// <summary>
        /// 여러 값을 한 번에 바꾸고 저장한다. 도중에 예외가 나거나 저장에 실패하면 전부 원래 값으로 되돌리고 false.
        /// </summary>
        public bool TryCommit(Action<SaveData> change)
        {
            if (!IsAvailable || busy) return false;
            busy = true;
            string before = JsonUtility.ToJson(save.Data);
            bool ok = false;
            try
            {
                change(save.Data);
                ok = save.Save();
            }
            catch (Exception e) { Debug.LogException(e); }
            finally
            {
                if (!ok) JsonUtility.FromJsonOverwrite(before, save.Data);
                busy = false;
            }
            return ok;
        }
    }
}
