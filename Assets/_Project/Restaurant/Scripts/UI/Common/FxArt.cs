using UnityEngine;
using UnityEngine.UI;

namespace Farm.UI
{
    /// <summary>
    /// 효과용 흰색 그림 (Assets/_Project/Restaurant/Art/Resources/M2Fx). Image.color로 색을 입혀 쓴다.
    /// UiFactory.CircleSprite는 에디터 씬 빌더에서만 채워지므로 런타임에 만드는 원은 여기 Circle을 쓴다.
    /// </summary>
    public static class FxArt
    {
        private static Sprite circle;
        private static Sprite glow;
        private static Sprite flame;
        private static Sprite restaurantBg;
        private static bool bgChecked;

        public static Sprite Circle => circle != null ? circle : circle = Resources.Load<Sprite>("M2Fx/circle");
        public static Sprite Glow => glow != null ? glow : glow = Resources.Load<Sprite>("M2Fx/glow");
        public static Sprite Flame => flame != null ? flame : flame = Resources.Load<Sprite>("M2Fx/flame");

        /// <summary>디자이너 배경 그림 (M2Fx/restaurant_bg). 넣어 두면 코드로 그린 배경 대신 이 그림을 쓴다.</summary>
        public static Sprite RestaurantBackground
        {
            get
            {
                if (!bgChecked)
                {
                    restaurantBg = Resources.Load<Sprite>("M2Fx/restaurant_bg");
                    bgChecked = true;
                }
                return restaurantBg;
            }
        }

        /// <summary>raycast를 받지 않는 단색(또는 그림) Image.</summary>
        public static Image Img(Transform parent, string name, Vector2 pos, Vector2 size, Color color,
            Sprite sprite = null, float rotation = 0f)
        {
            var img = UiFactory.Rect(parent, name, pos, size).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (rotation != 0f) img.rectTransform.localRotation = Quaternion.Euler(0, 0, rotation);
            return img;
        }

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
    }
}
