using System;

namespace Farm.Save
{
    /// <summary>
    /// 저장소 추상화. WebGL은 스레드가 없고 JS가 비동기라서 콜백 방식이다.
    /// - 에디터·PC: LocalFileSaveService (JSON 파일)
    /// - WebGL 빌드: WebGLSaveService (jslib → window.FarmSaveBridge, 실제 저장 위치는 Vite 쪽 JS가 고름)
    /// </summary>
    public interface ISaveService
    {
        /// <summary>저장이 없으면 null을 넘긴다.</summary>
        void Load(Action<SaveData> onLoaded);

        void Save(SaveData data, Action<bool> onDone);
    }
}
