using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectA.Farm
{
    /// <summary>
    /// 펫 관리 화면 연동 (펫 레벨업·관리 기능은 다른 담당 범위라 여기서는 이동과 복귀만 다룬다).
    /// - Pet Management Scene에 씬 이름을 넣고 Build Settings에 등록하면 그 씬으로 이동한다.
    /// - 씬이 없으면 안내 팝업을 띄운다 (테스트용).
    /// - 펫 관리 씬에서 뒤로 가기를 누를 때 PetManagementBridge.ReturnToFarm()을 호출하면
    ///   농장으로 돌아와 펫 배치창을 다시 열고, 보던 페이지와 선택한 펫을 유지한다.
    /// </summary>
    public class PetManagementLink : MonoBehaviour
    {
        [Tooltip("펫 관리 씬 이름 (비우면 안내 팝업)")]
        [SerializeField] private string petManagementScene = "";
        [SerializeField] private string notReadyTitle = "펫 관리";
        [TextArea] [SerializeField] private string notReadyMessage = "펫 관리 화면은 아직 연결되지 않았어요.\n(테스트 안내: 펫 관리 씬이 준비되면 이 버튼으로 이동합니다)";

        public string SceneName { get => petManagementScene; set => petManagementScene = value; }
        public bool SceneAvailable => !string.IsNullOrEmpty(petManagementScene) && Application.CanStreamedLevelBeLoaded(petManagementScene);

        /// <summary>펫 관리로 이동한다. 씬이 없으면 false (안내 팝업은 호출한 쪽이 띄움).</summary>
        public bool TryOpen(int pageIndex, string selectedPetId, out string title, out string message)
        {
            title = notReadyTitle;
            message = notReadyMessage;
            if (!SceneAvailable) return false;
            PetManagementBridge.SetReturn(SceneManager.GetActiveScene().name, pageIndex, selectedPetId);
            SceneManager.LoadScene(petManagementScene);
            return true;
        }
    }

    /// <summary>펫 관리 화면 ↔ 농장 펫 배치창 사이 연동 정보 (씬이 바뀌어도 유지).</summary>
    public static class PetManagementBridge
    {
        public struct ReturnInfo
        {
            public string farmScene;
            public int pageIndex;
            public string selectedPetId;
        }

        private static ReturnInfo? pending;

        /// <summary>펫 관리에서 돌아올 때 쓸 정보가 있는지</summary>
        public static bool HasReturn => pending.HasValue;

        /// <summary>펫 관리 씬에서 지금 보고 있는 펫 (농장에서 선택한 펫)</summary>
        public static string SelectedPetId => pending?.selectedPetId;

        public static void SetReturn(string farmScene, int pageIndex, string petId) =>
            pending = new ReturnInfo { farmScene = farmScene, pageIndex = pageIndex, selectedPetId = petId };

        /// <summary>펫 관리 씬의 뒤로 가기에서 호출: 농장으로 돌아가 펫 배치창을 다시 연다.</summary>
        public static void ReturnToFarm(string selectedPetId = null)
        {
            if (!pending.HasValue) return;
            var info = pending.Value;
            if (selectedPetId != null) info.selectedPetId = selectedPetId;
            pending = info;
            SceneManager.LoadScene(info.farmScene);
        }

        /// <summary>농장 씬이 시작할 때 호출: 돌아온 정보를 꺼내고 지운다.</summary>
        public static bool TryConsumeReturn(out ReturnInfo info)
        {
            info = pending ?? default;
            bool has = pending.HasValue;
            pending = null;
            return has;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => pending = null;
    }
}
