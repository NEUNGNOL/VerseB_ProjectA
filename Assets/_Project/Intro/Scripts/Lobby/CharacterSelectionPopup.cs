using System.Collections;
using System.Collections.Generic;
using ProjectA.Data.Master;
using ProjectA.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Lobby
{
    /// <summary>획득한 캐릭터 카드를 가로로 늘어놓고, 고르면 바로 로비에 적용하는 팝업.</summary>
    public class CharacterSelectionPopup : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("카드 목록")]
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private HorizontalLayoutGroup content;
        [SerializeField] private CharacterCardView cardPrefab;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private GameObject emptyNotice;

        [Header("움직임")]
        [Tooltip("팝업이 나타나고 사라지는 시간(초). 0이면 바로")]
        [Min(0f)] [SerializeField] private float popupAnimationTime = 0.15f;
        [Tooltip("화살표 버튼으로 한 장 넘기는 시간(초). 0이면 바로")]
        [Min(0f)] [SerializeField] private float stepScrollTime = 0.2f;

        [Header("문구")]
        [SerializeField] private string saveFailMessage = "캐릭터를 저장하지 못했어요.";

        private readonly List<CharacterCardView> cards = new List<CharacterCardView>();
        private ICharacterCollectionProvider provider;
        private MasterDatabase master;
        private ToastView toast;
        private Coroutine fade, step;

        public bool IsOpen { get; private set; }

        public void Initialize(ICharacterCollectionProvider characterProvider, MasterDatabase masterDatabase, ToastView toastView)
        {
            provider = characterProvider;
            master = masterDatabase;
            toast = toastView;
            provider.CollectionChanged += OnCollectionChanged;
            scroll.onValueChanged.AddListener(_ => UpdateArrows());
            root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (provider != null) provider.CollectionChanged -= OnCollectionChanged;
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            root.SetActive(true);
            canvasGroup.blocksRaycasts = true;
            Rebuild();
            ScrollToCurrent();
            StartFade(1f);
        }

        /// <summary>고르지 않고 닫으면 기존 캐릭터가 그대로 남는다.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            StopStep();
            canvasGroup.blocksRaycasts = false; // 사라지는 동안 카드가 다시 눌리지 않게
            StartFade(0f);
        }

        /// <summary>로비를 떠날 때: 애니메이션 없이 닫는다.</summary>
        public void CloseImmediate()
        {
            IsOpen = false;
            StopStep();
            if (fade != null) StopCoroutine(fade);
            fade = null;
            canvasGroup.alpha = 0f;
            root.SetActive(false);
        }

        public void OnClickPrevious() => Step(-1);
        public void OnClickNext() => Step(1);

        private void OnCardClicked(string characterId)
        {
            if (!IsOpen) return;
            if (characterId != provider.LobbyCharacterId && !provider.SelectLobbyCharacter(characterId))
            {
                toast.Show(saveFailMessage);
                return;
            }
            Close();
        }

        private void OnCollectionChanged()
        {
            if (IsOpen) Rebuild();
        }

        private void Rebuild()
        {
            foreach (var card in cards)
            {
                card.gameObject.SetActive(false); // Destroy는 프레임 끝에 처리되므로 배치 계산에서 먼저 뺀다
                Destroy(card.gameObject);
            }
            cards.Clear();

            string current = provider.LobbyCharacterId;
            foreach (string id in provider.OwnedCharacterIds)
            {
                var data = master.Get<CharacterData>(id);
                if (data == null)
                {
                    Debug.LogWarning($"[CharacterSelectionPopup] MasterDatabase에 없는 캐릭터 ID: {id}");
                    continue;
                }
                var card = Instantiate(cardPrefab, content.transform);
                card.Bind(data, id == current, OnCardClicked);
                cards.Add(card);
            }
            emptyNotice.SetActive(cards.Count == 0);
            Canvas.ForceUpdateCanvases();
            UpdateArrows();
        }

        // ---------- 스크롤 ----------

        private float ScrollableWidth => Mathf.Max(0f, scroll.content.rect.width - scroll.viewport.rect.width);

        private float CardStride => cards.Count == 0 ? 0f : ((RectTransform)cards[0].transform).rect.width + content.spacing;

        private void ScrollToCurrent()
        {
            int index = Mathf.Max(0, cards.FindIndex(c => c.CharacterId == provider.LobbyCharacterId));
            float width = ScrollableWidth;
            scroll.StopMovement();
            if (width <= 0f || cards.Count == 0) return;
            // 현재 캐릭터 카드가 가운데 오도록
            float cardCenter = content.padding.left + index * CardStride + (CardStride - content.spacing) * 0.5f;
            scroll.horizontalNormalizedPosition = Mathf.Clamp01((cardCenter - scroll.viewport.rect.width * 0.5f) / width);
            UpdateArrows();
        }

        private void Step(int direction)
        {
            float width = ScrollableWidth;
            if (width <= 0f || cards.Count == 0) return;
            float from = scroll.horizontalNormalizedPosition;
            float to = Mathf.Clamp01(from + direction * CardStride / width);
            StopStep();
            scroll.StopMovement();
            step = StartCoroutine(Animate(stepScrollTime, t => scroll.horizontalNormalizedPosition = Mathf.Lerp(from, to, t)));
        }

        private void StopStep()
        {
            if (step != null) StopCoroutine(step);
            step = null;
        }

        private void UpdateArrows()
        {
            bool scrollable = ScrollableWidth > 1f;
            float x = scroll.horizontalNormalizedPosition;
            previousButton.interactable = scrollable && x > 0.001f;
            nextButton.interactable = scrollable && x < 0.999f;
        }

        // ---------- 애니메이션 ----------

        private void StartFade(float target)
        {
            if (fade != null) StopCoroutine(fade);
            float from = target > 0f ? 0f : canvasGroup.alpha;
            fade = StartCoroutine(Animate(popupAnimationTime, t =>
            {
                canvasGroup.alpha = Mathf.Lerp(from, target, t);
                if (t >= 1f && !IsOpen) root.SetActive(false);
            }));
        }

        private static IEnumerator Animate(float duration, System.Action<float> apply)
        {
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                apply(Mathf.SmoothStep(0f, 1f, time / duration));
                yield return null;
            }
            apply(1f);
        }
    }
}
