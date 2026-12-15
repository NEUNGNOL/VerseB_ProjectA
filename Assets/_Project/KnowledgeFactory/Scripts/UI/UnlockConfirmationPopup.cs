using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Knowledge
{
    /// <summary>지식 해금 확인 팝업. 조건을 보여 주기만 하고, 실제 해금은 컨트롤러가 한다.</summary>
    public class UnlockConfirmationPopup : MonoBehaviour
    {
        [SerializeField] private Image raceIcon;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private TMP_Text ownedText;
        [SerializeField] private TMP_Text resultText;
        [Tooltip("조건을 채웠을 때 켜지는 체크")]
        [SerializeField] private GameObject satisfiedMark;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button closeButton;

        [Header("문구")]
        [Tooltip("{0}=지식 제목")]
        [SerializeField] private string titleFormat = "{0} 해금";
        [Tooltip("{0}=종족, {1}=지식 제목")]
        [SerializeField] private string messageFormat = "{0}의 '{1}' 지식을 해금하시겠어요?";
        [SerializeField] private string costFormat = "{0} 코인";
        [SerializeField] private string ownedFormat = "보유 {0}";
        [SerializeField] private string satisfiedLabel = "해금할 수 있어요";
        [Tooltip("{0}=모자란 코인")]
        [SerializeField] private string shortageFormat = "코인이 {0} 부족해요";
        [SerializeField] private string previousRequiredLabel = "이전 단계를 먼저 해금하세요";
        [SerializeField] private Color satisfiedColor = new Color(0.2f, 0.45f, 0.25f);
        [SerializeField] private Color shortageColor = new Color(0.8f, 0.2f, 0.15f);

        private bool initialized;

        public string KnowledgeId { get; private set; }
        public event Action<string> Confirmed;
        public event Action Closed;

        public void Open(RaceMaster race, KnowledgeStageMaster stage, UnlockResult check, int gold)
        {
            if (!initialized)
            {
                initialized = true;
                confirmButton.onClick.AddListener(() =>
                {
                    confirmButton.interactable = false; // 결과가 나올 때까지 다시 눌리지 않게
                    Confirmed?.Invoke(KnowledgeId);
                });
                closeButton.onClick.AddListener(Close);
            }
            bool ok = check == UnlockResult.Success;
            KnowledgeId = stage.Id;
            raceIcon.sprite = race.RaceIcon;
            titleText.text = string.Format(titleFormat, stage.DisplayName);
            messageText.text = string.Format(messageFormat, race.DisplayName, stage.DisplayName);
            costText.text = string.Format(costFormat, stage.UnlockCoinCost.ToString("N0"));
            ownedText.text = string.Format(ownedFormat, gold.ToString("N0"));
            resultText.text = ok ? satisfiedLabel
                : check == UnlockResult.NotEnoughCoins ? string.Format(shortageFormat, (stage.UnlockCoinCost - gold).ToString("N0"))
                : previousRequiredLabel;
            resultText.color = costText.color = ok ? satisfiedColor : shortageColor;
            satisfiedMark.SetActive(ok);
            confirmButton.interactable = ok;
            gameObject.SetActive(true);
        }

        public void Close()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }
    }
}
