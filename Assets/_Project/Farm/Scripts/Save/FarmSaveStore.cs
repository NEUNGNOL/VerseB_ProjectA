using UnityEngine;

namespace ProjectA.Farm
{
    /// <summary>농장 저장소. Stage는 메모리에 올려 두고, 실제 기록(flush)은 공용 저장(SaveService.Save)과 함께 한 번에 된다.</summary>
    public interface IFarmSaveStore
    {
        string Read();
        /// <summary>저장할 내용을 올려 둔다 (PlayerPrefs.Save는 공용 저장이 호출).</summary>
        void Stage(string raw);
    }

    /// <summary>
    /// PlayerPrefs 기반 농장 저장소 (공용 저장과 다른 키). WebGL에서는 공용 저장과 같은 IndexedDB에 함께 기록된다.
    /// 공용 저장(SaveData, M1)은 고치지 않는다.
    /// </summary>
    public class PlayerPrefsFarmSaveStore : IFarmSaveStore
    {
        public const string DefaultKey = "ProjectA.Farm.Slot0";
        private readonly string key;
        public PlayerPrefsFarmSaveStore(string slotKey = DefaultKey) { key = slotKey; }
        public string Read() => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
        public void Stage(string raw) => PlayerPrefs.SetString(key, raw);
    }
}
