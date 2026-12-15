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
    /// - "테스트 데이터 생성": 없는 에셋만 만든다. 이미 있는 에셋(구글 시트로 고친 값 포함)은 건드리지 않는다.
    /// - "테스트 데이터 강제 재생성": 확인 창을 거쳐 모든 테스트 에셋을 원래 값으로 덮어쓴다(GUID 유지).
    /// </summary>
    public static class TestDataGenerator
    {
        private const string Root = "Assets/_Project/Restaurant/Data/Test";

        /// <summary>이번 실행에서 값을 써도 되는지: 강제 재생성이거나 이번에 새로 만든 에셋.</summary>
        private static bool overwrite;
        private static readonly HashSet<Object> createdNow = new HashSet<Object>();
        private static bool ShouldSet(Object asset) => overwrite || createdNow.Contains(asset);

        [MenuItem("Tools/Farm/테스트 데이터 생성 (없는 것만)")]
        public static void Generate() => Run(false);

        [MenuItem("Tools/Farm/테스트 데이터 강제 재생성 (원래 값으로 덮어쓰기)")]
        public static void Regenerate()
        {
            if (!EditorUtility.DisplayDialog("테스트 데이터 강제 재생성",
                    $"{Root}의 재료·요리·손님과 기본 스케줄을 원래 테스트 값으로 덮어써요.\n" +
                    "구글 시트로 고친 값도 되돌아가요. 계속할까요?", "덮어쓰기", "취소"))
                return;
            Run(true);
        }

        private static void Run(bool force)
        {
            overwrite = force;
            createdNow.Clear();
            EnsureFolder(Root);

            // 재료
            var potato = Load<IngredientData>("Ingredient_Potato");
            if (ShouldSet(potato)) potato.EditorSetup("potato", "감자", Element.Earth);
            var tomato = Load<IngredientData>("Ingredient_Tomato");
            if (ShouldSet(tomato)) tomato.EditorSetup("tomato", "토마토", Element.Fire);

            // 요리 (가격은 임시값)
            var bakedPotato = Load<RecipeData>("Recipe_BakedPotato");
            if (ShouldSet(bakedPotato)) bakedPotato.EditorSetup("baked_potato", "감자구이",
                DishTag.Cooked | DishTag.Grilled, 30,
                new IngredientAmount(potato, 1));

            var grilledTomato = Load<RecipeData>("Recipe_GrilledTomato");
            if (ShouldSet(grilledTomato)) grilledTomato.EditorSetup("grilled_tomato", "구운 토마토",
                DishTag.Cooked | DishTag.Grilled | DishTag.Red, 30,
                new IngredientAmount(tomato, 1));

            var hashBrown = Load<RecipeData>("Recipe_HashBrown");
            if (ShouldSet(hashBrown)) hashBrown.EditorSetup("hash_brown", "해시브라운",
                DishTag.Cooked | DishTag.Grilled, 50,
                new IngredientAmount(potato, 2));

            var tomatoSoup = Load<RecipeData>("Recipe_TomatoSoup");
            if (ShouldSet(tomatoSoup)) tomatoSoup.EditorSetup("tomato_soup", "토마토 수프",
                DishTag.Cooked | DishTag.Warm | DishTag.Red | DishTag.Soup, 50,
                new IngredientAmount(tomato, 2));

            var stew = Load<RecipeData>("Recipe_TomatoPotatoStew");
            if (ShouldSet(stew)) stew.EditorSetup("tomato_potato_stew", "토마토 감자 스튜",
                DishTag.Cooked | DishTag.Warm | DishTag.Red | DishTag.Soup, 70,
                new IngredientAmount(potato, 1), new IngredientAmount(tomato, 1));

            // 손님 (노션 5장)
            var cTom = Load<CustomerData>("Customer_Tom");
            if (ShouldSet(cTom)) cTom.EditorSetup(
                "tom", "톰", Species.Human, OrderType.Ingredient,
                potato, DishTag.None, "{ingredient} 하나 넣은 걸로 부탁하네!",
                new[] { potato, tomato }, null, null);

            var cRoy = Load<CustomerData>("Customer_Roy");
            if (ShouldSet(cRoy)) cRoy.EditorSetup(
                "roy", "로이", Species.Human, OrderType.Rumor,
                null, DishTag.None, "{customer} 님이 먹었다는 그 {ingredient} 어쩌고요!",
                new[] { tomato, potato }, null, null);

            var cMagda = Load<CustomerData>("Customer_Magda");
            if (ShouldSet(cMagda)) cMagda.EditorSetup(
                "magda", "마그다", Species.Human, OrderType.Feeling,
                null, DishTag.Warm | DishTag.Red, "속이 뜨끈해지는 빨간 거, 그런 것도 되나?",
                new[] { tomato, potato }, null, null); // 느낌형이 아직 안 열렸을 때는 선호 재료로 재료형 주문

            var cMungchi = Load<CustomerData>("Customer_Mungchi");
            if (ShouldSet(cMungchi)) cMungchi.EditorSetup(
                "mungchi", "뭉치", Species.Pet, OrderType.Picture,
                potato, DishTag.None, "",
                new[] { potato }, new[] { tomato }, null);

            var cToto = Load<CustomerData>("Customer_Toto");
            if (ShouldSet(cToto)) cToto.EditorSetup(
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
            SetSprite(cMungchi, "portrait", "Resources/M2Pets/normal_earth");
            SetSprite(cToto, "portrait", "Resources/M2Pets/normal_fire");

            var schedule = BuildSchedule();
            AssignScheduleToOpenScene(schedule);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(force
                ? $"[TestDataGenerator] 재료 2, 요리 5, 손님 5, 스케줄 3일을 원래 값으로 덮어썼어요: {Root}"
                : $"[TestDataGenerator] 없는 에셋만 만들었어요: 새로 {createdNow.Count}개 (이미 있는 에셋은 그대로): {Root}");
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
                createdNow.Add(schedule);
            }
            if (!ShouldSet(schedule)) return schedule; // 이미 있는 스케줄(시트로 고친 것 포함)은 그대로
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
            if (!ShouldSet(asset)) return;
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
                createdNow.Add(asset);
            }
            if (ShouldSet(asset)) EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
