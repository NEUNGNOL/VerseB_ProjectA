using UnityEngine;

namespace Farm.UI
{
    /// <summary>
    /// 레스토랑 상단 바 그림. Resources/Restaurant/RestaurantHudArt 에셋 하나로 쓴다.
    /// 그림은 Intro/Sprites/UI/System/메인 시스템/레스토랑_주문씬_UI 것을 참조만 한다 (옮기거나 복사하지 않음).
    /// 코인 아이콘은 농장 HUD와 같은 그림(Farm/Art/Placeholder/ui_coin)을 쓴다.
    /// 에셋이 없으면 상단 바는 예전 갈색 바 그대로 나온다.
    /// </summary>
    [CreateAssetMenu(menuName = "Restaurant/HUD Art", fileName = "RestaurantHudArt")]
    public class RestaurantHudArt : ScriptableObject
    {
        public const string ResourcePath = "Restaurant/RestaurantHudArt";

        [Header("일차·시각 칸")]
        public Sprite datePanel;
        public Sprite dateIcon;

        [Header("만족도 칸")]
        public Sprite satisfactionPanel;
        public Sprite satisfactionIcon;

        [Header("코인 칸")]
        public Sprite coinPanel;
        [Tooltip("농장 HUD와 같은 코인 아이콘")]
        public Sprite coinIcon;
        public Sprite coinPlusButton;
        [Tooltip("코인 칸의 + 버튼을 보일지. 상점 등 동작이 정해지기 전까지 끈다")]
        public bool showCoinPlus = false;

        [Header("메뉴 버튼 (일시정지 메뉴를 연다)")]
        public Sprite menuPanel;
        public Sprite menuIcon;

        public static RestaurantHudArt Load() => Resources.Load<RestaurantHudArt>(ResourcePath);
    }
}
