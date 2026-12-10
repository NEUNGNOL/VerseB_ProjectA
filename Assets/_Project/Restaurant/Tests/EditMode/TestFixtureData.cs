using System.Collections.Generic;
using Farm.Data;
using UnityEngine;

namespace Farm.Tests
{
    /// <summary>테스트마다 노션 2-3 테스트 세트를 메모리에 만든다 (에셋 파일 없이).</summary>
    public class TestFixtureData
    {
        public IngredientData Potato, Tomato;
        public RecipeData BakedPotato, GrilledTomato, HashBrown, TomatoSoup, Stew;
        public CustomerData Tom, Roy, Magda, Mungchi, Toto;
        public List<RecipeData> Recipes;
        private readonly List<Object> created = new List<Object>();

        public TestFixtureData()
        {
            Potato = Make<IngredientData>(); Potato.EditorSetup("potato", "감자", Element.Earth);
            Tomato = Make<IngredientData>(); Tomato.EditorSetup("tomato", "토마토", Element.Fire);

            BakedPotato = Make<RecipeData>();
            BakedPotato.EditorSetup("baked_potato", "감자구이", DishTag.Cooked | DishTag.Grilled, 30, Amt(Potato, 1));
            GrilledTomato = Make<RecipeData>();
            GrilledTomato.EditorSetup("grilled_tomato", "구운 토마토", DishTag.Cooked | DishTag.Grilled | DishTag.Red, 30, Amt(Tomato, 1));
            HashBrown = Make<RecipeData>();
            HashBrown.EditorSetup("hash_brown", "해시브라운", DishTag.Cooked | DishTag.Grilled, 50, Amt(Potato, 2));
            TomatoSoup = Make<RecipeData>();
            TomatoSoup.EditorSetup("tomato_soup", "토마토 수프", DishTag.Cooked | DishTag.Warm | DishTag.Red | DishTag.Soup, 50, Amt(Tomato, 2));
            Stew = Make<RecipeData>();
            Stew.EditorSetup("stew", "토마토 감자 스튜", DishTag.Cooked | DishTag.Warm | DishTag.Red | DishTag.Soup, 70, Amt(Potato, 1), Amt(Tomato, 1));
            Recipes = new List<RecipeData> { BakedPotato, GrilledTomato, HashBrown, TomatoSoup, Stew };

            Tom = Make<CustomerData>();
            Tom.EditorSetup("tom", "톰", Species.Human, OrderType.Ingredient, Potato, DishTag.None,
                "감자 하나 넣은 걸로 부탁하네!", new[] { Potato }, null, null);
            Roy = Make<CustomerData>();
            Roy.EditorSetup("roy", "로이", Species.Human, OrderType.Rumor, null, DishTag.None,
                "{customer} 님이 먹었다는 그 {ingredient} 어쩌고요!", new[] { Tomato }, null, null);
            Magda = Make<CustomerData>();
            Magda.EditorSetup("magda", "마그다", Species.Human, OrderType.Feeling, null, DishTag.Warm | DishTag.Red,
                "속이 뜨끈해지는 빨간 거, 그런 것도 되나?", null, null, null);
            Mungchi = Make<CustomerData>();
            Mungchi.EditorSetup("mungchi", "뭉치", Species.Pet, OrderType.Picture, Potato, DishTag.None,
                "", new[] { Potato }, new[] { Tomato }, null);
            Toto = Make<CustomerData>();
            Toto.EditorSetup("toto", "토토", Species.Pet, OrderType.Picture, Tomato, DishTag.Warm,
                "", new[] { Tomato }, null, new[] { BakedPotato, HashBrown });
        }

        public static IngredientAmount Amt(IngredientData i, int n) => new IngredientAmount(i, n);

        public static IngredientAmount[] Pick(params IngredientAmount[] a) => a;

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            created.Add(o);
            return o;
        }

        public void Dispose()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
        }
    }
}
