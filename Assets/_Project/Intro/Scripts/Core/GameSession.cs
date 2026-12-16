using ProjectA.Save;
using UnityEngine;

namespace ProjectA.Core
{
    /// <summary>
    /// 씬이 바뀌어도 유지되는 세션 상태.
    /// Entry 씬(인트로·로비)과 농장 씬이 같은 저장 서비스를 공유하도록 한다.
    /// </summary>
    public static class GameSession
    {
        private static SaveService save;
        private static bool lobbyRequested;
        private static bool seedShopRequested;

        /// <summary>세션의 저장 서비스. 없으면 로컬 저장소로 만든다(아직 불러오지는 않음).</summary>
        public static SaveService GetOrCreateSave()
        {
            if (save == null) save = new SaveService(new LocalSaveStore());
            return save;
        }

        /// <summary>다음에 Entry 씬이 열리면 타이틀 대신 로비를 띄우도록 요청한다.</summary>
        public static void RequestLobbyOnNextEntry() => lobbyRequested = true;

        /// <summary>로비 요청이 있었는지 확인하고 요청을 지운다.</summary>
        public static bool ConsumeLobbyRequest()
        {
            bool requested = lobbyRequested;
            lobbyRequested = false;
            return requested;
        }

        /// <summary>다음에 Entry 씬이 열리면 로비 대신 씨앗 상점을 띄우도록 요청한다 (레스토랑 정산 화면에서 사용).</summary>
        public static void RequestSeedShopOnNextEntry()
        {
            lobbyRequested = true;
            seedShopRequested = true;
        }

        /// <summary>씨앗 상점 요청이 있었는지 확인하고 요청을 지운다.</summary>
        public static bool ConsumeSeedShopRequest()
        {
            bool requested = seedShopRequested;
            seedShopRequested = false;
            return requested;
        }

        // 에디터에서 도메인 리로드 없이 플레이할 때 이전 플레이의 상태가 남지 않게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            save = null;
            lobbyRequested = false;
            seedShopRequested = false;
        }
    }
}
