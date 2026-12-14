using ProjectA.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PetManage.EditorTools
{
    /// <summary>
    /// 로비 프리팹(팀 파일)의 '펫 관리' 버튼을 실제 화면에 연결한다:
    /// '준비 중' 컴포넌트(ComingSoonButton)를 떼고, 누르면 LobbyScreen.OnClickPetManage()를 부르게 한다.
    /// 이미 연결돼 있으면 아무것도 하지 않는다. (가챠 버튼은 이 버튼을 복제해 만들었으니, 가챠 버튼을 먼저 넣어 두세요.)
    /// </summary>
    public static class PetManageLobbyButtonInstaller
    {
        private const string LobbyPrefabPath = "Assets/_Project/Intro/Prefabs/UI/Screens/LobbyScreen.prefab";
        private const string FeatureName = "펫 관리";

        [MenuItem("Tools/Pet Manage/로비 '펫 관리' 버튼 연결")]
        public static void Install()
        {
            var root = PrefabUtility.LoadPrefabContents(LobbyPrefabPath);
            try
            {
                var lobby = root.GetComponent<LobbyScreen>();
                ComingSoonButton target = null;
                foreach (var b in root.GetComponentsInChildren<ComingSoonButton>(true))
                    if (b.FeatureName == FeatureName) target = b;

                if (lobby == null)
                {
                    Debug.LogError("[PetManageLobbyButtonInstaller] 로비 프리팹에서 LobbyScreen을 찾지 못했어요.");
                    return;
                }
                if (target == null)
                {
                    Debug.Log("[PetManageLobbyButtonInstaller] '준비 중'인 펫 관리 버튼이 없어요. 이미 연결된 것 같아요.");
                    return;
                }

                var go = target.gameObject;
                var button = go.GetComponent<Button>();
                if (button == null)
                {
                    Debug.LogError("[PetManageLobbyButtonInstaller] 펫 관리 버튼에 Button 컴포넌트가 없어요.");
                    return;
                }
                Object.DestroyImmediate(target);
                button.onClick = new Button.ButtonClickedEvent();
                UnityEventTools.AddPersistentListener(button.onClick, new UnityAction(lobby.OnClickPetManage));

                PrefabUtility.SaveAsPrefabAsset(root, LobbyPrefabPath);
                Debug.Log("[PetManageLobbyButtonInstaller] 로비 '펫 관리' 버튼을 펫 관리 씬에 연결했어요.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
