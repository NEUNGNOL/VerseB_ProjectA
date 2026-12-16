using UnityEngine;

namespace Farm.UI
{
    /// <summary>
    /// 그림형(펫) 주문 말풍선에 쓰는 기호 그림. Resources/Restaurant/RestaurantOrderArt 에셋 하나로 쓴다.
    /// 재료는 IngredientData.Icon을 쓰고, 여기에는 "+" 뒤에 오는 기호만 둔다.
    /// 그림은 Intro/Sprites/UI/System(팀 UI 아트) 것을 참조만 한다 (옮기거나 복사하지 않음).
    /// 에셋이 없거나 그림이 비어 있으면 말풍선은 예전처럼 글자로 나온다.
    /// </summary>
    [CreateAssetMenu(menuName = "Restaurant/Order Art", fileName = "RestaurantOrderArt")]
    public class RestaurantOrderArt : ScriptableObject
    {
        public const string ResourcePath = "Restaurant/RestaurantOrderArt";

        // 각 기호는 그림 + 잘라 쓸 부분(crop: 픽셀, 왼쪽 위 기준 x, y, 폭, 높이. 폭이 0이면 그림 전체).
        // 팀 아트는 그림자·여백이 크거나(배지) 여러 개가 한 장에 그려져(하트) 있어서 필요한 부분만 잘라 쓴다.

        [Header("하트 (이 재료만 들어간 요리)")]
        public Sprite heart;
        public RectInt heartCrop;

        [Header("따뜻한 것")]
        [Tooltip("글자 기호(사우나 기호 ♨). 비어 있지 않고 symbolFont가 있으면 그림 대신 이 기호를 쓴다")]
        public string warmSymbol = "\u2668";
        public Color warmSymbolColor = new Color(0.91f, 0.36f, 0.20f, 1f);
        [Tooltip("warmSymbol이 비었거나 기호 폰트가 없을 때 쓰는 그림")]
        public Sprite warm;
        public RectInt warmCrop;

        [Header("기호 폰트")]
        [Tooltip("♨ 같은 기호가 들어 있는 TMP 폰트. 레스토랑 기본 폰트(KOMACON SDF)는 한글 2,350자만 구워져 있어 ♨가 없다")]
        public TMPro.TMP_FontAsset symbolFont;

        [Header("빨간 것 (그림이 없으면 빨간 동그라미)")]
        public Sprite red;
        public RectInt redCrop;
        public Color redColor = new Color(0.86f, 0.25f, 0.22f, 1f);

        [Header("국물")]
        public Sprite soup;
        public RectInt soupCrop;

        // ---------- 주문 화면 디자인 (메인 시스템/레스토랑_주문씬_UI) ----------
        // 비어 있는 칸은 예전 모습 그대로 둔다.

        [Header("배경 (01_배경 포커스: 카운터·코인 병·소품이 그려진 그림)")]
        public Sprite background;
        [Tooltip("배경 그림에서 카운터가 시작되는 높이 (디자인 1536x864 기준 px). 이 아래를 손님 앞에 다시 덮는다.")]
        public float counterTopY = 657f;
        [Tooltip("코드로 그린 메뉴판을 배경 위에 계속 보여 줄지")]
        public bool showMenuBoard;

        [Header("말풍선 (07_말풍선)")]
        public Sprite bubble;

        [Header("대답 버튼 (08_대답_버튼)")]
        public Sprite acceptButton;
        public Sprite askButton;
        [Tooltip("\"네?\" 되묻기 버튼. 동작이 정해지면 켠다 (OrderScreenView.AskPressed).")]
        public bool showAskButton;

        [Header("손님 머리 위 이름표 (09_종족_배지)")]
        public Sprite badgeHuman;
        public Sprite badgePet;

        public static RestaurantOrderArt Load() => Resources.Load<RestaurantOrderArt>(ResourcePath);
    }
}
