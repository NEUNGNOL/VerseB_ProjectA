using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Farm.Save
{
    /// <summary>
    /// WebGL용: Plugins/WebGL/FarmSave.jslib을 통해 window.FarmSaveBridge를 부른다.
    /// 결과는 JS가 SendMessage(게임오브젝트, "OnLoadResult"/"OnSaveResult")로 돌려준다 → SaveSystem이 받아 넘긴다.
    /// 어디에 저장할지(localStorage / Verse8)는 유니티가 아니라 Vite 쪽 FarmSaveBridge.js가 정한다.
    /// </summary>
    public class WebGLSaveService : ISaveService
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void FarmSave_Load(string receiverName);
        [DllImport("__Internal")] private static extern void FarmSave_Save(string json, string receiverName);
#else
        private static void FarmSave_Load(string receiverName) =>
            Debug.LogWarning("[Save] WebGL 빌드에서만 동작해요.");
        private static void FarmSave_Save(string json, string receiverName) =>
            Debug.LogWarning("[Save] WebGL 빌드에서만 동작해요.");
#endif

        private readonly string receiverName;
        private Action<SaveData> pendingLoad;
        private Action<bool> pendingSave;

        public WebGLSaveService(string receiverGameObjectName)
        {
            receiverName = receiverGameObjectName;
        }

        public void Load(Action<SaveData> onLoaded)
        {
            pendingLoad = onLoaded;
            FarmSave_Load(receiverName);
        }

        public void Save(SaveData data, Action<bool> onDone)
        {
            pendingSave = onDone;
            FarmSave_Save(SaveSerializer.ToJson(data), receiverName);
        }

        /// <summary>JS → SaveSystem.OnLoadResult → 여기. 빈 문자열이면 저장 없음.</summary>
        public void ReceiveLoad(string json)
        {
            var callback = pendingLoad;
            pendingLoad = null;
            callback?.Invoke(SaveSerializer.FromJson(json));
        }

        /// <summary>JS → SaveSystem.OnSaveResult → 여기. "1"이면 성공.</summary>
        public void ReceiveSave(string ok)
        {
            var callback = pendingSave;
            pendingSave = null;
            callback?.Invoke(ok == "1");
        }
    }
}
