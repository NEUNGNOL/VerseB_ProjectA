using Farm.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Farm.Editor
{
    /// <summary>
    /// 레스토랑 메인 씬의 라우터에 가챠 펫 DB를 연결한다 (씬을 다시 만들지 않고 이 칸만 채움).
    /// 연결하면 게임 세이브가 있을 때 영업 준비 화면에 보유 펫(가챠 펫)이 나온다.
    /// </summary>
    public static class RestaurantPetLink
    {
        public const string DatabasePath = "Assets/_Project/Gacha/Data/GachaDatabase.asset";
        private const string ScenePath = "Assets/_Project/Scenes/RestaurantMain.unity";

        [MenuItem("Tools/Farm/레스토랑에 가챠 펫 DB 연결")]
        public static void Link()
        {
            var db = AssetDatabase.LoadAssetAtPath<ScriptableObject>(DatabasePath);
            if (db == null)
            {
                EditorUtility.DisplayDialog("가챠 펫 DB 연결", $"{DatabasePath} 이(가) 없어요.", "확인");
                return;
            }
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("가챠 펫 DB 연결", "플레이를 멈춘 뒤 다시 눌러 주세요.", "확인");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var router = Object.FindObjectOfType<RestaurantScreenRouter>();
            if (router == null)
            {
                EditorUtility.DisplayDialog("가챠 펫 DB 연결", "레스토랑 메인 씬에 RestaurantScreenRouter가 없어요.", "확인");
                return;
            }
            var so = new SerializedObject(router);
            so.FindProperty("petDatabase").objectReferenceValue = db;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Restaurant] 가챠 펫 DB를 연결했어요: {ScenePath}");
        }
    }
}
