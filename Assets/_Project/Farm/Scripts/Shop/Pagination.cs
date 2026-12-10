using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 페이지 이동 UI (Pagination 프리팹, 씨앗 상점·씨앗 창고 공용): 이전 / 페이지 점·글자 / 다음.
    /// 첫·마지막 페이지에서는 갈 수 없는 쪽 버튼을 끄고, 1페이지뿐이면 통째로 숨긴다.
    /// 점 이미지는 DotTemplate의 Image를 바꾸면 모든 점에 적용된다.
    /// </summary>
    public class Pagination : MonoBehaviour
    {
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [Tooltip("점들이 들어갈 곳 (HorizontalLayoutGroup)")]
        [SerializeField] private RectTransform pageIndicator;
        [Tooltip("점 하나의 원본. 꺼진 채로 두면 실행 시 페이지 수만큼 복제된다")]
        [SerializeField] private Image dotTemplate;
        [Tooltip("현재 페이지 점 이미지 (비우면 색만 바뀜)")]
        [SerializeField] private Sprite currentDotSprite;
        [SerializeField] private Color currentDotColor = new Color(0.3f, 0.3f, 0.3f);
        [SerializeField] private Color otherDotColor = new Color(0.72f, 0.72f, 0.72f);
        [Tooltip("1페이지뿐일 때 페이지 이동 UI를 숨길지 (끄면 버튼만 비활성)")]
        [SerializeField] private bool hideWhenSinglePage = true;
        [Tooltip("숨길 대상 (보통 Pagination 자신). 비우면 버튼/점만 끈다")]
        [SerializeField] private GameObject content;
        [Tooltip("페이지 글자 (비워도 됨). 예: 1 / 2")]
        [SerializeField] private TMP_Text pageText;
        [Tooltip("{0}=현재 페이지, {1}=전체 페이지")]
        [SerializeField] private string pageTextFormat = "{0} / {1}";

        private readonly List<Image> dots = new List<Image>();
        private Sprite otherDotSprite;

        public event Action PreviousClicked;
        public event Action NextClicked;

        public int PageCount { get; private set; } = 1;
        public int CurrentPage { get; private set; }

        private bool initialized;

        private void Awake() => EnsureInit();

        // 화면이 꺼진 상태에서 Set이 먼저 불릴 수 있어서 Awake 대신 필요할 때 초기화한다.
        private void EnsureInit()
        {
            if (initialized) return;
            initialized = true;
            if (dotTemplate != null)
            {
                otherDotSprite = dotTemplate.sprite;
                dotTemplate.gameObject.SetActive(false);
            }
        }

        public void Set(int pageCount, int currentPage)
        {
            EnsureInit();
            PageCount = Mathf.Max(1, pageCount);
            CurrentPage = Mathf.Clamp(currentPage, 0, PageCount - 1);
            bool multi = PageCount > 1;

            if (content != null && hideWhenSinglePage) content.SetActive(multi);
            previousButton.interactable = multi && CurrentPage > 0;
            nextButton.interactable = multi && CurrentPage < PageCount - 1;
            if (pageText != null) pageText.text = string.Format(pageTextFormat, CurrentPage + 1, PageCount);

            if (dotTemplate == null) return;
            while (dots.Count < PageCount)
            {
                var dot = Instantiate(dotTemplate, pageIndicator);
                dot.name = "Dot_" + dots.Count;
                dots.Add(dot);
            }
            for (int i = 0; i < dots.Count; i++)
            {
                bool show = i < PageCount && (multi || !hideWhenSinglePage);
                if (dots[i].gameObject.activeSelf != show) dots[i].gameObject.SetActive(show);
                bool current = i == CurrentPage;
                dots[i].color = current ? currentDotColor : otherDotColor;
                dots[i].sprite = current && currentDotSprite != null ? currentDotSprite : otherDotSprite;
            }
        }

        // ---------- Button onClick (프리팹에서 연결) ----------
        public void OnClickPrevious() { if (previousButton.interactable) PreviousClicked?.Invoke(); }
        public void OnClickNext() { if (nextButton.interactable) NextClicked?.Invoke(); }
    }
}
