using UnityEngine;

namespace Farm.UI
{
    /// <summary>조리 도구 그림 (Assets/_Project/Art/M2/Resources/M2Tools). 없으면 null (도형으로 표시).</summary>
    public static class KitchenArt
    {
        private static Sprite fryingPan;
        private static Sprite wok;

        public static Sprite FryingPan => fryingPan != null ? fryingPan : fryingPan = Resources.Load<Sprite>("M2Tools/frying_pan");
        public static Sprite Wok => wok != null ? wok : wok = Resources.Load<Sprite>("M2Tools/wok");
    }
}
