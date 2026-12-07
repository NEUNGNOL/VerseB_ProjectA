using System.Collections.Generic;
using Farm.Data;
using Farm.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Farm.Editor
{
    /// <summary>
    /// 스케치 v7 기준 레스토랑 메인 씬(영업 전 → 주문 → 조리 4단계 → 정산)을 코드로 만든다.
    /// 만든 뒤에는 씬에서 위치·색을 자유롭게 고쳐도 된다 (다시 실행하면 덮어쓰니 주의).
    /// </summary>
    public static class RestaurantMainSceneBuilder
    {
        private const string DataRoot = "Assets/_Project/Data/Test";
        private const string ScenePath = "Assets/_Project/Scenes/RestaurantMain.unity";
        private const string FontPath = "Assets/_Project/Font/KOMACON SDF.asset";

        [MenuItem("Tools/Farm/레스토랑 메인 씬 만들기")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<RecipeData>($"{DataRoot}/Recipe_BakedPotato.asset") == null)
            {
                TestDataGenerator.Generate();
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            UiFactory.Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (UiFactory.Font == null)
            {
                Debug.LogWarning($"[RestaurantMainSceneBuilder] {FontPath} 이(가) 없어 TMP 기본 폰트를 씁니다.");
                UiFactory.Font = TMP_Settings.defaultFontAsset;
            }
            UiFactory.RoundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            UiFactory.CircleSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            try
            {
                BuildScene();
            }
            finally
            {
                UiFactory.Font = null;
                UiFactory.RoundSprite = null;
                UiFactory.CircleSprite = null;
            }
        }

        private static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var root = canvasGo.transform;

            var bg = UiFactory.Stretch(root, "Background").gameObject.AddComponent<Image>();
            bg.color = UiTheme.Background;

            // 화면들 (헤더 아래 영역)
            var prep = UiFactory.Stretch(root, "0_PrepScreen", 0, 0, 70, 0).gameObject.AddComponent<PrepScreenView>();
            prep.Build(DefaultPets());
            var order = UiFactory.Stretch(root, "A_OrderScreen", 0, 0, 70, 0).gameObject.AddComponent<OrderScreenView>();
            order.Build();
            var cook = UiFactory.Stretch(root, "B_CookScreen", 0, 0, 70, 0).gameObject.AddComponent<CookScreenView>();
            cook.Build();

            // 헤더 (화면 위)
            var headerRt = UiFactory.Rect(root, "HeaderBar", Vector2.zero, new Vector2(0, 70));
            headerRt.anchorMin = new Vector2(0, 1);
            headerRt.anchorMax = new Vector2(1, 1);
            headerRt.pivot = new Vector2(0.5f, 1);
            headerRt.anchoredPosition = Vector2.zero;
            var header = headerRt.gameObject.AddComponent<HeaderBarView>();
            header.Build();

            // 정산 (맨 위 오버레이)
            var settlement = UiFactory.Stretch(root, "SettlementScreen").gameObject.AddComponent<SettlementScreenView>();
            settlement.Build();

            order.gameObject.SetActive(false);
            cook.gameObject.SetActive(false);
            settlement.gameObject.SetActive(false);

            // 라우터
            var router = new GameObject("RestaurantScreenRouter").AddComponent<RestaurantScreenRouter>();
            var so = new SerializedObject(router);
            SetList(so, "recipes", "Recipe_BakedPotato", "Recipe_GrilledTomato", "Recipe_HashBrown",
                "Recipe_TomatoSoup", "Recipe_TomatoPotatoStew");
            SetList(so, "customers", "Customer_Tom", "Customer_Mungchi", "Customer_Roy",
                "Customer_Magda", "Customer_Toto");
            SetStock(so, ("Ingredient_Potato", 12), ("Ingredient_Tomato", 8));
            so.FindProperty("header").objectReferenceValue = header;
            so.FindProperty("prepScreen").objectReferenceValue = prep;
            so.FindProperty("orderScreen").objectReferenceValue = order;
            so.FindProperty("cookScreen").objectReferenceValue = cook;
            so.FindProperty("settlementScreen").objectReferenceValue = settlement;
            so.ApplyModifiedPropertiesWithoutUndo();

            TestDataGenerator.EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[RestaurantMainSceneBuilder] {ScenePath} 생성 완료. Play로 확인하세요.");
        }

        /// <summary>펫 시스템이 생기기 전까지 쓰는 임시 펫 (노션 4-2 시작 펫 + 손님 펫).</summary>
        private static List<PrepScreenView.PetInfo> DefaultPets()
        {
            return new List<PrepScreenView.PetInfo>
            {
                new PrepScreenView.PetInfo { displayName = "화롱", element = Element.Fire,  affinityLevel = 3 },
                new PrepScreenView.PetInfo { displayName = "포포", element = Element.Wind,  affinityLevel = 4 },
                new PrepScreenView.PetInfo { displayName = "모찌", element = Element.Earth, affinityLevel = 5, atFarm = true },
                new PrepScreenView.PetInfo { displayName = "뭉치", element = Element.Earth, affinityLevel = 3 },
                new PrepScreenView.PetInfo { displayName = "토토", element = Element.Fire,  affinityLevel = 4 },
                new PrepScreenView.PetInfo { displayName = "루루", element = Element.Water, affinityLevel = 5 },
                new PrepScreenView.PetInfo { displayName = "???", locked = true },
                new PrepScreenView.PetInfo { displayName = "???", locked = true },
            };
        }

        private static void SetList(SerializedObject so, string field, params string[] assetNames)
        {
            var prop = so.FindProperty(field);
            prop.arraySize = assetNames.Length;
            for (int i = 0; i < assetNames.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<ScriptableObject>($"{DataRoot}/{assetNames[i]}.asset");
            }
        }

        private static void SetStock(SerializedObject so, params (string asset, int count)[] items)
        {
            var prop = so.FindProperty("startingStock");
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var element = prop.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("ingredient").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<IngredientData>($"{DataRoot}/{items[i].asset}.asset");
                element.FindPropertyRelative("count").intValue = items[i].count;
            }
        }
    }
}
