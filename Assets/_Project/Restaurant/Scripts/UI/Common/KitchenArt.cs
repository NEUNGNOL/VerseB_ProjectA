using UnityEngine;

namespace Farm.UI
{
    /// <summary>조리 도구 그림 (Assets/_Project/Restaurant/Art/Resources/M2Tools). 없으면 null (도형으로 표시).</summary>
    public static class KitchenArt
    {
        private static Sprite fryingPan;
        private static Sprite wok;
        private static Sprite hand;

        public static Sprite FryingPan => fryingPan != null ? fryingPan : fryingPan = Resources.Load<Sprite>("M2Tools/frying_pan");
        /// <summary>팬 손잡이를 잡는 손 (임시 그림. 같은 이름으로 덮어쓰면 바뀐다).</summary>
        public static Sprite Hand => hand != null ? hand : hand = Resources.Load<Sprite>("M2Tools/hand");
        public static Sprite Wok => wok != null ? wok : wok = Resources.Load<Sprite>("M2Tools/wok");
    }
}
