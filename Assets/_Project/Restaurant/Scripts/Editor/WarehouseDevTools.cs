using Farm.Integration;
using ProjectA.Core;
using ProjectA.Save;
using UnityEditor;

namespace Farm.Editor
{
    /// <summary>
    /// 창고 개발용 메뉴. 농장 수확 기능이 생기기 전까지 창고에 재료를 넣어 레스토랑을 시험할 때 쓴다.
    /// 로컬 게임 세이브(에디터)에 직접 쓴다.
    /// </summary>
    public static class WarehouseDevTools
    {
        private const int Amount = 10;
        private static readonly string[] ItemIds = { "ing_potato", "ing_tomato" };

        [MenuItem("Tools/Farm/창고에 테스트 재료 넣기 (감자·토마토 10개씩)")]
        public static void AddTestIngredients()
        {
            var save = GameSession.GetOrCreateSave();
            if (save.Status == SaveLoadStatus.NotLoaded) save.Load();
            if (save.Status != SaveLoadStatus.Loaded)
            {
                EditorUtility.DisplayDialog("창고",
                    save.Status == SaveLoadStatus.Corrupted
                        ? "게임 세이브가 손상돼서 쓸 수 없어요."
                        : "게임 세이브가 아직 없어요. Entry 씬에서 게임을 한 번 시작해 캐릭터를 만든 뒤 다시 눌러 주세요.",
                    "확인");
                return;
            }

            var store = new SaveServiceInventoryStore(save);
            var deltas = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var id in ItemIds) deltas[id] = Amount;
            bool ok = store.TryApply(deltas);

            var lines = new System.Text.StringBuilder();
            foreach (var id in ItemIds) lines.AppendLine($"{id}: {store.GetCount(id)}개");
            EditorUtility.DisplayDialog("창고",
                ok ? $"재료를 {Amount}개씩 넣었어요.\n\n{lines}" : $"저장에 실패했어요: {save.LastError}", "확인");
        }
    }
}
