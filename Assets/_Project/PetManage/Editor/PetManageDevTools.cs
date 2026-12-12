using Gacha.Integration;
using UnityEditor;
using UnityEngine;

namespace PetManage.EditorTools
{
    /// <summary>개발용 메뉴: 경험치 · 코인 넣기 (농장 · 레스토랑 경험치 연결 전 레벨업 확인용).</summary>
    public static class PetManageDevTools
    {
        [MenuItem("Tools/Pet Manage/개발: 모든 펫 경험치 +100")]
        public static void AddExp()
        {
            if (!Open(out var store)) return;
            if (store.TryAddExpToAll(100)) Debug.Log("[PetManage] 모든 펫 경험치 +100");
            else Debug.LogWarning($"[PetManage] 경험치를 넣지 못했어요: {GachaStoreFactory.LastError}");
            RefreshScreen();
        }

        [MenuItem("Tools/Pet Manage/개발: 코인 +1000")]
        public static void AddGold()
        {
            if (!Open(out var store)) return;
            if (store.TryAddGold(1000)) Debug.Log($"[PetManage] 코인 +1000 → {store.Gold}");
            else Debug.LogWarning($"[PetManage] 코인을 넣지 못했어요: {GachaStoreFactory.LastError}");
            RefreshScreen();
        }

        private static bool Open(out SaveServiceGachaStore store)
        {
            if (GachaStoreFactory.TryOpen(out store)) return true;
            EditorUtility.DisplayDialog("펫 관리 개발 메뉴",
                "게임 세이브가 없어요. Entry 씬에서 캐릭터를 먼저 만들어 주세요.\n" + GachaStoreFactory.LastError, "확인");
            return false;
        }

        private static void RefreshScreen()
        {
            if (!Application.isPlaying) return;
            var screen = Object.FindObjectOfType<PetManageScreen>();
            if (screen != null) screen.Refresh();
        }
    }
}
