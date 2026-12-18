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

        [Header("새 팝업 그림 (비어 있으면 예전 모양)")]
        [Tooltip("팝업 바깥 판 (PanelEdge)")]
        [SerializeField] private Image panelImage;
        [SerializeField] private Sprite panelShort;
        [Tooltip("그림이 원 안에 들어가는 키 큰 팝업 (예: 숲으로 돌려보내기)")]
        [SerializeField] private Sprite panelTall;
        [SerializeField] private Sprite goldButton;
        [SerializeField] private Sprite glassButton;
        [Tooltip("원판 (IconFrame) · 그 위 그림 (Icon)")]
        [SerializeField] private Image iconFrame;
        [SerializeField] private Image icon;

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
            string okLabel = "확인", Sprite picture = null, bool pictureInCircle = false)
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
            if (panelShort != null) Layout(hasExtra, picture, pictureInCircle);

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        // 새 팝업: 짧은 판(글만 / 작은 그림) · 키 큰 판(원 안 그림). 버튼 둘이면 왼쪽 유리(확인·취소), 오른쪽 금색.
        private void Layout(bool hasExtra, Sprite picture, bool inCircle)
        {
            bool tall = picture != null && inCircle && panelTall != null;
            if (panelImage != null)
            {
                panelImage.sprite = tall ? panelTall : panelShort;
                panelImage.SetNativeSize();
            }
            float titleY = tall ? 179f : 142f;
            float buttonY = tall ? -182f : -144f;
            float messageY = tall ? -97f : (picture != null ? -42f : -10f);
            float messageH = tall ? 80f : (picture != null ? 90f : 150f);
            Place(titleText.rectTransform, new Vector2(0, titleY), new Vector2(600, 60));
            Place(messageText.rectTransform, new Vector2(0, messageY), new Vector2(600, messageH));

            if (iconFrame != null)
            {
                iconFrame.gameObject.SetActive(picture != null);
                if (picture != null)
                {
                    iconFrame.enabled = inCircle;
                    Place((RectTransform)iconFrame.transform, new Vector2(0, tall ? 37f : 43f),
                        inCircle ? new Vector2(150, 150) : new Vector2(75, 75));
                }
            }
            if (icon != null && picture != null)
            {
                icon.sprite = picture;
                icon.preserveAspect = true;
                var irt = (RectTransform)icon.transform;
                irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
                irt.anchoredPosition = Vector2.zero;
                irt.sizeDelta = inCircle ? new Vector2(118, 118) : new Vector2(75, 75);
            }

            StyleButton(okButton, hasExtra ? glassButton : goldButton, !hasExtra,
                new Vector2(hasExtra ? -150f : 0f, buttonY));
            if (hasExtra) StyleButton(extraButton, goldButton, true, new Vector2(150f, buttonY));
        }

        private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void StyleButton(Button button, Sprite sprite, bool gold, Vector2 pos)
        {
            if (button == null || sprite == null) return;
            var img = (Image)button.targetGraphic;
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.color = Color.white;
            Place((RectTransform)button.transform, pos, new Vector2(285, 100));
            foreach (var sh in button.GetComponents<Shadow>()) sh.enabled = false;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.color = gold ? Color.white : new Color32(0x4A, 0x3A, 0x30, 0xFF);
                label.fontStyle = FontStyles.Bold;
                label.fontSize = 30;
                Place(label.rectTransform, new Vector2(0, 2), new Vector2(240, 70));
            }
        }

        public void Close()
        {
            extraAction = null;
            gameObject.SetActive(false);
        }
    }
}
