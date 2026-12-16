using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 모든 밭의 상태 표시를 한 곳(FieldStatusUIContainer)에서 관리한다. 밭의 월드 위치를 따라가므로 페이지를 옮기면 함께 움직인다.
    /// 화면 밖에 있는 표시는 숨긴다.
    /// </summary>
    public class FieldStatusLayer : MonoBehaviour
    {
        [SerializeField] private FieldStatusUI itemPrefab;
        [SerializeField] private Camera worldCamera;
        [Tooltip("밭 가운데에서 위로 띄울 거리 (월드 단위)")]
        [SerializeField] private Vector2 worldOffset = new Vector2(0f, 0.05f);

        [Header("그리는 순서")]
        [Tooltip("켜면 밭 상태 표시(씨앗 + 버튼 등)를 펫 뒤에 그린다. 끄면 예전처럼 화면 맨 위(HUD와 같은 캔버스)에 그린다")]
        [SerializeField] private bool drawBehindPets = true;
        [Tooltip("밭 상태 표시의 Sorting Order. 작물(0~1)보다 크고 펫 그림자(4)·펫(5)보다 작아야 한다")]
        [SerializeField] private int sortingOrder = 3;

        private readonly List<(FarmFieldView view, FieldStatusUI ui)> items = new List<(FarmFieldView, FieldStatusUI)>();
        private RectTransform rect;
        private Canvas canvas;

        public IReadOnlyList<(FarmFieldView view, FieldStatusUI ui)> Items => items;

        public void Build(IEnumerable<FarmPageView> pages)
        {
            rect = (RectTransform)transform;
            if (worldCamera == null) worldCamera = Camera.main;
            if (drawBehindPets) MoveToWorldSortedCanvas();
            canvas = GetComponentInParent<Canvas>();
            foreach (var (_, ui) in items) if (ui != null) Destroy(ui.gameObject);
            items.Clear();
            foreach (var page in pages)
                foreach (var f in page.Fields)
                {
                    var ui = Instantiate(itemPrefab, transform);
                    ui.Bind(f.FieldId);
                    items.Add((f, ui));
                }
            LateUpdate();
        }

        public FieldStatusUI Find(string fieldId) => items.Find(x => x.ui.FieldId == fieldId).ui;

        public void Render(FarmContext ctx, FarmUnlockService unlock)
        {
            foreach (var (view, ui) in items)
            {
                var save = ctx.Field(view.FieldId);
                bool unlockable = save != null && !save.unlocked && unlock != null
                                  && unlock.Check(ctx, view.FieldId, out _, out _) == FieldUnlockResult.Success;
                ui.Render(ctx, save, view.Definition, unlockable);
            }
        }

        /// <summary>
        /// FarmCanvas(Screen Space - Overlay)는 월드 스프라이트보다 항상 위에 그려져서, 밭에 선 펫이 씨앗 버튼 뒤로 가려진다.
        /// 그래서 이 레이어만 카메라 기준 캔버스(Screen Space - Camera)로 옮겨 월드 스프라이트와 Sorting Order로 순서를 정한다.
        /// 화면 크기 맞춤(CanvasScaler)은 원래 캔버스 값을 그대로 쓰고, HUD·팝업은 계속 원래 캔버스에서 맨 위에 그려진다.
        /// 입력은 FarmCanvas의 FarmInputArea가 받으므로 이동해도 밭 터치는 그대로다.
        /// </summary>
        private void MoveToWorldSortedCanvas()
        {
            var parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas == null || worldCamera == null) return;
            var root = parentCanvas.rootCanvas;
            if (root.renderMode != RenderMode.ScreenSpaceOverlay) return; // 이미 월드와 순서를 맞추는 캔버스면 그대로 둔다

            var go = new GameObject("FieldStatusCanvas", typeof(RectTransform));
            go.layer = root.gameObject.layer;
            go.transform.SetParent(root.transform.parent, false); // 원래 캔버스와 같은 높이(보통 씬 최상위)

            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = worldCamera;
            c.planeDistance = Mathf.Clamp(10f, worldCamera.nearClipPlane + 0.01f, worldCamera.farClipPlane - 0.01f);
            c.sortingLayerID = root.sortingLayerID;
            c.sortingOrder = sortingOrder;

            var src = root.GetComponent<CanvasScaler>();
            var scaler = go.AddComponent<CanvasScaler>();
            if (src != null)
            {
                scaler.uiScaleMode = src.uiScaleMode;
                scaler.referenceResolution = src.referenceResolution;
                scaler.screenMatchMode = src.screenMatchMode;
                scaler.matchWidthOrHeight = src.matchWidthOrHeight;
                scaler.referencePixelsPerUnit = src.referencePixelsPerUnit;
                scaler.scaleFactor = src.scaleFactor;
                scaler.physicalUnit = src.physicalUnit;
                scaler.fallbackScreenDPI = src.fallbackScreenDPI;
                scaler.defaultSpriteDPI = src.defaultSpriteDPI;
            }

            transform.SetParent(go.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private void LateUpdate()
        {
            if (worldCamera == null || rect == null) return;
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            foreach (var (view, ui) in items)
            {
                if (view == null || ui == null) continue;
                bool on = view.isActiveAndEnabled;
                Vector3 sp = worldCamera.WorldToScreenPoint(view.Center + (Vector3)worldOffset);
                on &= sp.x > -200 && sp.x < Screen.width + 200 && sp.z > 0;
                if (ui.gameObject.activeSelf != on) ui.gameObject.SetActive(on);
                if (!on) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, sp, cam, out var local);
                ((RectTransform)ui.transform).anchoredPosition = local;
            }
        }
    }
}
