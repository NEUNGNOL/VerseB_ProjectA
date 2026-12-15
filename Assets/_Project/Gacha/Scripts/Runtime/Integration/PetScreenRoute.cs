using UnityEngine.SceneManagement;

namespace Gacha.Integration
{
    /// <summary>
    /// 펫 관리 씬으로 가고 돌아오는 길. 가챠(내 펫 · 상세보기)는 여기로 열고,
    /// 로비는 팀 코드(LobbyScreen.OnClickPetManage)에서 씬 이름만으로 연다 (이때는 돌아갈 곳이 로비).
    /// 요청은 펫 관리 화면이 한 번 읽으면 지워져서, 다음에 로비에서 열 때 남지 않는다.
    /// </summary>
    public static class PetScreenRoute
    {
        public const string SceneName = "PetManage";
        public const string EntrySceneName = "Entry";

        private static string returnScene;
        private static string focusPetId;
        private static string focusInstanceId;

        /// <param name="from">뒤로 가기로 돌아올 씬 (예: "Gacha")</param>
        /// <param name="petId">먼저 고를 펫 종류 (상세보기). 같은 종류가 여럿이면 가장 최근에 얻은 펫</param>
        /// <param name="instanceId">농장에서 선택한 개체. 같은 종류가 여럿일 때 구분한다.</param>
        public static void Open(string from, string petId = null, string instanceId = null)
        {
            returnScene = from;
            focusPetId = petId;
            focusInstanceId = instanceId;
            SceneManager.LoadScene(SceneName);
        }

        /// <summary>펫 관리 화면이 시작할 때 한 번 읽는다. 돌아갈 씬이 없으면 로비.</summary>
        public static void Consume(out string from, out string petId, out string instanceId)
        {
            from = string.IsNullOrEmpty(returnScene) ? null : returnScene;
            petId = focusPetId;
            instanceId = focusInstanceId;
            returnScene = null;
            focusPetId = null;
            focusInstanceId = null;
        }

        /// <summary>돌아가기. from이 없으면 Entry 씬을 열어 로비로 간다.</summary>
        public static void Back(string from)
        {
            if (string.IsNullOrEmpty(from) || from == EntrySceneName)
            {
                GachaStoreFactory.RequestLobbyOnNextEntry();
                SceneManager.LoadScene(EntrySceneName);
                return;
            }
            SceneManager.LoadScene(from);
        }
    }
}
