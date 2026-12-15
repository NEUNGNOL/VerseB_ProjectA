using ProjectA.Core;
using ProjectA.Save;
using UnityEditor;
using UnityEngine;

namespace ProjectA.EditorTools
{
    /// <summary>
    /// 개발용 메뉴: 게임 공용 코인(player.gold)에 테스트 골드를 넣거나 0으로 만든다.
    /// 농장·씨앗 상점·레스토랑·로비가 모두 이 코인을 쓴다.
    /// 플레이 중이면 지금 쓰는 세이브에 바로 넣고 화면도 갱신된다. 플레이 전이면 로컬 저장(PlayerPrefs)에 넣는다.
    /// 세이브가 아직 없으면(인트로·프로필을 안 끝냄) 아무것도 하지 않는다.
    /// </summary>
    public static class TestGoldMenu
    {
        private const string Menu = "Tools/테스트 골드/";

        [MenuItem(Menu + "+1,000G", priority = 0)]
        public static void Add1000() => Add(1000);

        [MenuItem(Menu + "+10,000G", priority = 1)]
        public static void Add10000() => Add(10000);

        [MenuItem(Menu + "+100,000G", priority = 2)]
        public static void Add100000() => Add(100000);

        [MenuItem(Menu + "코인 0으로", priority = 20)]
        public static void ResetToZero()
        {
            if (!Open(out var save)) return;
            int gold = save.Data.player.gold;
            if (gold == 0)
            {
                Debug.Log("[테스트 골드] 이미 0G예요.");
                return;
            }
            Report(save.AddGold(-gold), save, "0으로");
        }

        [MenuItem(Menu + "지금 코인 보기", priority = 40)]
        public static void Show()
        {
            if (!Open(out var save)) return;
            Debug.Log($"[테스트 골드] 지금 코인: {save.Data.player.gold:N0}G");
        }

        private static void Add(int amount)
        {
            if (!Open(out var save)) return;
            Report(save.AddGold(amount), save, $"+{amount:N0}G");
        }

        private static void Report(bool ok, SaveService save, string what)
        {
            if (ok) Debug.Log($"[테스트 골드] {what} → {save.Data.player.gold:N0}G");
            else Debug.LogWarning($"[테스트 골드] {what} 실패: {save.LastError}");
        }

        /// <summary>
        /// 플레이 중: 게임이 쓰는 세이브(GameSession) → 바뀌면 화면이 바로 갱신된다.
        /// 플레이 전: 로컬 저장을 새로 읽는다 (지난 플레이의 묵은 값을 덮어쓰지 않도록).
        /// </summary>
        private static bool Open(out SaveService save)
        {
            save = Application.isPlaying ? GameSession.GetOrCreateSave() : new SaveService(new LocalSaveStore());
            if (save.Status == SaveLoadStatus.NotLoaded) save.Load();

            if (save.Status == SaveLoadStatus.Loaded && save.Data != null) return true;

            string why = save.Status == SaveLoadStatus.Corrupted
                ? $"세이브가 손상됐어요 ({save.LastError})."
                : "세이브가 아직 없어요. 인트로·프로필을 먼저 끝내 주세요.";
            Debug.LogWarning("[테스트 골드] " + why);
            save = null;
            return false;
        }
    }
}
