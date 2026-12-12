using System.IO;
using UnityEditor;
using UnityEngine;

namespace Gacha.EditorTools
{
    /// <summary>
    /// 가챠 UI에 쓰는 단순한 모양 그림을 코드로 만든다 (외부 그림 파일 없이).
    /// - ui_round: 크게 둥근 사각형 (9-slice, 패널·카드·버튼)
    /// - ui_glow: 가운데가 밝고 바깥으로 사라지는 원 (카드 뒤 빛)
    /// - ui_bg_gradient: 위는 크림, 아래는 살구색인 세로 그라데이션 (배경)
    /// 이미 있으면 다시 만들지 않는다. 디자이너 그림이 생기면 같은 이름으로 덮어쓰면 된다.
    /// </summary>
    public static class GachaUiArtGenerator
    {
        public const string Root = "Assets/_Project/Gacha/Art/UI";
        public const string RoundPath = Root + "/ui_round.png";
        public const string GlowPath = Root + "/ui_glow.png";
        public const string GradientPath = Root + "/ui_bg_gradient.png";

        /// <summary>둥근 사각형의 모서리 반지름(px). 9-slice 테두리도 이 값이다.</summary>
        public const int RoundRadius = 32;
        private const int RoundSize = 96;

        public static Sprite Round => Ensure(RoundPath, MakeRound);
        public static Sprite Glow => Ensure(GlowPath, MakeGlow);
        public static Sprite Gradient => Ensure(GradientPath, MakeGradient);

        private static Sprite Ensure(string path, System.Func<Texture2D> make)
        {
            if (!File.Exists(path))
            {
                GachaDataGenerator.EnsureFolder(Root);
                var tex = make();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D MakeRound()
        {
            var tex = new Texture2D(RoundSize, RoundSize, TextureFormat.RGBA32, false);
            float r = RoundRadius;
            for (int y = 0; y < RoundSize; y++)
            for (int x = 0; x < RoundSize; x++)
            {
                // 가장 가까운 모서리 원 중심까지의 거리로 바깥을 잘라낸다 (1px 안티에일리어싱)
                float cx = Mathf.Clamp(x + 0.5f, r, RoundSize - r);
                float cy = Mathf.Clamp(y + 0.5f, r, RoundSize - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(r - d + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeGlow()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var c = new Vector2(size / 2f, size / 2f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float t = Mathf.Clamp01(Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) / (size / 2f));
                float a = Mathf.Pow(1f - t, 2.2f); // 가운데 진하고 바깥으로 부드럽게
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeGradient()
        {
            const int w = 8, h = 256;
            var top = new Color32(0xFF, 0xF8, 0xEE, 0xFF);    // 크림
            var bottom = new Color32(0xFF, 0xDE, 0xCB, 0xFF); // 살구
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                var col = Color.Lerp(bottom, top, y / (h - 1f));
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, col);
            }
            tex.Apply();
            return tex;
        }
    }
}
