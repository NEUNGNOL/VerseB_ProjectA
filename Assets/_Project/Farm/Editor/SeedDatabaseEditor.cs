using UnityEditor;
using UnityEngine;

namespace ProjectA.Farm.Editor
{
    /// <summary>
    /// SeedDatabase Inspector 위쪽에 데이터 검사 결과를 보여 준다 (ID 중복, 빈 값, 잘못된 가격·성장 시간·수확량).
    /// 메뉴 ProjectA/Farm/씨앗 데이터 검사 로도 전체 SeedDatabase를 검사할 수 있다.
    /// </summary>
    [CustomEditor(typeof(SeedDatabase))]
    public class SeedDatabaseEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var db = (SeedDatabase)target;
            var errors = db.Validate();
            if (errors.Count == 0)
                EditorGUILayout.HelpBox($"데이터 검사 통과 · 씨앗 {db.Seeds.Count}개 (상점 노출 {db.GetShopSeeds().Count}개)", MessageType.Info);
            else
                EditorGUILayout.HelpBox("데이터 문제 " + errors.Count + "개\n- " + string.Join("\n- ", errors), MessageType.Error);
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }

        [MenuItem("ProjectA/Farm/씨앗 데이터 검사")]
        public static void ValidateAll()
        {
            int problems = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:SeedDatabase"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var db = AssetDatabase.LoadAssetAtPath<SeedDatabase>(path);
                foreach (var e in db.Validate()) { Debug.LogError($"[씨앗 데이터] {path}: {e}", db); problems++; }
            }
            if (problems == 0) Debug.Log("[씨앗 데이터] 문제 없음");
            EditorUtility.DisplayDialog("씨앗 데이터 검사", problems == 0 ? "문제 없음" : $"문제 {problems}개 — Console을 확인하세요.", "확인");
        }
    }
}
