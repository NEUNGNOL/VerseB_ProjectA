using System;
using UnityEngine;

namespace ProjectA.Save
{
    /// <summary>
    /// PlayerPrefs 기반 로컬 저장소. WebGL에서는 브라우저 IndexedDB에 기록된다.
    /// </summary>
    public class LocalSaveStore : ISaveStore
    {
        private readonly string key;
        private readonly string backupKey;

        public LocalSaveStore(string slotKey = "ProjectA.Save.Slot0")
        {
            key = slotKey;
            backupKey = slotKey + ".CorruptedBackup";
        }

        public bool HasData() => PlayerPrefs.HasKey(key);

        public bool TryRead(out string raw, out string error)
        {
            raw = null;
            error = null;
            try
            {
                raw = PlayerPrefs.GetString(key, null);
                return true;
            }
            catch (Exception e)
            {
                error = "저장소를 읽을 수 없습니다: " + e.Message;
                return false;
            }
        }

        public bool TryWrite(string raw, out string error)
        {
            error = null;
            try
            {
                PlayerPrefs.SetString(key, raw);
                PlayerPrefs.Save(); // WebGL: IndexedDB로 즉시 flush
                return true;
            }
            catch (Exception e) // 용량 초과(PlayerPrefsException) 등
            {
                error = "저장에 실패했습니다: " + e.Message;
                return false;
            }
        }

        public bool TryBackup(string raw, out string error)
        {
            error = null;
            try
            {
                PlayerPrefs.SetString(backupKey, raw ?? "");
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception e)
            {
                error = "손상 데이터 백업에 실패했습니다: " + e.Message;
                return false;
            }
        }

        public void Delete()
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
