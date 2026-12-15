using System.Collections.Generic;
using UnityEngine;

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

        private readonly List<(FarmFieldView view, FieldStatusUI ui)> items = new List<(FarmFieldView, FieldStatusUI)>();
        private RectTransform rect;
        private Canvas canvas;

        public IReadOnlyList<(FarmFieldView view, FieldStatusUI ui)> Items => items;

        public void Build(IEnumerable<FarmPageView> pages)
        {
            rect = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>();
            if (worldCamera == null) worldCamera = Camera.main;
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
