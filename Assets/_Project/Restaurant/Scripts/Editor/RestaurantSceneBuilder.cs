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
    /// M2 테스트 씬을 코드로 만든다. 먼저 "테스트 데이터 생성"을 실행해야 한다.
    /// UI 텍스트는 TextMeshPro + 한글 Static 폰트 에셋(KOMACON SDF, 2,350자)으로 만든다.
    /// </summary>
    public static class RestaurantSceneBuilder
    {
        private const string DataRoot = "Assets/_Project/Restaurant/Data/Test";
        private const string ScenePath = "Assets/_Project/Restaurant/Scenes/RestaurantTest.unity";
        private const string FontPath = "Assets/_Project/Restaurant/Font/KOMACON SDF.asset";

        [MenuItem("Tools/Farm/테스트 레스토랑 씬 만들기")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<RecipeData>($"{DataRoot}/Recipe_BakedPotato.asset") == null)
            {
                TestDataGenerator.Generate();
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                Debug.LogWarning($"[RestaurantSceneBuilder] {FontPath} 이(가) 없어 TMP 기본 폰트를 씁니다. " +
                                 "한글이 □로 보이면 Font Asset Creator로 폰트 에셋을 먼저 만드세요.");
                font = TMP_Settings.defaultFontAsset;
            }

            // Canvas · EventSystem
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var root = canvasGo.transform;

            // 주문
            var customerName = MakeText(root, "CustomerName", font, 32, new Vector2(0, 300), new Vector2(900, 50));
            var order = MakeText(root, "OrderBubble", font, 28, new Vector2(0, 240), new Vector2(1100, 60));
            var progress = MakeText(root, "Progress", font, 20, new Vector2(520, 330), new Vector2(220, 40));

            // 조리
            var buttonRow = new GameObject("IngredientButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            buttonRow.transform.SetParent(root, false);
            var rowRect = (RectTransform)buttonRow.transform;
            rowRect.anchoredPosition = new Vector2(0, 130);
            rowRect.sizeDelta = new Vector2(700, 70);
            var layout = buttonRow.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            var template = MakeButton(buttonRow.transform, "IngredientButtonTemplate", font, "재료 +1", Vector2.zero);

            var picked = MakeText(root, "PickedText", font, 24, new Vector2(0, 60), new Vector2(1100, 40));
            var stock = MakeText(root, "StockText", font, 20, new Vector2(0, 20), new Vector2(1100, 30));
            var cook = MakeButton(root, "CookButton", font, "조리 시작", new Vector2(-180, -50));
            var clear = MakeButton(root, "ClearButton", font, "비우기", new Vector2(0, -50));
            var endDay = MakeButton(root, "EndDayButton", font, "영업 종료", new Vector2(180, -50));
            var result = MakeText(root, "ResultText", font, 24, new Vector2(0, -180), new Vector2(1100, 140));

            // 정산 패널
            var panel = new GameObject("SettlementPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root, false);
            var panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
            var settlement = MakeText(panel.transform, "SettlementText", font, 26, new Vector2(0, 40), new Vector2(1000, 520));
            var restart = MakeButton(panel.transform, "RestartButton", font, "다음 날", new Vector2(0, -280));

            // 컨트롤러 연결
            var controller = new GameObject("RestaurantController").AddComponent<RestaurantController>();
            var so = new SerializedObject(controller);
            SetList(so, "recipes", "Recipe_BakedPotato", "Recipe_GrilledTomato", "Recipe_HashBrown",
                "Recipe_TomatoSoup", "Recipe_TomatoPotatoStew");
            SetList(so, "customers", "Customer_Tom", "Customer_Mungchi", "Customer_Roy",
                "Customer_Magda", "Customer_Toto");
            SetStock(so, ("Ingredient_Potato", 10), ("Ingredient_Tomato", 10));
            Set(so, "customerNameText", customerName);
            Set(so, "orderText", order);
            Set(so, "progressText", progress);
            Set(so, "ingredientButtonRoot", buttonRow.transform);
            Set(so, "ingredientButtonTemplate", template);
            Set(so, "pickedText", picked);
            Set(so, "stockText", stock);
            Set(so, "cookButton", cook);
            Set(so, "clearButton", clear);
            Set(so, "endDayButton", endDay);
            Set(so, "resultText", result);
            Set(so, "settlementPanel", panel);
            Set(so, "settlementText", settlement);
            Set(so, "restartButton", restart);
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.SetActive(false);

            TestDataGenerator.EnsureFolder("Assets/_Project/Restaurant/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[RestaurantSceneBuilder] {ScenePath} 생성 완료. Play로 확인하세요.");
        }

        private static TextMeshProUGUI MakeText(Transform parent, string name, TMP_FontAsset font, int size, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = pos;
            rect.sizeDelta = box;
            var text = go.GetComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Button MakeButton(Transform parent, string name, TMP_FontAsset font, string label, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(160, 56);
            go.GetComponent<Image>().color = new Color(0.95f, 0.85f, 0.6f);
            var text = MakeText(go.transform, "Label", font, 22, Vector2.zero, rect.sizeDelta);
            text.text = label;
            text.color = new Color(0.25f, 0.15f, 0.05f);
            return go.GetComponent<Button>();
        }

        private static void Set(SerializedObject so, string field, Object value)
        {
            so.FindProperty(field).objectReferenceValue = value;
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
