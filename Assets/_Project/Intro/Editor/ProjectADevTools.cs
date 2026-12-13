using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using ProjectA.Platform;
using ProjectA.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectA.EditorTools
{
    /// <summary>
    /// 개발/검증용 에디터 도구 (MCP 또는 메뉴에서 호출).
    /// - Game View 해상도 변경, Safe Area 노치 시뮬레이션
    /// - 플레이 중 버튼 클릭 시뮬레이션(실제 onClick 이벤트 경로)
    /// - 현재 화면의 주요 UI 겹침/Safe Area 이탈/텍스트 넘침 검사
    /// </summary>
    public static class ProjectADevTools
    {
        [MenuItem("ProjectA/Dev/Delete Local Save (PlayerPrefs)", priority = 50)]
        public static void DeleteLocalSave()
        {
            PlayerPrefs.DeleteKey("ProjectA.Save.Slot0");
            PlayerPrefs.DeleteKey("ProjectA.Save.Slot0.CorruptedBackup");
            PlayerPrefs.Save();
            Debug.Log("[ProjectA] 로컬 저장 삭제");
        }

        [MenuItem("ProjectA/Dev/Corrupt Local Save (test)", priority = 51)]
        public static void CorruptLocalSave()
        {
            PlayerPrefs.SetString("ProjectA.Save.Slot0", "{\"format\":1,\"checksum\":\"deadbeef\",\"payload\":\"{broken");
            PlayerPrefs.Save();
            Debug.Log("[ProjectA] 저장 데이터를 손상된 값으로 바꿨습니다(테스트)");
        }

        public static string GetRawSave() => PlayerPrefs.GetString("ProjectA.Save.Slot0", "<none>");

        // ---------- Game View 해상도 ----------
        public static string SetGameViewSize(int width, int height)
        {
            var asm = typeof(Editor).Assembly;
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var instance = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
            var groupType = sizesType.GetProperty("currentGroupType").GetValue(instance);
            var group = sizesType.GetMethod("GetGroup").Invoke(instance, new[] { groupType });
            var groupT = group.GetType();
            int total = (int)groupT.GetMethod("GetTotalCount").Invoke(group, null);
            int index = -1;
            for (int i = 0; i < total; i++)
            {
                var size = groupT.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                var st = size.GetType();
                if ((int)st.GetProperty("width").GetValue(size) == width && (int)st.GetProperty("height").GetValue(size) == height &&
                    st.GetProperty("sizeType").GetValue(size).ToString() == "FixedResolution")
                { index = i; break; }
            }
            if (index < 0)
            {
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var enumType = asm.GetType("UnityEditor.GameViewSizeType");
                var ctor = sizeType.GetConstructor(new[] { enumType, typeof(int), typeof(int), typeof(string) });
                var newSize = ctor.Invoke(new object[] { System.Enum.Parse(enumType, "FixedResolution"), width, height, $"PA {width}x{height}" });
                groupT.GetMethod("AddCustomSize").Invoke(group, new[] { newSize });
                index = (int)groupT.GetMethod("GetTotalCount").Invoke(group, null) - 1;
            }
            var gvType = asm.GetType("UnityEditor.GameView");
            var gv = EditorWindow.GetWindow(gvType, false, null, false);
            gvType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Invoke(gv, new object[] { index, null });
            gv.Repaint();
            return $"GameView -> {width}x{height} (index {index})";
        }

        public static void SimulateInsets(float top, float right, float bottom, float left)
        {
            SafeAreaProvider.SimulatedInsets = (top + right + bottom + left) > 0 ? new Vector4(top, right, bottom, left) : (Vector4?)null;
            foreach (var f in Object.FindObjectsOfType<SafeAreaFitter>(true)) f.Apply();
            foreach (var f in Object.FindObjectsOfType<ScaleToFitParent>(false)) f.Fit();
        }

        // ---------- 클릭 시뮬레이션 ----------
        public static string Click(string objectName)
        {
            var target = Object.FindObjectsOfType<Button>(false).FirstOrDefault(b => b.name == objectName && b.gameObject.activeInHierarchy);
            if (target == null) return "NOT FOUND/INACTIVE: " + objectName;
            if (!target.IsInteractable()) return "NOT INTERACTABLE: " + objectName;
            ExecuteEvents.Execute(target.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            return "clicked " + objectName;
        }

        public static string SetInput(string objectName, string text)
        {
            var f = Object.FindObjectsOfType<TMP_InputField>(false).FirstOrDefault(x => x.name == objectName && x.gameObject.activeInHierarchy);
            if (f == null) return "NOT FOUND: " + objectName;
            f.text = text;
            return "set " + objectName + "=" + text;
        }

        public static string ReadText(string objectName)
        {
            var t = Object.FindObjectsOfType<TMP_Text>(false).FirstOrDefault(x => x.name == objectName && x.gameObject.activeInHierarchy);
            return t == null ? "<none>" : t.text;
        }

        public static string State()
        {
            var router = Object.FindObjectOfType<ScreenRouter>();
            var sb = new StringBuilder();
            sb.Append("screen=").Append(router != null ? router.CurrentId?.ToString() : "?");
            sb.Append($" res={Screen.width}x{Screen.height}");
            foreach (var n in new[] { "ModalPopup", "SettingsPopup", "ProfileEditPopup", "Toast" })
            {
                var go = GameObject.Find("Canvas/Popups/" + n + "/Root") ?? GameObject.Find("Canvas/" + n + "/Root");
                if (go != null && go.activeInHierarchy) sb.Append(" | open:").Append(n);
            }
            var rot = GameObject.Find("Canvas/RotateOverlay");
            if (rot != null) sb.Append(" | rotateOverlay=").Append(rot.activeInHierarchy);
            return sb.ToString();
        }

        // ---------- 레이아웃 검사 ----------
        private static readonly HashSet<string> MajorNames = new HashSet<string>
        {
            "GameTitle", "SubtitlePill", "MenuButtons", "SaveStatusText", "FooterText", "VersionText",
            "CutBadge", "SkipButton", "NarrationPanel",
            "CreatePanel",
            "ProfileButton", "GoldPill", "TopRightButtons", "SpeechBubble", "RestaurantButton", "FarmButton",
            "StoreNewsPanel", "BottomRightButtons", "CharacterChangeButton",
        };

        public static string AuditLayout()
        {
            var sb = new StringBuilder();
            var router = Object.FindObjectOfType<ScreenRouter>();
            Canvas.ForceUpdateCanvases();
            Rect safe = SafeAreaProvider.GetSafeArea();
            var items = new List<(string name, Rect r)>();
            foreach (var rt in Object.FindObjectsOfType<RectTransform>(false))
            {
                if (!rt.gameObject.activeInHierarchy || !MajorNames.Contains(rt.name)) continue;
                if (rt.GetComponentInParent<UIScreen>() == null) continue;
                items.Add((rt.name, ScreenRect(rt)));
            }
            sb.Append($"[{router?.CurrentId}] {Screen.width}x{Screen.height} safe={Fmt(safe)} items={items.Count}\n");
            int issues = 0;
            foreach (var (name, r) in items)
            {
                if (r.xMin < safe.xMin - 1 || r.yMin < safe.yMin - 1 || r.xMax > safe.xMax + 1 || r.yMax > safe.yMax + 1)
                {
                    sb.Append($"  OUTSIDE SAFE: {name} {Fmt(r)}\n"); issues++;
                }
            }
            for (int i = 0; i < items.Count; i++)
                for (int j = i + 1; j < items.Count; j++)
                    if (items[i].r.Overlaps(items[j].r))
                    {
                        // 캐릭터 영역과 말풍선은 의도적으로 맞닿게 배치(말풍선이 캐릭터 옆을 가리킴)
                        var a = items[i].name; var b = items[j].name;
                        Rect o = Intersect(items[i].r, items[j].r);
                        if (o.width < 2 || o.height < 2) continue;
                        sb.Append($"  OVERLAP: {a} x {b} ({o.width:F0}x{o.height:F0}px)\n"); issues++;
                    }
            foreach (var t in Object.FindObjectsOfType<TMP_Text>(false))
            {
                if (!t.gameObject.activeInHierarchy || t.GetComponentInParent<UIScreen>() == null || string.IsNullOrEmpty(t.text)) continue;
                t.ForceMeshUpdate();
                if (t.isTextOverflowing) { sb.Append($"  TEXT OVERFLOW: {Path(t.transform)} '{t.text}'\n"); issues++; }
            }
            // 최소 터치 영역(캔버스 기준 80 단위 ≈ 모바일 약 7mm 이상)
            foreach (var b in Object.FindObjectsOfType<Button>(false))
            {
                if (!b.gameObject.activeInHierarchy || b.GetComponentInParent<UIScreen>() == null) continue;
                var rt = (RectTransform)b.transform;
                Vector2 size = rt.rect.size * rt.lossyScale.x / b.GetComponentInParent<Canvas>().rootCanvas.scaleFactor;
                if (size.x < 79 || size.y < 79) { sb.Append($"  SMALL TOUCH: {b.name} {size.x:F0}x{size.y:F0}\n"); issues++; }
            }
            sb.Append(issues == 0 ? "  OK (no issues)" : $"  issues={issues}");
            return sb.ToString();
        }

        private static Rect ScreenRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        private static Rect Intersect(Rect a, Rect b) =>
            Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin), Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));

        private static string Fmt(Rect r) => $"({r.xMin:F0},{r.yMin:F0})-({r.xMax:F0},{r.yMax:F0})";

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }
}
