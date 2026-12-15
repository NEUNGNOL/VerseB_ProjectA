using System.Collections.Generic;
using Farm.Data;
using Farm.Integration;
using Farm.Restaurant;
using UnityEditor;

namespace Farm.Editor
{
    /// <summary>
    /// 마을 인지도 개발용 메뉴. 로컬 게임 세이브(에디터)의 recipeFame에 직접 쓴다.
    /// 이름형 주문을 바로 보고 싶을 때 채우고, 처음부터 다시 볼 때 초기화한다.
    /// </summary>
    public static class RecipeFameDevTools
    {
        [MenuItem("Tools/Farm/마을 인지도 테스트로 채우기 (모든 요리 이름 퍼짐)")]
        public static void FillAll()
        {
            if (!TryOpen(out var store)) return;
            var sales = new Dictionary<string, int>();
            var names = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:RecipeData"))
            {
                var recipe = AssetDatabase.LoadAssetAtPath<RecipeData>(AssetDatabase.GUIDToAssetPath(guid));
                if (recipe == null || string.IsNullOrEmpty(recipe.Id) || sales.ContainsKey(recipe.Id)) continue;
                int need = RecipeFameTracker.DefaultNameKnownSales - store.GetSales(recipe.Id);
                if (need > 0) sales[recipe.Id] = need;
                names.Add(recipe.DisplayName);
            }
            bool ok = store.TryAddSales(sales);
            EditorUtility.DisplayDialog("마을 인지도",
                ok
                    ? $"요리 {names.Count}개의 판매 수를 {RecipeFameTracker.DefaultNameKnownSales}번 이상으로 채웠어요.\n" +
                      "다음 영업부터 이름형 주문이 나올 수 있어요 (그날 주문 유형 풀에 이름형이 있을 때).\n\n" +
                      string.Join(", ", names)
                    : $"저장에 실패했어요: {GameRecipeFame.LastError}",
                "확인");
        }

        [MenuItem("Tools/Farm/마을 인지도 초기화")]
        public static void ClearAll()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("마을 인지도", "플레이 중에는 초기화할 수 없어요. 플레이를 멈춘 뒤 다시 눌러 주세요.", "확인");
                return;
            }
            if (!EditorUtility.DisplayDialog("마을 인지도", "게임 세이브의 요리 판매 수(마을 인지도)를 모두 지울까요?", "지우기", "취소")) return;
            if (!TryOpen(out var store)) return;
            bool ok = store.TryClearAll();
            EditorUtility.DisplayDialog("마을 인지도",
                ok ? "마을 인지도를 모두 지웠어요." : $"저장에 실패했어요: {GameRecipeFame.LastError}", "확인");
        }

        private static bool TryOpen(out SaveServiceRecipeFameStore store)
        {
            if (GameRecipeFame.TryOpen(out store)) return true;
            EditorUtility.DisplayDialog("마을 인지도",
                "게임 세이브가 없거나 손상돼서 쓸 수 없어요. Entry 씬에서 게임을 한 번 시작해 캐릭터를 만든 뒤 다시 눌러 주세요.",
                "확인");
            return false;
        }
    }
}
