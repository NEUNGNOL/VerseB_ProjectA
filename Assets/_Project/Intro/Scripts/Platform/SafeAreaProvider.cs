using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ProjectA.Platform
{
    /// <summary>
    /// 기기 Safe Area(픽셀)를 반환한다.
    /// WebGL: Screen.safeArea가 항상 전체 화면이므로 CSS env(safe-area-inset-*) 값을 읽는다.
    /// 그 외(에디터 Device Simulator, 네이티브): Screen.safeArea.
    /// </summary>
    public static class SafeAreaProvider
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string ProjectA_GetSafeAreaInsets();
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>테스트용: (top,right,bottom,left) 비율로 노치/홈 인디케이터를 흉내 낸다. null이면 사용 안 함.</summary>
        public static Vector4? SimulatedInsets;
#endif

        public static Rect GetSafeArea()
        {
            Rect full = new Rect(0, 0, Screen.width, Screen.height);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (SimulatedInsets.HasValue)
            {
                Vector4 i = SimulatedInsets.Value; // x=top, y=right, z=bottom, w=left
                return new Rect(i.w * Screen.width, i.z * Screen.height,
                    Screen.width * (1f - i.w - i.y), Screen.height * (1f - i.x - i.z));
            }
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                string s = ProjectA_GetSafeAreaInsets(); // "top,right,bottom,left" (뷰포트 대비 비율)
                var p = s.Split(',');
                if (p.Length == 4)
                {
                    float t = Parse(p[0]), r = Parse(p[1]), b = Parse(p[2]), l = Parse(p[3]);
                    float x = l * Screen.width, y = b * Screen.height;
                    return new Rect(x, y, Screen.width * (1f - l - r), Screen.height * (1f - t - b));
                }
            }
            catch { /* 실패하면 전체 화면 사용 */ }
            return full;
#else
            Rect sa = Screen.safeArea;
            return sa.width > 0 && sa.height > 0 ? sa : full;
#endif
        }

        private static float Parse(string v)
        {
            float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float f);
            return Mathf.Clamp(f, 0f, 0.4f);
        }
    }
}
