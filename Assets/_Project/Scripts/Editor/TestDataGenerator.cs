using Farm.Data;
using UnityEditor;
using UnityEngine;

namespace Farm.Editor
{
    /// <summary>
    /// 노션 2-3 테스트 세트(재료 2 · 요리 5)와 M2용 손님 5명을 에셋으로 만든다.
    /// 다시 실행하면 같은 경로의 에셋 값을 덮어쓴다(GUID 유지).
    /// </summary>
    public static class TestDataGenerator
    {
        private const string Root = "Assets/_Project/Data/Test";

        [MenuItem("Tools/Farm/테스트 데이터 생성")]
        public static void Generate()
        {
            EnsureFolder(Root);

            // 재료
            var potato = Load<IngredientData>("Ingredient_Potato");
            potato.EditorSetup("potato", "감자", Element.Earth);
            var tomato = Load<IngredientData>("Ingredient_Tomato");
            tomato.EditorSetup("tomato", "토마토", Element.Fire);

            // 요리 (가격은 임시값)
            var bakedPotato = Load<RecipeData>("Recipe_BakedPotato");
            bakedPotato.EditorSetup("baked_potato", "감자구이",
                DishTag.Cooked | DishTag.Grilled, 30,
                new IngredientAmount(potato, 1));

            var grilledTomato = Load<RecipeData>("Recipe_GrilledTomato");
            grilledTomato.EditorSetup("grilled_tomato", "구운 토마토",
                DishTag.Cooked | DishTag.Grilled | DishTag.Red, 30,
                new IngredientAmount(tomato, 1));

            var hashBrown = Load<RecipeData>("Recipe_HashBrown");
            hashBrown.EditorSetup("hash_brown", "해시브라운",
                DishTag.Cooked | DishTag.Grilled, 50,
                new IngredientAmount(potato, 2));

            var tomatoSoup = Load<RecipeData>("Recipe_TomatoSoup");
            tomatoSoup.EditorSetup("tomato_soup", "토마토 수프",
                DishTag.Cooked | DishTag.Warm | DishTag.Red | DishTag.Soup, 50,
                new IngredientAmount(tomato, 2));

            var stew = Load<RecipeData>("Recipe_TomatoPotatoStew");
            stew.EditorSetup("tomato_potato_stew", "토마토 감자 스튜",
                DishTag.Cooked | DishTag.Warm | DishTag.Red | DishTag.Soup, 70,
                new IngredientAmount(potato, 1), new IngredientAmount(tomato, 1));

            // 손님 (노션 5장)
            Load<CustomerData>("Customer_Tom").EditorSetup(
                "tom", "톰", Species.Human, OrderType.Ingredient,
                potato, DishTag.None, "감자 하나 넣은 걸로 부탁하네!",
                new[] { potato }, null, null);

            Load<CustomerData>("Customer_Roy").EditorSetup(
                "roy", "로이", Species.Human, OrderType.Rumor,
                null, DishTag.None, "{customer} 님이 먹었다는 그 {ingredient} 어쩌고요!",
                new[] { tomato }, null, null);

            Load<CustomerData>("Customer_Magda").EditorSetup(
                "magda", "마그다", Species.Human, OrderType.Feeling,
                null, DishTag.Warm | DishTag.Red, "속이 뜨끈해지는 빨간 거, 그런 것도 되나?",
                null, null, null);

            Load<CustomerData>("Customer_Mungchi").EditorSetup(
                "mungchi", "뭉치", Species.Pet, OrderType.Picture,
                potato, DishTag.None, "",
                new[] { potato }, new[] { tomato }, null);

            Load<CustomerData>("Customer_Toto").EditorSetup(
                "toto", "토토", Species.Pet, OrderType.Picture,
                tomato, DishTag.Warm, "",
                new[] { tomato }, null, new[] { bakedPotato, hashBrown });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[TestDataGenerator] 재료 2, 요리 5, 손님 5 생성 완료: {Root}");
        }

        /// <summary>AssetDatabase가 아는 폴더로 만든다 (System.IO로 만들면 CreateAsset이 실패할 수 있음).</summary>
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var slash = path.LastIndexOf('/');
            var parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        private static T Load<T>(string name) where T : ScriptableObject
        {
            var path = $"{Root}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
