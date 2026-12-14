using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>손님 한 명의 주문. 판정에 쓰는 조건과 화면에 보일 내용을 함께 가진다.</summary>
    public class Order
    {
        public CustomerData Customer { get; }
        /// <summary>실제로 적용된 주문 유형. 조건이 안 되면 재료형으로 대체될 수 있다.</summary>
        public OrderType Type { get; }
        public IngredientData WantedIngredient { get; }
        public DishTag WantedTags { get; }
        /// <summary>소문형·이름형에서 손님이 가리키는 요리. 없으면 null.</summary>
        public RecipeData TargetRecipe { get; }
        /// <summary>말풍선 텍스트. 그림형이면 비어 있고 아이콘으로 보여준다.</summary>
        public string DisplayText { get; }

        public Order(CustomerData customer, OrderType type, IngredientData wantedIngredient,
            DishTag wantedTags, RecipeData targetRecipe, string displayText)
        {
            Customer = customer;
            Type = type;
            WantedIngredient = wantedIngredient;
            WantedTags = wantedTags;
            TargetRecipe = targetRecipe;
            DisplayText = displayText;
        }

        public bool IsPicture => Type == OrderType.Picture;
    }
}
