using Farm.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectA.CustomerNotes.EditorTools
{
    public static class CustomerNoteMenu
    {
        private const string PrefabPath = "Assets/_Project/CustomerNote/Prefabs/CustomerNotePanel.prefab";

        /// <summary>레스토랑 씬을 메뉴로 다시 만들면 손님 노트가 사라지므로, 그때 다시 넣는 용도.</summary>
        [MenuItem("ProjectA/Customer Note/열린 레스토랑 씬에 손님 노트 넣기")]
        public static void AddToOpenScene()
        {
            var screen = Object.FindObjectOfType<OrderScreenView>(true);
            if (screen == null) { Debug.LogWarning("[손님 노트] 열린 씬에 주문 화면(OrderScreenView)이 없어요."); return; }
            var old = screen.GetComponentInChildren<CustomerNotePanel>(true);
            if (old != null) { Debug.Log("[손님 노트] 이미 들어 있어요.", old); return; }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, screen.transform);
            Undo.RegisterCreatedObjectUndo(go, "손님 노트 넣기");
            var panel = new SerializedObject(go.GetComponent<CustomerNotePanel>());
            panel.FindProperty("restaurant").objectReferenceValue = Object.FindObjectOfType<RestaurantScreenRouter>(true);
            panel.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(go.scene);
            Debug.Log("[손님 노트] 주문 화면에 넣었어요. 씬을 저장하세요.", go);
        }

        [MenuItem("ProjectA/Customer Note/데이터 검사")]
        public static void Validate()
        {
            int problems = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(CustomerNoteSettings)))
            {
                var settings = AssetDatabase.LoadAssetAtPath<CustomerNoteSettings>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (string e in settings.Validate()) { problems++; Debug.LogWarning("[손님 노트] " + e, settings); }
            }
            Debug.Log(problems == 0 ? "[손님 노트] 데이터에 문제가 없어요." : $"[손님 노트] 확인할 곳이 {problems}개 있어요.");
        }
    }
}
