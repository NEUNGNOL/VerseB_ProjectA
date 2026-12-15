using Farm.Data;
using Farm.UI;
using ProjectA.Core;
using ProjectA.Data.Save;
using ProjectA.Knowledge;
using ProjectA.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.CustomerNotes
{
    /// <summary>
    /// 레스토랑 주문 화면의 손님 노트. 응대 중인 손님의 종족·선호·금기 재료를 지식 해금 상태만큼 보여 준다.
    /// 손님 변경·지식 해금·지식 팩토리 닫힘·저장 변경 이벤트가 올 때만 다시 그린다.
    /// </summary>
    public class CustomerNotePanel : MonoBehaviour
    {
        [SerializeField] private CustomerNoteSettings settings;
        [Tooltip("비워 두면 씬에서 찾는다")]
        [SerializeField] private RestaurantScreenRouter restaurant;

        [Header("화면 (손님이 없으면 Content를 끈다)")]
        [SerializeField] private GameObject content;
        [Tooltip("프리팹에 넣어 둔 Sprite는 종족 아이콘이 없을 때 쓰는 기본 이미지다")]
        [SerializeField] private Image raceIcon;
        [SerializeField] private GameObject raceLockIcon;
        [SerializeField] private TMP_Text guestText;
        [SerializeField] private IngredientSectionView dislikedSection;
        [SerializeField] private IngredientSectionView preferredSection;

        private SaveService save;
        private FeatureUnlockService features;
        private Sprite defaultRaceIcon;

        /// <summary>지금 보여 주는 내용. 손님이 없으면 null.</summary>
        public CustomerNote Current { get; private set; }

        private void Awake()
        {
            defaultRaceIcon = raceIcon.sprite;
            if (settings != null)
                foreach (string e in settings.Validate()) Debug.LogWarning("[손님 노트] 데이터 확인 필요: " + e, settings);
        }

        private void OnEnable()
        {
            if (restaurant == null) restaurant = FindObjectOfType<RestaurantScreenRouter>();
            save = GameSession.GetOrCreateSave();
            if (save.Status == SaveLoadStatus.NotLoaded) save.Load(); // 레스토랑 씬을 바로 실행한 경우
            if (settings != null && settings.knowledgeDatabase != null)
                features = new FeatureUnlockService(settings.knowledgeDatabase, save);

            if (restaurant != null) restaurant.CurrentGuestChanged += OnGuestChanged;
            save.DataChanged += OnSaveChanged;
            KnowledgeFactoryOverlay.KnowledgeChanged += OnKnowledgeChanged;
            KnowledgeFactoryOverlay.Closed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (restaurant != null) restaurant.CurrentGuestChanged -= OnGuestChanged;
            save.DataChanged -= OnSaveChanged;
            KnowledgeFactoryOverlay.KnowledgeChanged -= OnKnowledgeChanged;
            KnowledgeFactoryOverlay.Closed -= Refresh;
        }

        private void OnGuestChanged(CustomerData guest) => Refresh();
        private void OnSaveChanged(SaveData data) => Refresh();
        private void OnKnowledgeChanged(string raceId) => Refresh();

        public void Refresh()
        {
            var guest = restaurant != null ? restaurant.CurrentGuest : null;
            Current = guest != null && features != null ? CustomerNote.Create(settings, features, guest) : null;
            content.SetActive(Current != null);
            if (Current == null) return;

            raceIcon.gameObject.SetActive(Current.RaceUnlocked);
            raceIcon.sprite = Current.RaceIcon != null ? Current.RaceIcon : defaultRaceIcon;
            raceLockIcon.SetActive(!Current.RaceUnlocked);
            guestText.text = Current.GuestText;
            dislikedSection.Bind(Current.Disliked);
            preferredSection.Bind(Current.Preferred);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)content.transform);
        }

        /// <summary>지식 팩토리 버튼(Inspector에서 연결). 손님의 종족 탭을 연 채로 레스토랑 위에 띄운다.</summary>
        public void OpenKnowledgeFactory() => KnowledgeFactoryOverlay.Open(Current?.RaceId);
    }
}
