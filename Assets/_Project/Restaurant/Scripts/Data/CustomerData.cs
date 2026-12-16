using System.Collections.Generic;
using UnityEngine;

namespace Farm.Data
{
    /// <summary>
    /// 레스토랑 손님 한 명의 주문 관련 데이터 (M2 범위).
    /// 외형·등장 스케줄·펫 계약 같은 정보는 다른 시스템 담당이라 여기 두지 않는다.
    /// </summary>
    [CreateAssetMenu(menuName = "Farm/Customer", fileName = "Customer_")]
    public class CustomerData : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Species species;
        [SerializeField] private Sprite portrait;
        [Tooltip("조리 화면 등 작은 칸에 쓰는 얼굴 그림. 비우면 Portrait를 쓴다 (펫처럼 정사각형 그림이면 비워도 됨)")]
        [SerializeField] private Sprite faceIcon;

        [Header("주문")]
        [SerializeField] private OrderType orderType;
        [Tooltip("재료형·그림형: 들어갔으면 하는 재료")]
        [SerializeField] private IngredientData wantedIngredient;
        [Tooltip("느낌형·그림형: 원하는 요리 특징")]
        [SerializeField] private DishTag wantedTags;
        [Tooltip("주문 대사. {ingredient}는 재료 이름으로 바뀐다")]
        [SerializeField, TextArea] private string orderLine;

        [Header("취향")]
        [SerializeField] private List<IngredientData> likedIngredients = new List<IngredientData>();
        [Tooltip("이 재료가 들어가면 '싫어함' 판정")]
        [SerializeField] private List<IngredientData> dislikedIngredients = new List<IngredientData>();
        [Tooltip("이 요리를 받으면 '싫어함' 판정 (예: 토토의 감자 단독 요리)")]
        [SerializeField] private List<RecipeData> dislikedRecipes = new List<RecipeData>();

        public string Id => id;
        public string DisplayName => displayName;
        public Species Species => species;
        public Sprite Portrait => portrait;
        public Sprite FaceIcon => faceIcon != null ? faceIcon : portrait;
        public OrderType OrderType => orderType;
        public IngredientData WantedIngredient => wantedIngredient;
        public DishTag WantedTags => wantedTags;
        public string OrderLine => orderLine;
        public IReadOnlyList<IngredientData> LikedIngredients => likedIngredients;
        public IReadOnlyList<IngredientData> DislikedIngredients => dislikedIngredients;
        public IReadOnlyList<RecipeData> DislikedRecipes => dislikedRecipes;

#if UNITY_EDITOR
        public void EditorSetup(string newId, string newName, Species newSpecies, OrderType newType,
            IngredientData newWanted, DishTag newTags, string newLine,
            IngredientData[] liked, IngredientData[] dislikedIng, RecipeData[] dislikedRec)
        {
            id = newId;
            displayName = newName;
            species = newSpecies;
            orderType = newType;
            wantedIngredient = newWanted;
            wantedTags = newTags;
            orderLine = newLine;
            likedIngredients = new List<IngredientData>(liked ?? new IngredientData[0]);
            dislikedIngredients = new List<IngredientData>(dislikedIng ?? new IngredientData[0]);
            dislikedRecipes = new List<RecipeData>(dislikedRec ?? new RecipeData[0]);
        }
#endif
    }
}
