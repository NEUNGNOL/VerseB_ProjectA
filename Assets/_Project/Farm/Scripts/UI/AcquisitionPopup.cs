using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 획득 팝업 (AcquisitionPopup 프리팹). 화면 위에 어두운 반투명 배경 + '획득' 제목 + 아이템 카드 목록을 띄운다.
    /// - 표시만 담당한다: 무엇을 얼마나 받았는지(Entry 목록)만 받으므로 상점 말고 다른 획득 화면에도 재사용할 수 있다.
    ///   닫아도 아이템을 다시 지급하지 않는다 (지급은 호출한 쪽에서 이미 끝난 상태).
    /// - 열려 있는 동안 전체 화면 Dim이 뒤쪽 UI 클릭을 막고, 아무 곳이나 누르면 닫힌다.
    ///   팝업을 연 입력(구매 버튼 클릭)으로 바로 닫히지 않도록, 열린 뒤에 새로 누른 입력만 받는다.
    /// - 연출(Fade·Scale·빛 회전·반짝임·효과음)은 Inspector에서 켜고 끄고 시간을 바꿀 수 있다. 블러 없이도 동작한다.
    /// </summary>
    public class AcquisitionPopup : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
    {
        /// <summary>획득한 아이템 한 종류 (이번에 받은 수량).</summary>
        public readonly struct Entry
        {
            public readonly string id;
            public readonly string displayName;
            public readonly Sprite icon;
            public readonly int quantity;
            public Entry(string id, string displayName, Sprite icon, int quantity)
            {
                this.id = id; this.displayName = displayName; this.icon = icon; this.quantity = quantity;
            }
        }

        [Header("구성")]
        [Tooltip("팝업 전체 투명도 (Fade In/Out)")]
        [SerializeField] private CanvasGroup rootGroup;
        [Tooltip("제목 묶음 (TitleImage·TitleText·장식) 투명도")]
        [SerializeField] private CanvasGroup titleGroup;
        [Tooltip("중앙 빛 이미지 (비워도 됨)")]
        [SerializeField] private RectTransform glowEffect;
        [Tooltip("반짝임 장식 묶음 (비워도 됨)")]
        [SerializeField] private CanvasGroup sparkleGroup;
        [Tooltip("카드가 들어갈 곳 (GridLayoutGroup: 가로로 나란히, 넘치면 다음 줄, 가운데 정렬)")]
        [SerializeField] private RectTransform itemContainer;
        [SerializeField] private AcquisitionItemCard cardPrefab;
        [Tooltip("카드가 많아 넘칠 때 스크롤 (비워도 됨)")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private TMP_Text closeGuideText;

        [Header("연출")]
        [SerializeField] private bool useAnimation = true;
        [Min(0f)] [SerializeField] private float fadeInDuration = 0.2f;
        [Min(0f)] [SerializeField] private float fadeOutDuration = 0.15f;
        [Min(0f)] [SerializeField] private float titleDelay = 0.05f;
        [Min(0f)] [SerializeField] private float titleFadeDuration = 0.25f;
        [Min(0f)] [SerializeField] private float cardScaleDuration = 0.25f;
        [Tooltip("카드끼리 등장 간격 (초)")]
        [Min(0f)] [SerializeField] private float cardStagger = 0.06f;
        [Tooltip("카드 등장 시작 크기 (1 = 원래 크기)")]
        [SerializeField] private float cardStartScale = 0.4f;
        [Tooltip("빛 이미지 회전 속도 (도/초, 0이면 회전 안 함)")]
        [SerializeField] private float glowRotateSpeed = 20f;
        [Tooltip("반짝임 깜빡임 속도 (0이면 깜빡이지 않음)")]
        [SerializeField] private float sparklePulseSpeed = 3f;
        [Range(0f, 1f)] [SerializeField] private float sparkleMinAlpha = 0.45f;

        [Header("닫기")]
        [Tooltip("열린 직후 이 시간(초) 동안은 눌러도 닫히지 않는다")]
        [Min(0f)] [SerializeField] private float closeInputDelay = 0.3f;

        [Header("효과음 (선택)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip acquireSound;

        private readonly List<AcquisitionItemCard> cards = new List<AcquisitionItemCard>();
        private bool initialized;
        private float openedAt;
        private bool pressedWhileOpen;
        private bool closing;
        private Coroutine routine;

        public event Action Closed;

        public bool IsOpen => gameObject.activeSelf && !closing;
        public IReadOnlyList<AcquisitionItemCard> Cards => cards;
        /// <summary>지금 보이는 카드 수</summary>
        public int VisibleCardCount { get { int n = 0; foreach (var c in cards) if (c.gameObject.activeSelf) n++; return n; } }

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            foreach (Transform child in itemContainer)
            {
                var card = child.GetComponent<AcquisitionItemCard>();
                if (card == null) continue;
                card.Clear();
                cards.Add(card);
            }
        }

        /// <summary>획득 결과를 보여 준다. 같은 id는 한 카드로 합친다.</summary>
        public void Show(IReadOnlyList<Entry> entries)
        {
            Initialize();
            var merged = Merge(entries);
            while (cards.Count < merged.Count) cards.Add(Instantiate(cardPrefab, itemContainer));
            for (int i = 0; i < cards.Count; i++)
            {
                if (i < merged.Count) cards[i].Bind(merged[i]);
                else cards[i].Clear();
            }

            closing = false;
            pressedWhileOpen = false;
            openedAt = Time.realtimeSinceStartup;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (scrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                scrollRect.verticalNormalizedPosition = 1f;
            }
            if (audioSource != null && acquireSound != null) audioSource.PlayOneShot(acquireSound);

            if (routine != null) StopCoroutine(routine);
            if (useAnimation) routine = StartCoroutine(PlayIn(merged.Count));
            else SetFinalState(merged.Count);
        }

        /// <summary>닫기 (연출 있음). 아이템은 다시 지급하지 않는다.</summary>
        public void Hide()
        {
            if (!gameObject.activeSelf || closing) return;
            closing = true;
            if (routine != null) StopCoroutine(routine);
            if (useAnimation && fadeOutDuration > 0f && isActiveAndEnabled) routine = StartCoroutine(PlayOut());
            else Finish();
        }

        /// <summary>연출 없이 바로 닫기 (화면 전환 등).</summary>
        public void HideImmediate()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            bool wasOpen = gameObject.activeSelf;
            closing = false;
            if (wasOpen) gameObject.SetActive(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsOpen) pressedWhileOpen = true;
        }

        /// <summary>화면 아무 곳 클릭/터치 → 닫기. 연 뒤에 새로 누른 입력만 받는다.</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (!IsOpen || !pressedWhileOpen) return;
            if (Time.realtimeSinceStartup - openedAt < closeInputDelay) return;
            Hide();
        }

        private void Update()
        {
            if (closing) return;
            if (glowEffect != null && glowRotateSpeed != 0f)
                glowEffect.Rotate(0f, 0f, -glowRotateSpeed * Time.unscaledDeltaTime);
            if (sparkleGroup != null && sparklePulseSpeed > 0f && routine == null)
                sparkleGroup.alpha = Mathf.Lerp(sparkleMinAlpha, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * sparklePulseSpeed));
        }

        private IEnumerator PlayIn(int count)
        {
            if (rootGroup != null) rootGroup.alpha = 0f;
            if (titleGroup != null) titleGroup.alpha = 0f;
            if (sparkleGroup != null) sparkleGroup.alpha = 0f;
            for (int i = 0; i < count; i++) cards[i].ScaleTarget.localScale = cards[i].BaseScale * cardStartScale;

            float total = Mathf.Max(fadeInDuration, titleDelay + titleFadeDuration,
                                    cardScaleDuration + cardStagger * Mathf.Max(0, count - 1) + fadeInDuration * 0.5f);
            float t = 0f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                if (rootGroup != null) rootGroup.alpha = Ratio(t, 0f, fadeInDuration);
                float title = Ratio(t, titleDelay, titleFadeDuration);
                if (titleGroup != null) titleGroup.alpha = title;
                if (sparkleGroup != null) sparkleGroup.alpha = title;
                for (int i = 0; i < count; i++)
                {
                    float k = EaseOutBack(Ratio(t, fadeInDuration * 0.5f + cardStagger * i, cardScaleDuration));
                    cards[i].ScaleTarget.localScale = cards[i].BaseScale * Mathf.LerpUnclamped(cardStartScale, 1f, k);
                }
                yield return null;
            }
            SetFinalState(count);
            routine = null;
        }

        private IEnumerator PlayOut()
        {
            float start = rootGroup != null ? rootGroup.alpha : 1f;
            float t = 0f;
            while (t < fadeOutDuration)
            {
                t += Time.unscaledDeltaTime;
                if (rootGroup != null) rootGroup.alpha = Mathf.Lerp(start, 0f, t / fadeOutDuration);
                yield return null;
            }
            Finish();
        }

        private void SetFinalState(int count)
        {
            if (rootGroup != null) rootGroup.alpha = 1f;
            if (titleGroup != null) titleGroup.alpha = 1f;
            if (sparkleGroup != null) sparkleGroup.alpha = 1f;
            for (int i = 0; i < count && i < cards.Count; i++) cards[i].ScaleTarget.localScale = cards[i].BaseScale;
        }

        private void Finish()
        {
            routine = null;
            closing = false;
            if (rootGroup != null) rootGroup.alpha = 1f;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private static float Ratio(float t, float delay, float duration)
            => duration <= 0f ? (t >= delay ? 1f : 0f) : Mathf.Clamp01((t - delay) / duration);

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        /// <summary>같은 id끼리 수량을 합친다 (순서는 처음 나온 순서).</summary>
        public static List<Entry> Merge(IReadOnlyList<Entry> entries)
        {
            var result = new List<Entry>();
            if (entries == null) return result;
            foreach (var e in entries)
            {
                if (e.quantity <= 0) continue;
                int i = result.FindIndex(r => r.id == e.id);
                if (i < 0) result.Add(e);
                else result[i] = new Entry(e.id, result[i].displayName, result[i].icon != null ? result[i].icon : e.icon, result[i].quantity + e.quantity);
            }
            return result;
        }
    }
}
