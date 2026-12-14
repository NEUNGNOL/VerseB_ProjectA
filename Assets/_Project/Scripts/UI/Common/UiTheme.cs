using UnityEngine;

namespace Farm.UI
{
    /// <summary>스케치 v7 색감. 색을 바꿀 땐 여기만 고친다.</summary>
    public static class UiTheme
    {
        public static readonly Color Background = Hex(0xF7F1E8);
        public static readonly Color Panel      = Hex(0xFBF7F0);
        public static readonly Color Header     = Hex(0x5B4636);
        public static readonly Color Line       = Hex(0x3E3229);
        public static readonly Color Text       = Hex(0x3E3229);
        public static readonly Color TextLight  = Hex(0xFFFFFF);
        public static readonly Color Green      = Hex(0x5FA34A);
        public static readonly Color Orange     = Hex(0xF0A048);
        public static readonly Color Grey       = Hex(0xCFC8BE);
        public static readonly Color Locked     = Hex(0xDDD6CC);
        public static readonly Color Pink       = Hex(0xF08FA8);
        public static readonly Color Cream      = Hex(0xFFF4D6);
        public static readonly Color Wood       = Hex(0xE8D9BE);
        public static readonly Color Pan        = Hex(0x55504B);
        public static readonly Color Floor      = Hex(0xE6DACB);
        public static readonly Color Dim        = new Color(0f, 0f, 0f, 0.6f);

        public static Color ElementColor(Farm.Data.Element element)
        {
            switch (element)
            {
                case Farm.Data.Element.Fire:  return Hex(0xF08A3C);
                case Farm.Data.Element.Water: return Hex(0x4A7FE0);
                case Farm.Data.Element.Earth: return Hex(0xA98458);
                case Farm.Data.Element.Wind:  return Hex(0x6CC6A8);
                case Farm.Data.Element.Light: return Hex(0xF2D24B);
                default: return Grey;
            }
        }

        private static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }
    }
}
