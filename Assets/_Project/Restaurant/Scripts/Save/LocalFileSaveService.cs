using System;
using System.IO;
using UnityEngine;

namespace Farm.Save
{
    /// <summary>에디터·PC용: persistentDataPath 아래 JSON 파일 하나.</summary>
    public class LocalFileSaveService : ISaveService
    {
        public const string FileName = "farm_save.json";

        public string FilePath { get; }

        public LocalFileSaveService(string filePath = null)
        {
            FilePath = filePath ?? Path.Combine(Application.persistentDataPath, FileName);
        }

        public void Load(Action<SaveData> onLoaded)
        {
            SaveData data = null;
            try
            {
                if (File.Exists(FilePath)) data = SaveSerializer.FromJson(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] 파일을 읽지 못했어요: {e.Message}");
            }
            onLoaded?.Invoke(data);
        }

        public void Save(SaveData data, Action<bool> onDone)
        {
            bool ok = false;
            try
            {
                var dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                // 쓰다가 끊겨도 기존 저장이 깨지지 않게 임시 파일에 쓰고 바꿔치기
                var temp = FilePath + ".tmp";
                File.WriteAllText(temp, SaveSerializer.ToJson(data));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(temp, FilePath);
                ok = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] 파일에 저장하지 못했어요: {e.Message}");
            }
            onDone?.Invoke(ok);
        }

        public void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
