#if UNITY_EDITOR || DEVELOPMENT_BUILD
using ProjectA.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectA.Knowledge
{
    /// <summary>
    /// 임시 개발자 모드. 지식 팩토리 화면 왼쪽 아래에 테스트 버튼을 띄운다.
    /// 씬·프리팹·다른 코드에서 참조하지 않으므로 DevMode 폴더를 지우면 그대로 사라진다.
    /// 에디터와 Development Build에서만 동작하고 실제 배포 빌드에는 들어가지 않는다.
    /// </summary>
    public class KnowledgeFactoryDevMode : MonoBehaviour
    {
        private const int Coins = 20000;

        private KnowledgeFactoryController factory;
        private bool open = true;
        private string message = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var controller = FindObjectOfType<KnowledgeFactoryController>();
            if (controller == null || controller.gameObject.scene != scene) return;
            var go = new GameObject("DevMode (임시)");
            SceneManager.MoveGameObjectToScene(go, scene); // 레스토랑 위에 띄웠을 때도 지식 팩토리와 함께 사라지게
            go.AddComponent<KnowledgeFactoryDevMode>().factory = controller;
        }

        public void AddCoins() => Done(GameSession.GetOrCreateSave().AddGold(Coins), $"코인 +{Coins:N0}");

        public void UnlockNext() => Done(UnlockRace(CurrentRace, 1), "다음 단계 해금");

        public void UnlockCurrentRace() => Done(UnlockRace(CurrentRace, int.MaxValue), CurrentRace.DisplayName + " 모두 해금");

        public void UnlockEverything()
        {
            bool ok = true;
            foreach (var race in factory.Database.Races) ok &= UnlockRace(race, int.MaxValue);
            Done(ok, "전체 해금");
        }

        /// <summary>해금·수령 기록과 5단계 보상 캐릭터를 지운다. 코인과 받은 아이템은 그대로 둔다.</summary>
        public void ResetProgress()
        {
            bool ok = new KnowledgeSaveAdapter(GameSession.GetOrCreateSave()).TryCommit(data =>
            {
                data.knowledge.RemoveAll(k => k != null && factory.Database.FindStage(k.knowledgeId) != null);
                foreach (var race in factory.Database.Races)
                    foreach (string id in race.LobbyCharacterIds) data.ownedCharacterIds.Remove(id);
            });
            Done(ok, "해금 초기화");
        }

        private RaceMaster CurrentRace => factory.Database.FindRace(factory.Runtime.SelectedRaceId);

        // 실제 해금과 같은 길을 쓰되, 비용만큼 코인을 먼저 채워서 보유 코인은 줄지 않는다
        private bool UnlockRace(RaceMaster race, int count)
        {
            foreach (var stage in race.Stages)
            {
                if (count <= 0) break;
                if (factory.Progress.IsUnlocked(stage)) continue;
                if (!GameSession.GetOrCreateSave().AddGold(stage.UnlockCoinCost)) return false;
                if (factory.Progress.TryUnlock(stage.Id) != UnlockResult.Success) return false;
                count--;
            }
            return true;
        }

        private void Done(bool ok, string what)
        {
            message = ok ? what + " 완료" : what + " 실패";
            factory.SelectRace(factory.Runtime.SelectedRaceId); // 화면 다시 그리기
        }

        private void OnGUI()
        {
            if (factory == null || factory.Runtime.AnyPopupOpen || CurrentRace == null) return;
            float scale = Mathf.Sqrt(Screen.width / 1920f * (Screen.height / 1080f)); // 화면 Canvas와 같은 배율
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var button = new GUIStyle(GUI.skin.button) { fontSize = 20 };
            var label = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            label.normal.textColor = Color.black;

            const float width = 230f, height = 38f, step = 42f;
            float x = 16f + Screen.safeArea.xMin / scale, y = Screen.height / scale - 16f - height;
            bool Button(string text)
            {
                bool clicked = GUI.Button(new Rect(x, y, width, height), text, button);
                y -= step;
                return clicked;
            }

            if (Button(open ? "개발자 모드 접기" : "개발자 모드")) open = !open;
            if (!open) return;
            if (Button("해금 초기화")) ResetProgress();
            if (Button("전체 해금")) UnlockEverything();
            if (Button("이 종족 모두 해금")) UnlockCurrentRace();
            if (Button("다음 단계 해금")) UnlockNext();
            if (Button($"코인 +{Coins:N0}")) AddCoins();
            GUI.Label(new Rect(x, y + 8f, width, 30f), message, label);
        }
    }
}
#endif
