using System;
using UnityEngine;

namespace Farm.Save
{
    /// <summary>
    /// 씬에 하나 두는 저장 진입점. 빌드 종류에 맞는 ISaveService를 고르고,
    /// WebGL에서는 JS의 SendMessage를 받는 수신자 역할도 한다 (그래서 MonoBehaviour).
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        [Tooltip("켜면 저장을 아예 쓰지 않는다 (테스트용)")]
        [SerializeField] private bool disableSave;

        private ISaveService service;
        private WebGLSaveService webGL;

        public bool IsBusy { get; private set; }

        private ISaveService Service
        {
            get
            {
                if (service != null) return service;
#if UNITY_WEBGL && !UNITY_EDITOR
                webGL = new WebGLSaveService(gameObject.name);
                service = webGL;
#else
                service = new LocalFileSaveService();
#endif
                return service;
            }
        }

        public void Load(Action<SaveData> onLoaded)
        {
            if (disableSave) { onLoaded?.Invoke(null); return; }
            IsBusy = true;
            Service.Load(data =>
            {
                IsBusy = false;
                RestaurantLog.Info(data == null ? "[Save] 저장 없음 → 새로 시작" : $"[Save] 불러옴: {data.day}일차, {data.gold}G");
                onLoaded?.Invoke(data);
            });
        }

        public void Save(SaveData data, Action<bool> onDone = null)
        {
            if (disableSave) { onDone?.Invoke(false); return; }
            data.schemaVersion = SaveSerializer.CurrentVersion;
            data.lastSavedAt = DateTime.UtcNow.ToString("o");
            IsBusy = true;
            Service.Save(data, ok =>
            {
                IsBusy = false;
                RestaurantLog.Info(ok ? $"[Save] 저장 완료: {data.day}일차, {data.gold}G" : "[Save] 저장 실패");
                onDone?.Invoke(ok);
            });
        }

        // ----- JS(SendMessage)가 부르는 함수: 이름을 바꾸면 FarmSave.jslib도 같이 바꿔야 한다 -----

        public void OnLoadResult(string json) => webGL?.ReceiveLoad(json);

        public void OnSaveResult(string ok) => webGL?.ReceiveSave(ok);
    }
}
