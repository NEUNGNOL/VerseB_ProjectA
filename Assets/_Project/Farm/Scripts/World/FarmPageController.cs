using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 페이지 이동 (가로 슬라이드). 페이지 수는 FarmDatabase의 페이지 목록으로 정해진다.
    /// - 모바일 스와이프 / PC 마우스 드래그 / 좌우 화살표 버튼 / 키보드 ← → 지원
    /// - 짧은 터치는 밭 클릭, 일정 거리 이상 끌면 페이지 이동 (끄는 동안에는 밭 클릭이 실행되지 않음)
    /// - 팝업(Blocking Panels)이 열려 있으면 이동을 막는다
    /// - 페이지 컨테이너만 움직이므로 지형·밭·펫·작물·장식이 함께 이동하고, HUD(Canvas)는 고정
    /// </summary>
    public class FarmPageController : MonoBehaviour
    {
        [Header("페이지")]
        [Tooltip("페이지들이 들어 있는 부모. 이 오브젝트만 좌우로 움직인다")]
        [SerializeField] private Transform pageContainer;
        [Tooltip("씬에 미리 놓인 페이지 (Master 페이지 수보다 적으면 Page Prefab으로 더 만든다)")]
        [SerializeField] private List<FarmPageView> pages = new List<FarmPageView>();
        [SerializeField] private FarmPageView pagePrefab;
        [Tooltip("페이지 사이 거리 (월드 단위). 0이면 카메라 화면 너비")]
        [Min(0f)] [SerializeField] private float pageSpacing;
        [SerializeField] private Camera worldCamera;

        [Header("전환 애니메이션")]
        [Tooltip("페이지 전환 시간 (초)")]
        [Min(0.01f)] [SerializeField] private float slideDuration = 0.35f;
        [SerializeField] private AnimationCurve slideCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("스와이프")]
        [Tooltip("화면 너비 대비 이만큼 이상 끌면 페이지 이동 (0~1)")]
        [Range(0.02f, 0.6f)] [SerializeField] private float swipeDistanceRatio = 0.12f;
        [Tooltip("이 거리(픽셀, 1080p 기준)보다 적게 움직이고 떼면 밭 클릭으로 본다")]
        [Min(1f)] [SerializeField] private float tapMaxMove = 24f;
        [Tooltip("빠르게 튕기면 짧게 밀어도 넘김 (화면 너비/초 비율, 0 = 끔)")]
        [Min(0f)] [SerializeField] private float flickSpeedRatio = 1.2f;
        [Tooltip("끄면 왼쪽으로 밀 때 이전 페이지로 이동 (기본: 왼쪽으로 밀면 다음 페이지)")]
        [SerializeField] private bool swipeLeftForNext = true;
        [Tooltip("끄는 동안 페이지가 손가락을 따라 움직임")]
        [SerializeField] private bool followDrag = true;
        [Tooltip("첫/마지막 페이지에서 더 끌 때 움직이는 비율")]
        [Range(0f, 1f)] [SerializeField] private float edgeResistance = 0.3f;

        [Header("입력")]
        [SerializeField] private bool keyboardEnabled = true;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private PageIndicator indicator;
        [Tooltip("이 중 하나라도 켜져 있으면 페이지 이동·밭 클릭을 막는다 (팝업)")]
        [SerializeField] private List<GameObject> blockingPanels = new List<GameObject>();

        private float slideFrom, slideTo, slideT = 1f;
        private float dragOffset;
        private bool dragging;
        private Vector2 pressPos;
        private float pressTime;
        private float maxMove;

        public int CurrentIndex { get; private set; }
        public int PageCount { get; private set; }
        public IReadOnlyList<FarmPageView> Pages => pages;
        public FarmPageView CurrentPage => CurrentIndex < PageCount ? pages[CurrentIndex] : null;
        public bool IsSliding => slideT < 1f;
        public float Spacing { get; private set; }
        public float SlideDuration { get => slideDuration; set => slideDuration = Mathf.Max(0.01f, value); }
        public List<GameObject> BlockingPanels => blockingPanels;

        public event Action<int> PageChanged;
        public event Action<FarmFieldView> FieldTapped;

        public bool IsBlocked
        {
            get
            {
                foreach (var p in blockingPanels) if (p != null && p.activeInHierarchy) return true;
                return false;
            }
        }

        /// <summary>Master 페이지 목록대로 페이지를 준비한다.</summary>
        public void Build(IReadOnlyList<FarmPageData> data)
        {
            if (worldCamera == null) worldCamera = Camera.main;
            pages.RemoveAll(p => p == null);
            while (pages.Count < data.Count && pagePrefab != null)
            {
                var p = Instantiate(pagePrefab, pageContainer);
                foreach (Transform child in p.DecorationsRoot) Destroy(child.gameObject);
                pages.Add(p);
            }
            PageCount = Mathf.Min(pages.Count, data.Count);
            Spacing = pageSpacing > 0f ? pageSpacing : ViewWidth() * 1.05f;
            for (int i = 0; i < pages.Count; i++)
            {
                bool used = i < PageCount;
                pages[i].gameObject.SetActive(used);
                if (!used) continue;
                pages[i].transform.localPosition = new Vector3(i * Spacing, 0f, 0f);
                pages[i].Bind(data[i]);
            }
            if (indicator != null) indicator.Build(PageCount);
            if (previousButton != null) { previousButton.onClick.RemoveListener(Previous); previousButton.onClick.AddListener(Previous); }
            if (nextButton != null) { nextButton.onClick.RemoveListener(Next); nextButton.onClick.AddListener(Next); }
            GoTo(Mathf.Clamp(CurrentIndex, 0, Mathf.Max(0, PageCount - 1)), false);
        }

        private float ViewWidth()
        {
            if (worldCamera == null || !worldCamera.orthographic) return 16f;
            return worldCamera.orthographicSize * 2f * worldCamera.aspect;
        }

        public void Next() { if (!IsBlocked) GoTo(CurrentIndex + 1, true); }
        public void Previous() { if (!IsBlocked) GoTo(CurrentIndex - 1, true); }

        /// <summary>페이지로 이동 (범위를 넘으면 무시).</summary>
        public bool GoTo(int index, bool animate)
        {
            if (PageCount == 0) return false;
            int target = Mathf.Clamp(index, 0, PageCount - 1);
            bool changed = target != CurrentIndex;
            CurrentIndex = target;
            float to = -target * Spacing;
            if (animate) { slideFrom = ContainerX + dragOffset; slideTo = to; slideT = 0f; }
            else { slideT = 1f; slideTo = to; SetContainerX(to); }
            dragOffset = 0f;
            RefreshButtons();
            if (changed) PageChanged?.Invoke(CurrentIndex);
            return changed;
        }

        private void RefreshButtons()
        {
            if (previousButton != null) previousButton.interactable = CurrentIndex > 0;
            if (nextButton != null) nextButton.interactable = CurrentIndex < PageCount - 1;
            if (indicator != null) indicator.SetCurrent(CurrentIndex);
        }

        private float ContainerX => pageContainer.localPosition.x;
        private void SetContainerX(float x)
        {
            var p = pageContainer.localPosition;
            pageContainer.localPosition = new Vector3(x, p.y, p.z);
        }

        private void Update()
        {
            if (slideT < 1f)
            {
                slideT = Mathf.Min(1f, slideT + Time.unscaledDeltaTime / slideDuration);
                SetContainerX(Mathf.LerpUnclamped(slideFrom, slideTo, slideCurve.Evaluate(slideT)));
            }
            if (keyboardEnabled && !dragging && !IsBlocked)
            {
                if (Input.GetKeyDown(KeyCode.RightArrow)) Next();
                else if (Input.GetKeyDown(KeyCode.LeftArrow)) Previous();
            }
        }

        // ---------------------------------------------------------------- 포인터 (FarmInputArea가 전달)
        private float ScreenScale => Mathf.Max(0.1f, Screen.height / 1080f);

        public void PointerDown(Vector2 screen)
        {
            if (IsBlocked) { dragging = false; return; }
            dragging = true;
            pressPos = screen;
            pressTime = Time.unscaledTime;
            maxMove = 0f;
            if (IsSliding) { SetContainerX(slideTo); slideT = 1f; }
        }

        public void PointerDrag(Vector2 screen)
        {
            if (!dragging) return;
            if (IsBlocked) { CancelDrag(); return; }
            Vector2 d = screen - pressPos;
            maxMove = Mathf.Max(maxMove, d.magnitude);
            if (!followDrag || maxMove < tapMaxMove * ScreenScale) return;
            float worldPerPixel = ViewWidth() / Mathf.Max(1, Screen.width);
            float offset = d.x * worldPerPixel;
            bool atStart = CurrentIndex == 0 && (swipeLeftForNext ? offset > 0 : offset < 0);
            bool atEnd = CurrentIndex == PageCount - 1 && (swipeLeftForNext ? offset < 0 : offset > 0);
            if (atStart || atEnd) offset *= edgeResistance;
            if (!swipeLeftForNext) offset = -offset;
            dragOffset = offset;
            SetContainerX(-CurrentIndex * Spacing + dragOffset);
        }

        public void PointerUp(Vector2 screen)
        {
            if (!dragging) return;
            dragging = false;
            Vector2 d = screen - pressPos;
            maxMove = Mathf.Max(maxMove, d.magnitude);
            if (IsBlocked) { CancelDrag(); return; }
            if (maxMove < tapMaxMove * ScreenScale)
            {
                CancelDrag();
                var page = CurrentPage;
                if (page == null || worldCamera == null) return;
                var world = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -worldCamera.transform.position.z));
                var field = page.FieldAtWorld(world);
                if (field != null) FieldTapped?.Invoke(field);
                return;
            }
            // 끌기 → 페이지 이동 판정 (세로로 민 건 무시)
            float dt = Mathf.Max(0.01f, Time.unscaledTime - pressTime);
            bool horizontal = Mathf.Abs(d.x) >= Mathf.Abs(d.y);
            bool far = Mathf.Abs(d.x) >= Screen.width * swipeDistanceRatio;
            bool flick = flickSpeedRatio > 0f && Mathf.Abs(d.x) / dt >= Screen.width * flickSpeedRatio && Mathf.Abs(d.x) >= tapMaxMove * ScreenScale * 2f;
            int dir = 0;
            if (horizontal && (far || flick))
            {
                bool left = d.x < 0;
                dir = left == swipeLeftForNext ? 1 : -1;
            }
            if (dir != 0 && GoTo(CurrentIndex + dir, true)) return;
            GoTo(CurrentIndex, true); // 제자리로 돌아감
        }

        private void CancelDrag()
        {
            dragging = false;
            if (Mathf.Abs(dragOffset) > 0.0001f) GoTo(CurrentIndex, true);
            dragOffset = 0f;
        }

        /// <summary>테스트용: 화면 좌표 두 점으로 스와이프를 흉내 낸다.</summary>
        public void SimulateSwipe(Vector2 from, Vector2 to, int steps = 6)
        {
            PointerDown(from);
            for (int i = 1; i <= steps; i++) PointerDrag(Vector2.Lerp(from, to, i / (float)steps));
            pressTime -= 0.5f;
            PointerUp(to);
        }
    }
}
