using ProjectA.Core;
using ProjectA.Save;
using TMPro;
using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>로비에서 프로필(닉네임) 변경. 변경 시 즉시 저장된다.</summary>
    public class ProfileEditPopup : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_InputField nicknameInput;
        [SerializeField] private TMP_Text errorText;

        [Header("문구")]
        [SerializeField] private string successToast = "닉네임을 변경했어요.";
        [SerializeField] private string saveFailMessage = "저장에 실패했어요.";

        private GameContext ctx;

        public void Initialize(GameContext context)
        {
            ctx = context;
            nicknameInput.characterLimit = NicknameValidator.MaxLength;
            nicknameInput.onValueChanged.AddListener(_ => errorText.text = "");
            root.SetActive(false);
        }

        public void Open()
        {
            nicknameInput.text = ctx.Save.Data?.player.nickname ?? "";
            errorText.text = "";
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void Close() => root.SetActive(false);

        public void OnClickRandom() => nicknameInput.text = NicknameValidator.RandomName();

        public void OnClickConfirm()
        {
            if (!NicknameValidator.Validate(nicknameInput.text, out _, out string error))
            {
                errorText.text = error;
                return;
            }
            if (!ctx.Save.ChangeNickname(nicknameInput.text))
            {
                errorText.text = ctx.Save.LastError ?? saveFailMessage;
                return;
            }
            Close();
            ctx.Toast.Show(successToast);
        }
    }
}
