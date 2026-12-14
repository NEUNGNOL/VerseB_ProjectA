using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gacha.UI
{
    /// <summary>
    /// 안내 팝업 (티켓 부족 · 펫 관리 칸 부족 · 저장 실패 등).
    /// 확인 버튼 하나, 필요하면 보조 버튼(예: '광고 보기', '돌려보내기')을 하나 더 보여 준다.
    /// </summary>
    public class GachaNoticePopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button okButton;
        [SerializeField] private Button extraButton;

        private Action extraAction;

        /// <summary>에디터 씬 빌더에서만 부른다.</summary>
        public static GachaNoticePopup Build(Transform parent)
        {
            var root = GachaUi.Stretch(parent, "GachaNoticePopup");
            var popup = root.gameObject.AddComponent<GachaNoticePopup>();
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = GachaUi.Dim;

            var edge = GachaUi.Box(root, "PanelEdge", Vector2.zero, new Vector2(760, 440), GachaUi.PanelEdge);
            GachaUi.AddShadow(edge, 10f);
            var panel = GachaUi.Box(edge.transform, "Panel", Vector2.zero, new Vector2(744, 424), GachaUi.Background);
            popup.titleText = GachaUi.Label(panel.transform, "Title", "안내", 44, new Vector2(0, 150),
                new Vector2(680, 70), GachaUi.Ink);
            popup.messageText = GachaUi.Label(panel.transform, "Message", "", 32, new Vector2(0, 30),
                new Vector2(680, 160), GachaUi.SubInk);
            popup.okButton = GachaUi.Button(panel.transform, "OkButton", "확인", 32, new Vector2(0, -150),
                new Vector2(240, 80), GachaUi.Accent, Color.white);
            popup.extraButton = GachaUi.Button(panel.transform, "ExtraButton", "광고 보기", 32, new Vector2(140, -150),
                new Vector2(240, 80), GachaUi.Panel, GachaUi.AccentDark);

            root.gameObject.SetActive(false);
            return popup;
        }

        private void Awake()
        {
            GachaUi.OnClick(okButton, Close);
            GachaUi.OnClick(extraButton, () => extraAction?.Invoke());
        }

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>
        /// 안내를 띄운다. extraLabel이 비어 있으면 확인 버튼만.
        /// okLabel로 확인 버튼 글자를 바꿀 수 있다 (예: 묻는 창에서는 '취소').
        /// </summary>
        public void Show(string title, string message, string extraLabel = null, Action extra = null,
            string okLabel = "확인")
        {
            titleText.text = title;
            messageText.text = message;
            extraAction = extra;
            GachaUi.SetButtonText(okButton, string.IsNullOrEmpty(okLabel) ? "확인" : okLabel);

            bool hasExtra = !string.IsNullOrEmpty(extraLabel);
            extraButton.gameObject.SetActive(hasExtra);
            if (hasExtra) GachaUi.SetButtonText(extraButton, extraLabel);
            var okRt = (RectTransform)okButton.transform;
            okRt.anchoredPosition = new Vector2(hasExtra ? -140 : 0, okRt.anchoredPosition.y);

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Close()
        {
            extraAction = null;
            gameObject.SetActive(false);
        }
    }
}
