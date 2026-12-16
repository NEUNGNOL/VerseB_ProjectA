using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// 상단 메뉴(≡) 버튼으로 여는 메뉴: 제목 "메뉴" + 안내 문구 + [계속하기] / [로비로 가기] / [설정 (개발중)].
    /// 열려 있는 동안 Time.timeScale = 0 이라 조리 타이머와 자동 서빙이 멈춘다.
    /// 씬을 다시 만들지 않아도 되도록 실행 중에 만든다 (정산 화면의 '로비로' 버튼과 같은 방식).
    /// </summary>
    public class PauseMenuView : MonoBehaviour
    {
        public const string RootName = "PauseMenu";

        private TMP_Text messageText;
        private Button resumeButton;
        private Button lobbyButton;
        private Button settingsButton;
        private bool paused;

        public event Action ResumePressed;
        public event Action LobbyPressed;

        public bool IsOpen => paused;

        /// <summary>캔버스 맨 위에 메뉴를 만든다. 이미 있으면 그대로 돌려준다.</summary>
        public static PauseMenuView Ensure(Transform canvasRoot)
        {
            var existing = canvasRoot.Find(RootName);
            if (existing != null && existing.TryGetComponent<PauseMenuView>(out var view)) return view;

            // 런타임에는 UiFactory.Font가 비어 있으므로 화면에 이미 있는 글자의 폰트(한글 SDF)를 빌려 쓴다
            var sample = canvasRoot.GetComponentInChildren<TMP_Text>(true);
            var font = sample != null ? sample.font : null;

            var root = UiFactory.Stretch(canvasRoot, RootName);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = UiTheme.Dim; // 뒤 화면 클릭을 막는다
            view = root.gameObject.AddComponent<PauseMenuView>();

            // 메뉴 창이라 "일시정지"라고 쓰지 않는다 (열려 있는 동안 시간은 그대로 멈춘다)
            var panel = UiFactory.Box(root, "Panel", Vector2.zero, new Vector2(720, 640), UiTheme.Panel, true, true).transform;
            UiFactory.Label(panel, "Title", "메뉴", 44, new Vector2(0, 250), new Vector2(640, 70), UiTheme.Text);
            view.messageText = UiFactory.Label(panel, "Message", "", 26, new Vector2(0, 150), new Vector2(620, 110), UiTheme.Text);
            view.resumeButton = UiFactory.CreateButton(panel, "ResumeButton", "계속하기", new Vector2(0, 30),
                new Vector2(360, 80), UiTheme.Green, UiTheme.TextLight, 30);
            view.lobbyButton = UiFactory.CreateButton(panel, "LobbyButton", "로비로 가기", new Vector2(0, -80),
                new Vector2(360, 80), UiTheme.Orange, UiTheme.TextLight, 30);
            // 설정: 아직 기능이 없어서 눌리지 않는 회색 버튼으로 둔다
            view.settingsButton = UiFactory.CreateButton(panel, "SettingsButton", "설정 (개발중)", new Vector2(0, -190),
                new Vector2(360, 80), UiTheme.Grey, UiTheme.Text, 30);
            view.settingsButton.interactable = false;

            if (font != null)
            {
                foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) t.font = font;
            }

            view.resumeButton.onClick.AddListener(() => view.ResumePressed?.Invoke());
            view.lobbyButton.onClick.AddListener(() => view.LobbyPressed?.Invoke());
            root.SetAsLastSibling();
            root.gameObject.SetActive(false);
            return view;
        }

        /// <summary>메뉴를 연다. message는 로비로 가면 어떻게 되는지 알려 주는 안내 문구.</summary>
        public void Open(string message)
        {
            messageText.text = message;
            SetInteractable(true);
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            SetPaused(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
            SetPaused(false);
        }

        /// <summary>메뉴를 막는다 (로비로 가는 중 두 번 누름 방지).</summary>
        public void SetInteractable(bool value)
        {
            resumeButton.interactable = value;
            lobbyButton.interactable = value;
        }

        private void SetPaused(bool value)
        {
            paused = value;
            Time.timeScale = value ? 0f : 1f;
        }

        // 씬을 떠나거나 메뉴가 사라질 때 시간이 멈춘 채로 남지 않게 한다.
        private void OnDisable()
        {
            if (paused) SetPaused(false);
        }

        private void OnDestroy()
        {
            if (paused) SetPaused(false);
        }
    }
}
