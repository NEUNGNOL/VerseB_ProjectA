using ProjectA.Core;
using ProjectA.Data.Save;
using ProjectA.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 씬의 시작점 (FarmSystems).
    /// Entry 씬과 같은 저장 서비스(GameSession)를 써서, 씨앗 상점에서 산 씨앗을 씨앗 창고에 보여 준다.
    /// 씨앗 심기·성장·수확·펫 배치는 아직 없다 (추후 구현).
    /// </summary>
    public class FarmSceneController : MonoBehaviour
    {
        [Header("데이터")]
        [Tooltip("씨앗 상점과 같은 씨앗 Master 데이터")]
        [SerializeField] private SeedDatabase database;

        [Header("UI")]
        [SerializeField] private SeedWarehousePanel seedWarehouse;

        [Header("이동")]
        [Tooltip("로비가 있는 씬 이름")]
        [SerializeField] private string entrySceneName = "Entry";

        [Header("Web")]
        [SerializeField] private int targetFrameRate = 60;

        private SaveService save;

        public SeedWarehousePanel Warehouse => seedWarehouse;

        private void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            save = GameSession.GetOrCreateSave();
            // 농장 씬을 에디터에서 바로 실행한 경우: 아직 불러오지 않았으면 여기서 불러온다.
            if (save.Status == SaveLoadStatus.NotLoaded) save.Load();
            seedWarehouse.Initialize();
            seedWarehouse.Close();
        }

        private void OnEnable() => save.DataChanged += OnDataChanged;
        private void OnDisable() => save.DataChanged -= OnDataChanged;

        // ---------- Inspector onClick ----------
        /// <summary>오른쪽 아래 '씨앗 창고' 버튼.</summary>
        public void OnClickSeedWarehouse() => seedWarehouse.Open(save.Data, database);

        /// <summary>오른쪽 위 닫기 버튼: 로비로 돌아간다.</summary>
        public void OnClickClose()
        {
            GameSession.RequestLobbyOnNextEntry();
            SceneManager.LoadScene(entrySceneName);
        }

        private void OnDataChanged(SaveData data)
        {
            if (seedWarehouse.IsOpen) seedWarehouse.Refresh(data, database);
        }
    }
}
