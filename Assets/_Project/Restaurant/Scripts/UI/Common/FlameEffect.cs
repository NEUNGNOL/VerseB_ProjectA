using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// 조리 도구 밑의 가스불. 불꽃 그림 여러 장을 펄린 노이즈로 흔들어 일렁이게 한다.
    /// 세기(SetIntensity): 0 = 꺼짐, 1 = 보통, 1.5 = 펫이 도와 화르륵, 0.45 = 다 익어서 약불.
    /// </summary>
    public class FlameEffect : MonoBehaviour
    {
        private struct Tongue
        {
            public RectTransform rect;
            public Image image;
            public float height;
            public float seed;
            public Color color;
        }

        private Tongue[] tongues;
        private Image glow;
        private Color glowColor;
        private float target;
        private float current;

        /// <summary>
        /// parent 아래에 불(받침 + 불꽃 + 빛)을 만든다. basePos는 불꽃 밑동의 가운데, width는 불이 퍼지는 폭.
        /// 불꽃 그림(M2Fx/flame)이 없으면 아무것도 만들지 않고 null을 돌려준다.
        /// </summary>
        public static FlameEffect Create(Transform parent, string name, Vector2 basePos, float width)
        {
            var flameSprite = FxArt.Flame;
            if (flameSprite == null) return null;

            var root = UiFactory.Rect(parent, name, basePos, new Vector2(width, 10));
            var fx = root.gameObject.AddComponent<FlameEffect>();

            // 빛 번짐 (불꽃 뒤)
            fx.glowColor = FxArt.Hex(0xFF9A3C, 0.55f);
            fx.glow = FxArt.Img(root, "Glow", new Vector2(0, 50), new Vector2(width * 1.5f, 260), fx.glowColor, FxArt.Glow);

            // 불꽃: 바깥(주황) 줄 뒤에 안쪽(노랑) 줄을 겹친다
            const int outer = 7;
            const int inner = 5;
            fx.tongues = new Tongue[outer + inner];
            for (int i = 0; i < outer; i++)
            {
                float t = i / (float)(outer - 1);
                float x = Mathf.Lerp(-width * 0.5f, width * 0.5f, t);
                float h = Mathf.Lerp(95f, 150f, 1f - Mathf.Abs(t - 0.5f) * 2f);
                fx.tongues[i] = fx.MakeTongue(root, $"Outer{i}", flameSprite, x, 62f, h, FxArt.Hex(0xF2662B, 0.95f), i * 1.37f);
            }
            for (int i = 0; i < inner; i++)
            {
                float t = i / (float)(inner - 1);
                float x = Mathf.Lerp(-width * 0.38f, width * 0.38f, t);
                float h = Mathf.Lerp(60f, 95f, 1f - Mathf.Abs(t - 0.5f) * 2f);
                fx.tongues[outer + i] = fx.MakeTongue(root, $"Inner{i}", flameSprite, x, 40f, h, FxArt.Hex(0xFFD54A), 10f + i * 2.11f);
            }

            // 가스레인지 받침 (불꽃 밑동을 덮는다)
            FxArt.Img(root, "Burner", new Vector2(0, -6), new Vector2(width + 80, 26), FxArt.Hex(0x3A3330));
            FxArt.Img(root, "BurnerShine", new Vector2(0, 3), new Vector2(width + 60, 5), FxArt.Hex(0x6B625B));

            fx.current = fx.target = 1f;
            fx.Apply(0f);
            return fx;
        }

        public void SetIntensity(float value) => target = Mathf.Max(0f, value);

        private Tongue MakeTongue(Transform root, string name, Sprite sprite, float x, float w, float h, Color color, float seed)
        {
            var img = FxArt.Img(root, name, new Vector2(x, 0), new Vector2(w, h), color, sprite);
            img.rectTransform.pivot = new Vector2(0.5f, 0f); // 밑동 기준으로 늘었다 줄었다
            return new Tongue { rect = img.rectTransform, image = img, height = h, seed = seed, color = color };
        }

        private void Update()
        {
            current = Mathf.MoveTowards(current, target, Time.deltaTime * 2.5f);
            Apply(Time.time);
        }

        private void Apply(float time)
        {
            for (int i = 0; i < tongues.Length; i++)
            {
                var tg = tongues[i];
                float n = Mathf.PerlinNoise(tg.seed, time * 6f);          // 0~1
                float sway = (Mathf.PerlinNoise(tg.seed + 50f, time * 3f) - 0.5f) * 14f;
                float scaleY = current * Mathf.Lerp(0.7f, 1.15f, n);
                tg.rect.localScale = new Vector3(Mathf.Lerp(0.85f, 1.05f, n), scaleY, 1f);
                tg.rect.localRotation = Quaternion.Euler(0, 0, sway);
                var c = tg.color;
                c.a *= Mathf.Clamp01(current * 1.5f);
                tg.image.color = c;
                tg.image.enabled = current > 0.01f;
            }

            float flicker = Mathf.Lerp(0.8f, 1f, Mathf.PerlinNoise(99f, time * 8f));
            var g = glowColor;
            g.a *= Mathf.Clamp01(current) * flicker;
            glow.color = g;
            glow.enabled = current > 0.01f;
        }
    }
}
