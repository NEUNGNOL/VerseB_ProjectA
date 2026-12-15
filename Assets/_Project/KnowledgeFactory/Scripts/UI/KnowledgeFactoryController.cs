using System.Collections.Generic;
using ProjectA.Core;
using ProjectA.Farm;
using ProjectA.Save;
using ProjectA.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectA.Knowledge
{
    /// <summary>
    /// 지식 팩토리 씬의 시작점. 서비스를 만들고 화면을 연결한다.
    /// 화면은 항상 저장 데이터에서 다시 그린다(UI를 데이터 원본으로 쓰지 않는다).
    /// </summary>
    public class KnowledgeFactoryController : MonoBehaviour
    {
        [Header("데이터")]
        [SerializeField] private KnowledgeFactoryDatabase database;

        [Header("왼쪽 페이지")]
        [SerializeField] private Transform raceTabContainer;
        [SerializeField] private RaceTabView raceTabPrefab;
        [SerializeField] private Transform stageListContainer;
        [SerializeField] private KnowledgeStageSlotView stageSlotPrefab;
        [SerializeField] private TMP_Text raceTitleText;
        [SerializeField] private TMP_Text progressText;

        [Header("오른쪽 페이지")]
        [SerializeField] private KnowledgeDetailPanel detailPanel;

        [Header("공통")]
        [SerializeField] private GoldDisplay goldDisplay;
        [SerializeField] private ToastView toast;

        [Header("팝업")]
        [SerializeField] private UnlockConfirmationPopup unlockPopup;
        [SerializeField] private IllustrationPreviewPopup previewPopup;
        [Tooltip("씨앗 상점과 같은 획득 팝업 프리팹")]
        [SerializeField] private AcquisitionPopup rewardPopup;

        [Header("이동")]
        [SerializeField] private string lobbySceneName = "Entry";

        [Header("문구")]
        [Tooltip("{0}=종족")]
        [SerializeField] private string raceTitleFormat = "{0}의 지식";
        [SerializeField] private string progressFormat = "{0} / {1}";
        [SerializeField] private string saveFailedMessage = "저장하지 못했어요. 잠시 후 다시 시도해 주세요.";
        [SerializeField] private string claimFailedMessage = "보상을 받지 못했어요.";

        private readonly List<RaceTabView> tabs = new List<RaceTabView>();
        private readonly List<KnowledgeStageSlotView> slots = new List<KnowledgeStageSlotView>();
        private KnowledgeSaveAdapter save;
        private bool leaving;

        public KnowledgeFactoryDatabase Database => database;
        public KnowledgeFactoryRuntime Runtime { get; } = new KnowledgeFactoryRuntime();
        public KnowledgeProgressService Progress { get; private set; }
        public KnowledgeRewardService Rewards { get; private set; }
        public FeatureUnlockService Features { get; private set; }

        private void Awake()
        {
            var service = GameSession.GetOrCreateSave();
            if (service.Status == SaveLoadStatus.NotLoaded) service.Load(); // 이 씬을 바로 실행한 경우
            save = new KnowledgeSaveAdapter(service);
            Features = new FeatureUnlockService(database, save);
            Features.KnowledgeChanged += KnowledgeFactoryOverlay.NotifyChanged;
            Progress = new KnowledgeProgressService(database, save, Features);
            Rewards = new KnowledgeRewardService(database, save);

            unlockPopup.Confirmed += OnUnlockConfirmed;
            unlockPopup.Closed += () => Runtime.UnlockPopupOpen = false;
            previewPopup.Closed += () => Runtime.IllustrationPreviewOpen = false;
            rewardPopup.Closed += () => Runtime.RewardPopupOpen = false;
            detailPanel.UnlockClicked += OpenUnlockPopup;
            detailPanel.ClaimClicked += ClaimReward;
            detailPanel.IllustrationClicked += OpenPreview;

            foreach (string e in database.Validate()) Debug.LogWarning("[지식 팩토리] 데이터 확인 필요: " + e, database);
        }

        private void Start()
        {
            unlockPopup.gameObject.SetActive(false);
            previewPopup.gameObject.SetActive(false);
            rewardPopup.HideImmediate();
            if (!save.IsAvailable) toast.Show(saveFailedMessage);
            // 레스토랑에서 띄웠으면 응대 중인 손님의 종족부터 보여 준다
            if (database.FindRace(KnowledgeFactoryOverlay.StartRaceId) != null) SelectRace(KnowledgeFactoryOverlay.StartRaceId);
            else if (database.Races.Count > 0) SelectRace(database.Races[0].Id);
        }

        public void SelectRace(string raceId)
        {
            var race = database.FindRace(raceId);
            if (race == null || Runtime.AnyPopupOpen) return;
            Runtime.SelectedRaceId = raceId;
            // 마지막으로 해금한 단계를 펼쳐 둔다. 하나도 없으면 1단계.
            int index = Mathf.Max(0, Progress.CountUnlocked(race) - 1);
            Runtime.SelectedKnowledgeId = index < race.Stages.Count ? race.Stages[index].Id : null;
            Refresh();
        }

        public void SelectStage(string knowledgeId)
        {
            var stage = database.FindStage(knowledgeId);
            if (stage == null || Runtime.AnyPopupOpen) return;
            Runtime.SelectedKnowledgeId = knowledgeId;
            Refresh();
            if (Progress.GetState(stage) == KnowledgeSlotState.Available) OpenUnlockPopup();
        }

        /// <summary>닫기 버튼(Inspector에서 연결). 다른 씬 위에 띄운 상태면 그 씬으로, 아니면 로비로 돌아간다.</summary>
        public void OnClickClose()
        {
            if (leaving) return;
            leaving = true;
            if (KnowledgeFactoryOverlay.TryClose()) return;
            GameSession.RequestLobbyOnNextEntry();
            SceneManager.LoadScene(lobbySceneName);
        }

        private void Refresh()
        {
            goldDisplay.SetGold(save.Gold);

            UIListUtil.Resize(tabs, raceTabContainer, raceTabPrefab, database.Races.Count);
            for (int i = 0; i < database.Races.Count; i++)
            {
                tabs[i].Clicked -= SelectRace;
                tabs[i].Clicked += SelectRace;
                tabs[i].Bind(database.Races[i], database.Races[i].Id == Runtime.SelectedRaceId);
            }

            var race = database.FindRace(Runtime.SelectedRaceId);
            raceTitleText.text = string.Format(raceTitleFormat, race.DisplayName);
            progressText.text = string.Format(progressFormat, Progress.CountUnlocked(race), race.Stages.Count);
            UIListUtil.Resize(slots, stageListContainer, stageSlotPrefab, race.Stages.Count);
            for (int i = 0; i < race.Stages.Count; i++)
            {
                var s = race.Stages[i];
                slots[i].Clicked -= SelectStage;
                slots[i].Clicked += SelectStage;
                slots[i].Bind(s, race, Progress.GetState(s), s.Id == Runtime.SelectedKnowledgeId);
            }

            var stage = database.FindStage(Runtime.SelectedKnowledgeId);
            detailPanel.gameObject.SetActive(stage != null);
            if (stage == null) return;
            Runtime.DetailLayout = stage.HasIllustration ? DetailLayoutType.Illustration : DetailLayoutType.TextOnly;
            detailPanel.Bind(stage, Progress.GetState(stage), database);
        }

        private void OpenUnlockPopup()
        {
            var stage = database.FindStage(Runtime.SelectedKnowledgeId);
            if (stage == null || Runtime.AnyPopupOpen) return;
            Runtime.UnlockPopupOpen = true;
            unlockPopup.Open(database.FindRace(stage.RaceId), stage, Progress.Check(stage.Id), save.Gold);
        }

        private void OnUnlockConfirmed(string knowledgeId)
        {
            var result = Progress.TryUnlock(knowledgeId);
            unlockPopup.Close();
            Refresh();
            if (result == UnlockResult.SaveFailed) toast.Show(saveFailedMessage);
        }

        private void ClaimReward()
        {
            var stage = database.FindStage(Runtime.SelectedKnowledgeId);
            if (stage == null || Runtime.AnyPopupOpen) return;
            var result = Rewards.TryClaim(stage.Id);
            Refresh();
            if (result != ClaimResult.Success)
            {
                toast.Show(result == ClaimResult.SaveFailed ? saveFailedMessage : claimFailedMessage);
                return;
            }
            var entries = new List<AcquisitionPopup.Entry>();
            foreach (var r in stage.Rewards)
            {
                database.GetRewardView(r, out string displayName, out Sprite icon);
                entries.Add(new AcquisitionPopup.Entry(r.rewardId, displayName, icon, r.quantity));
            }
            Runtime.RewardPopupOpen = true;
            rewardPopup.Show(entries);
        }

        private void OpenPreview()
        {
            var stage = database.FindStage(Runtime.SelectedKnowledgeId);
            if (stage == null || !stage.HasIllustration || stage.IllustrationSprite == null
                || !Progress.IsUnlocked(stage) || Runtime.AnyPopupOpen) return;
            Runtime.IllustrationPreviewOpen = true;
            previewPopup.Open(stage.IllustrationSprite);
        }
    }
}
