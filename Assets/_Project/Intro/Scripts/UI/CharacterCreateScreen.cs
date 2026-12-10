using ProjectA.Data.Save;
using ProjectA.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.UI
{
    /// <summary>주인공 만들기: 성별 선택 + 닉네임 입력.</summary>
    public class CharacterCreateScreen : UIScreen
    {
        [Header("성별 카드")]
        [SerializeField] private Image maleCardBackground;
        [SerializeField] private Image femaleCardBackground;
        [SerializeField] private GameObject maleSelectedMark;
        [SerializeField] private GameObject femaleSelectedMark;
        [SerializeField] private ImagePlaceholder maleImage;
        [SerializeField] private ImagePlaceholder femaleImage;
        [SerializeField] private Color normalColor = new Color(0.82f, 0.82f, 0.82f);
        [SerializeField] private Color selectedColor = new Color(0.45f, 0.62f, 0.86f);

        [Header("닉네임")]
        [SerializeField] private TMP_InputField nicknameInput;
        [SerializeField] private TMP_Text errorText;

        [Header("문구")]
        [SerializeField] private string selectGenderMessage = "캐릭터를 선택해 주세요.";
        [SerializeField] private string saveFailMessage = "저장에 실패했어요. 다시 시도해 주세요.";

        private Gender selected = Gender.None;
        private bool submitting;

        public override ScreenId Id => ScreenId.CharacterCreate;

        protected override void OnInitialize()
        {
            nicknameInput.characterLimit = NicknameValidator.MaxLength;
            nicknameInput.onValueChanged.AddListener(_ => errorText.text = "");
        }

        public override void OnShow()
        {
            var player = Ctx.Save.Data?.player;
            selected = player != null ? player.gender : Gender.None;
            nicknameInput.text = player?.nickname ?? "";
            errorText.text = "";
            submitting = false;
            var app = Ctx.Appearance;
            maleImage.SetSprite(app != null ? app.maleSelectCard : null);
            femaleImage.SetSprite(app != null ? app.femaleSelectCard : null);
            RefreshSelection();
        }

        public void OnClickMale() { selected = Gender.Male; RefreshSelection(); }
        public void OnClickFemale() { selected = Gender.Female; RefreshSelection(); }

        public void OnClickRandomName() => nicknameInput.text = NicknameValidator.RandomName();

        public void OnClickStart()
        {
            if (submitting) return;
            if (selected == Gender.None)
            {
                errorText.text = selectGenderMessage;
                return;
            }
            if (!NicknameValidator.Validate(nicknameInput.text, out _, out string error))
            {
                errorText.text = error;
                return;
            }
            submitting = true;
            if (!Ctx.Save.CompleteProfile(selected, nicknameInput.text))
            {
                submitting = false;
                errorText.text = Ctx.Save.LastError ?? saveFailMessage;
                return;
            }
            Ctx.Router.Show(ScreenId.Lobby);
        }

        private void RefreshSelection()
        {
            maleCardBackground.color = selected == Gender.Male ? selectedColor : normalColor;
            femaleCardBackground.color = selected == Gender.Female ? selectedColor : normalColor;
            maleSelectedMark.SetActive(selected == Gender.Male);
            femaleSelectedMark.SetActive(selected == Gender.Female);
            if (selected != Gender.None && errorText.text == selectGenderMessage) errorText.text = "";
        }
    }
}
