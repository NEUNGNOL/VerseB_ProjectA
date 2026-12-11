using System.Collections.Generic;
using Farm.Data;
using Farm.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Farm.Editor
{
    /// <summary>
    /// 노션 2-3 테스트 세트(재료 2 · 요리 5)와 M2용 손님 5명을 에셋으로 만든다.
    /// 다시 실행하면 같은 경로의 에셋 값을 덮어쓴다(GUID 유지).
    /// </summary>
    public static class TestDataGenerator
    {
        private const string Root = "Assets/_Project/Restaurant/Data/Test";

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
                potato, DishTag.None, "{ingredient} 하나 넣은 걸로 부탁하네!",
                new[] { potato, tomato }, null, null);

            Load<CustomerData>("Customer_Roy").EditorSetup(
                "roy", "로이", Species.Human, OrderType.Rumor,
                null, DishTag.None, "{customer} 님이 먹었다는 그 {ingredient} 어쩌고요!",
                new[] { tomato, potato }, null, null);

            Load<CustomerData>("Customer_Magda").EditorSetup(
                "magda", "마그다", Species.Human, OrderType.Feeling,
                null, DishTag.Warm | DishTag.Red, "속이 뜨끈해지는 빨간 거, 그런 것도 되나?",
                new[] { tomato, potato }, null, null); // 느낌형이 아직 안 열렸을 때는 선호 재료로 재료형 주문

            Load<CustomerData>("Customer_Mungchi").EditorSetup(
                "mungchi", "뭉치", Species.Pet, OrderType.Picture,
                potato, DishTag.None, "",
                new[] { potato }, new[] { tomato }, null);

            Load<CustomerData>("Customer_Toto").EditorSetup(
                "toto", "토토", Species.Pet, OrderType.Picture,
                tomato, DishTag.Warm, "",
                new[] { tomato }, null, new[] { bakedPotato, hashBrown });

            // 그림 연결 (팀 디자인 브랜치 그림을 배경만 투명하게 바꾼 임시본, Assets/_Project/Restaurant/Art)
            SetSprite(potato, "icon", "Food/ing_potato");
            SetSprite(tomato, "icon", "Food/ing_tomato");
            SetSprite(bakedPotato, "icon", "Food/dish_baked_potato");
            SetSprite(grilledTomato, "icon", "Food/dish_grilled_tomato");
            SetSprite(hashBrown, "icon", "Food/dish_hash_brown");
            SetSprite(tomatoSoup, "icon", "Food/dish_tomato_soup");
            SetSprite(stew, "icon", "Food/dish_tomato_potato_stew");
            SetSprite(Load<CustomerData>("Customer_Mungchi"), "portrait", "Resources/M2Pets/normal_earth");
            SetSprite(Load<CustomerData>("Customer_Toto"), "portrait", "Resources/M2Pets/normal_fire");

            var schedule = BuildSchedule();
            AssignScheduleToOpenScene(schedule);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[TestDataGenerator] 재료 2, 요리 5, 손님 5, 스케줄 3일 생성 완료: {Root}");
        }

        /// <summary>기본 스케줄 위치. 라우터가 스케줄 칸이 비어 있으면 Resources.Load로 불러온다.</summary>
        public const string ScheduleFolder = "Assets/_Project/Restaurant/Resources/Restaurant";
        public const string SchedulePath = ScheduleFolder + "/DaySchedule.asset";

        /// <summary>
        /// 테스트 스케줄 1~3일차 (데이터 아키텍처 DayData 구조). 4일차부터는 3일차를 반복한다.
        /// 날마다 후보(npcOrder) 중 손님 수만큼 랜덤으로 뽑아서, 같은 날도 영업마다 구성이 달라진다.
        /// 느낌형(마그다)은 풀과 상관없이 요리를 3개 발견해야 열린다. 이름형은 마을 인지도가 생기기 전까지 안 열린다.
        /// </summary>
        private static DayScheduleData BuildSchedule()
        {
            var tom = Load<CustomerData>("Customer_Tom");
            var roy = Load<CustomerData>("Customer_Roy");
            var magda = Load<CustomerData>("Customer_Magda");
            var mungchi = Load<CustomerData>("Customer_Mungchi");
            var toto = Load<CustomerData>("Customer_Toto");

            EnsureFolder(ScheduleFolder);
            var schedule = AssetDatabase.LoadAssetAtPath<DayScheduleData>(SchedulePath);
            if (schedule == null)
            {
                schedule = ScriptableObject.CreateInstance<DayScheduleData>();
                AssetDatabase.CreateAsset(schedule, SchedulePath);
            }
            EditorUtility.SetDirty(schedule);
            schedule.EditorSetDays(new List<DayScheduleData.DayEntry>
            {
                new DayScheduleData.DayEntry
                {
                    day = 1, customerCount = 3,
                    npcOrder = new List<CustomerData> { tom, roy, magda, mungchi, toto },
                    orderTypePool = new List<OrderType> { OrderType.Ingredient, OrderType.Picture }
                },
                new DayScheduleData.DayEntry
                {
                    day = 2, customerCount = 4,
                    npcOrder = new List<CustomerData> { tom, roy, magda, mungchi, toto },
                    orderTypePool = new List<OrderType> { OrderType.Ingredient, OrderType.Picture, OrderType.Rumor }
                },
                new DayScheduleData.DayEntry
                {
                    day = 3, customerCount = 4,
                    npcOrder = new List<CustomerData> { tom, roy, magda, mungchi, toto },
                    orderTypePool = new List<OrderType>
                        { OrderType.Ingredient, OrderType.Picture, OrderType.Rumor, OrderType.Name }
                }
            });
            return schedule;
        }

        /// <summary>지금 열린 씬에 레스토랑 라우터가 있고 스케줄이 비어 있으면 연결한다 (씬을 다시 만들지 않아도 되도록).</summary>
        /// <remarks>연결하지 않아도 라우터가 Resources에서 기본 스케줄을 불러온다.</remarks>
        private static void AssignScheduleToOpenScene(DayScheduleData schedule)
        {
            var router = Object.FindObjectOfType<RestaurantScreenRouter>();
            if (router == null) return;
            var so = new SerializedObject(router);
            var prop = so.FindProperty("daySchedule");
            if (prop == null || prop.objectReferenceValue != null) return;
            prop.objectReferenceValue = schedule;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(router.gameObject.scene);
            Debug.Log("[TestDataGenerator] 열린 씬의 RestaurantScreenRouter에 스케줄을 연결했어요. 씬을 저장해 주세요.");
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

        private const string ArtRoot = "Assets/_Project/Restaurant/Art";

        /// <summary>그림이 있으면 연결하고, 없으면 그대로 둔다 (도형으로 표시).</summary>
        private static void SetSprite(Object asset, string field, string artPath)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/{artPath}.png");
            if (sprite == null) return;
            var so = new SerializedObject(asset);
            so.FindProperty(field).objectReferenceValue = sprite;
            so.ApplyModifiedPropertiesWithoutUndo();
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
