using ProjectA.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Gacha.EditorTools
{
    /// <summary>
    /// 로비 프리팹(팀 파일)에 가챠 버튼을 넣는다.
    /// 프리팹 YAML을 손으로 고치지 않으려고, 옆에 있는 '펫 관리' 버튼을 복제해서 만든다:
    /// '준비 중' 컴포넌트를 떼고, 누르면 LobbyScreen.OnClickGacha()를 부르게 한다.
    /// 이미 GachaButton이 있으면 아무것도 하지 않는다.
    /// </summary>
    public static class GachaLobbyButtonInstaller
    {
        private const string LobbyPrefabPath = "Assets/_Project/Intro/Prefabs/UI/Screens/LobbyScreen.prefab";
        private const string ButtonName = "GachaButton";
        private const string TemplateFeature = "펫 관리";
        private const string TemplateName = "PetManageButton";

        [MenuItem("Tools/Gacha/로비에 가챠 버튼 넣기")]
        public static void Install()
        {
            var root = PrefabUtility.LoadPrefabContents(LobbyPrefabPath);
            try
            {
                if (FindChild(root.transform, ButtonName) != null)
                {
                    Debug.Log("[GachaLobbyButtonInstaller] 로비에 이미 가챠 버튼이 있어요.");
                    return;
                }

                var lobby = root.GetComponent<LobbyScreen>();
                if (lobby == null)
                {
                    Debug.LogError("[GachaLobbyButtonInstaller] 로비 프리팹 루트에서 LobbyScreen을 찾지 못했어요.");
                    return;
                }

                // '준비 중' 상태의 펫 관리 버튼을 먼저 찾고, 이미 연결돼 '준비 중'이 떼어졌으면 이름으로 찾는다.
                GameObject template = null;
                foreach (var b in root.GetComponentsInChildren<ComingSoonButton>(true))
                    if (b.FeatureName == TemplateFeature) template = b.gameObject;
                if (template == null)
                {
                    var byName = FindChild(root.transform, TemplateName);
                    if (byName != null) template = byName.gameObject;
                }
                if (template == null)
                {
                    Debug.LogError($"[GachaLobbyButtonInstaller] 로비 프리팹에서 '{TemplateFeature}' 버튼({TemplateName})을 찾지 못했어요.");
                    return;
                }

                var copy = Object.Instantiate(template, template.transform.parent);
                copy.name = ButtonName;
                copy.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + 1);
                var comingSoon = copy.GetComponent<ComingSoonButton>();
                if (comingSoon != null) Object.DestroyImmediate(comingSoon);

                var button = copy.GetComponent<Button>();
                if (button == null)
                {
                    Debug.LogError("[GachaLobbyButtonInstaller] 복제한 버튼에 Button 컴포넌트가 없어요.");
                    return;
                }
                button.onClick = new Button.ButtonClickedEvent();
                UnityEventTools.AddPersistentListener(button.onClick, new UnityAction(lobby.OnClickGacha));

                foreach (var label in copy.GetComponentsInChildren<TMP_Text>(true))
                    if (label.text.Contains(TemplateFeature)) label.text = "가챠";

                PrefabUtility.SaveAsPrefabAsset(root, LobbyPrefabPath);
                Debug.Log("[GachaLobbyButtonInstaller] 로비에 가챠 버튼을 넣었어요. 위치·아이콘은 프리팹에서 다듬어 주세요.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Transform FindChild(Transform parent, string name)
        {
            foreach (var t in parent.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}
