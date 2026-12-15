using System.Collections.Generic;
using System.Text;
using ProjectA.Data.Save;
using ProjectA.Save;
using UnityEditor;
using UnityEngine;

namespace Farm.Editor
{
    /// <summary>
    /// 개발용 메뉴: 게임 세이브의 보유 펫(pets) 중 가챠 펫 목록(GachaDatabase)에 없는 펫을 지운다.
    /// 예전 농장 테스트 펫(pet_pyro, pet_drop, pet_breeze 등)이 세이브에 남아 레스토랑에 안 나오는 것을 정리할 때 쓴다.
    /// - 지울 펫 목록을 확인 창에 먼저 보여 주고, [지우기]를 눌러야만 지운다.
    /// - 밭이나 주방에 배치 중인 펫은 건너뛴다 (밭 저장 데이터가 빈 펫을 가리키지 않도록). 농장에서 먼저 빼 주세요.
    /// - 플레이 중에는 실행하지 않는다 (실행 중인 농장·레스토랑이 들고 있는 세이브와 어긋나지 않도록).
    /// 가챠 코드를 직접 참조하지 않고 GachaDatabase 에셋의 pets → 각 펫의 id를 SerializedObject로 읽는다.
    /// </summary>
    public static class OrphanPetCleaner
    {
        private const string Title = "가챠 목록에 없는 펫 지우기";

        [MenuItem("Tools/테스트 펫/가챠 목록에 없는 펫 지우기")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤 다시 눌러 주세요.", "확인");
                return;
            }

            if (!TryLoadGachaPetIds(out var known)) return;

            var save = new SaveService(new LocalSaveStore());
            save.Load();
            if (save.Status != SaveLoadStatus.Loaded || save.Data == null)
            {
                string why = save.Status == SaveLoadStatus.Corrupted
                    ? $"세이브가 손상됐어요 ({save.LastError})."
                    : "세이브가 아직 없어요. 인트로·프로필을 먼저 끝내 주세요.";
                EditorUtility.DisplayDialog(Title, why, "확인");
                return;
            }

            var pets = save.Data.pets ?? new List<PetState>();
            var remove = new List<PetState>();
            var placed = new List<PetState>();
            foreach (var p in pets)
            {
                if (p == null || known.Contains(p.petId ?? "")) continue;
                if (p.IsWorking) placed.Add(p);
                else remove.Add(p);
            }

            if (remove.Count == 0 && placed.Count == 0)
            {
                EditorUtility.DisplayDialog(Title, $"정리할 펫이 없어요. (보유 펫 {pets.Count}마리 모두 가챠 목록에 있어요)", "확인");
                return;
            }

            var msg = new StringBuilder();
            if (remove.Count > 0)
            {
                msg.AppendLine($"아래 {remove.Count}마리를 세이브에서 지울까요? 되돌릴 수 없어요.");
                foreach (var p in remove) msg.AppendLine($"  · {p.petId}  ({p.instanceId}, Lv.{p.level})");
            }
            if (placed.Count > 0)
            {
                if (msg.Length > 0) msg.AppendLine();
                msg.AppendLine($"배치 중이라 건너뛰는 펫 {placed.Count}마리 (농장·주방에서 먼저 빼 주세요):");
                foreach (var p in placed) msg.AppendLine($"  · {p.petId}  ({p.instanceId}, {p.assignment})");
            }

            if (remove.Count == 0)
            {
                EditorUtility.DisplayDialog(Title, msg.ToString(), "확인");
                return;
            }
            if (!EditorUtility.DisplayDialog(Title, msg.ToString(), "지우기", "취소")) return;

            foreach (var p in remove) pets.Remove(p);
            if (save.Save())
            {
                Debug.Log($"[테스트 펫] 가챠 목록에 없는 펫 {remove.Count}마리를 지웠어요. 남은 보유 펫 {pets.Count}마리.");
            }
            else
            {
                Debug.LogWarning($"[테스트 펫] 저장하지 못해 지우지 않았어요: {save.LastError}");
                EditorUtility.DisplayDialog(Title, $"저장하지 못해 지우지 않았어요.\n{save.LastError}", "확인");
            }
        }

        /// <summary>GachaDatabase 에셋에서 펫 id 목록을 읽는다.</summary>
        private static bool TryLoadGachaPetIds(out HashSet<string> ids)
        {
            ids = new HashSet<string>();
            var db = AssetDatabase.LoadAssetAtPath<ScriptableObject>(RestaurantPetLink.DatabasePath);
            if (db == null)
            {
                EditorUtility.DisplayDialog(Title, $"{RestaurantPetLink.DatabasePath} 이(가) 없어요.", "확인");
                return false;
            }

            var list = new SerializedObject(db).FindProperty("pets");
            if (list == null || !list.isArray)
            {
                EditorUtility.DisplayDialog(Title, "가챠 펫 DB에서 펫 목록(pets)을 찾지 못했어요.", "확인");
                return false;
            }
            for (int i = 0; i < list.arraySize; i++)
            {
                var pet = list.GetArrayElementAtIndex(i).objectReferenceValue;
                if (pet == null) continue;
                var id = new SerializedObject(pet).FindProperty("id");
                if (id != null && !string.IsNullOrEmpty(id.stringValue)) ids.Add(id.stringValue);
            }
            if (ids.Count == 0)
            {
                // 목록이 비어 있으면 모든 펫을 지우게 되므로 멈춘다
                EditorUtility.DisplayDialog(Title, "가챠 펫 목록이 비어 있어서 멈췄어요.", "확인");
                return false;
            }
            return true;
        }
    }
}
