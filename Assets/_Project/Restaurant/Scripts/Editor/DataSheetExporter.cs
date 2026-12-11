using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Farm.Data;
using Farm.Data.Sheets;
using Farm.UI;
using UnityEditor;
using UnityEngine;

namespace Farm.Editor
{
    /// <summary>
    /// 지금 프로젝트의 레스토랑 데이터를 시트 4개(CSV)로 내보낸다. 구글 시트에 올릴 첫 시트를 만들 때 쓴다.
    /// 요리·손님 순서는 열린 씬 라우터의 목록을 먼저 따르고, 나머지 에셋은 그 뒤에 붙인다.
    /// 파일은 UTF-8(BOM 포함)로 쓴다 → 구글 시트·엑셀 모두 한글이 그대로 보인다.
    /// </summary>
    public static class DataSheetExporter
    {
        [MenuItem("Tools/Farm/현재 데이터를 CSV로 내보내기 (구글 시트용)")]
        public static void Export()
        {
            var router = Object.FindObjectOfType<RestaurantScreenRouter>();
            var routerSo = router != null ? new SerializedObject(router) : null;

            var recipes = Ordered(ReadList<RecipeData>(routerSo, "recipes"), All<RecipeData>(), r => r.Id);
            var customers = Ordered(ReadList<CustomerData>(routerSo, "customers"), All<CustomerData>(), c => c.Id);

            // 재료: 요리에 나오는 순서 → 나머지
            var used = new List<IngredientData>();
            foreach (var r in recipes)
                foreach (var a in r.Ingredients)
                    if (a.Ingredient != null && !used.Contains(a.Ingredient)) used.Add(a.Ingredient);
            var ingredients = Ordered(used, All<IngredientData>(), i => i.Id);

            var schedule = routerSo?.FindProperty("daySchedule")?.objectReferenceValue as DayScheduleData;
            if (schedule == null) schedule = AssetDatabase.LoadAssetAtPath<DayScheduleData>(TestDataGenerator.SchedulePath);

            var texts = new Dictionary<string, string>
            {
                { SheetNames.Ingredient, DataSheetWriter.Ingredients(ingredients.Select(i => new IngredientRow
                    { Id = i.Id, Name = i.DisplayName, Element = i.Element, InventoryItemId = i.EditorRawInventoryItemId })) },
                { SheetNames.Recipe, DataSheetWriter.Recipes(recipes.Select(r => new RecipeRow
                    {
                        Id = r.Id, Name = r.DisplayName, Price = r.Price, Tags = r.Tags,
                        Ingredients = r.Ingredients.Where(a => a.Ingredient != null)
                            .Select(a => new KeyValuePair<string, int>(a.Ingredient.Id, a.Count)).ToList()
                    })) },
                { SheetNames.Customer, DataSheetWriter.Customers(customers.Select(c => new CustomerRow
                    {
                        Id = c.Id, Name = c.DisplayName, Species = c.Species, OrderType = c.OrderType,
                        Likes = Ids(c.LikedIngredients), Dislikes = Ids(c.DislikedIngredients),
                        Wanted = c.WantedIngredient != null ? c.WantedIngredient.Id : string.Empty,
                        WantedTags = c.WantedTags, OrderLine = c.OrderLine ?? string.Empty,
                        DislikedRecipes = c.DislikedRecipes.Where(r => r != null).Select(r => r.Id).ToList()
                    })) },
                { SheetNames.Day, DataSheetWriter.Days(schedule != null
                    ? schedule.Days.Select(d => new DayRow
                    {
                        Day = d.day, BusinessSec = d.businessSec, CustomerCount = d.customerCount,
                        NpcOrder = d.npcOrder.Where(c => c != null).Select(c => c.Id).ToList(),
                        OrderTypePool = new List<OrderType>(d.orderTypePool)
                    })
                    : Enumerable.Empty<DayRow>()) },
            };

            var folder = DataSheetImporter.SheetFolder;
            var existing = SheetNames.All.Select(s => $"{folder}/{s}.csv").Where(File.Exists).ToList();
            if (existing.Count > 0 && !EditorUtility.DisplayDialog("CSV 내보내기",
                    $"이미 있는 파일을 덮어써요:\n{string.Join("\n", existing.Select(Path.GetFileName))}", "덮어쓰기", "취소"))
                return;

            TestDataGenerator.EnsureFolder(folder);
            var utf8Bom = new UTF8Encoding(true);
            foreach (var pair in texts) File.WriteAllText($"{folder}/{pair.Key}.csv", pair.Value, utf8Bom);
            AssetDatabase.Refresh();

            var msg = $"재료 {ingredients.Count} · 요리 {recipes.Count} · 손님 {customers.Count} · 일차 {(schedule != null ? schedule.Days.Count : 0)}\n" +
                      $"→ {folder}/ (Ingredient · Recipe · CustomerNPC · DayData .csv)\n\n" +
                      "구글 시트에 올리기: 파일 → 가져오기 → 업로드 → 가져오기 위치 '새 시트 삽입'.\n" +
                      "시트 이름은 Ingredient · Recipe · CustomerNPC · DayData로 맞춰 주세요.\n" +
                      "고친 뒤 시트마다 파일 → 다운로드 → CSV로 받아 같은 폴더에 넣고 '구글 시트 데이터 가져오기'를 눌러요.";
            Debug.Log($"[시트] CSV 내보내기 완료\n{msg}");
            EditorUtility.DisplayDialog("CSV 내보내기 완료", msg, "확인");
            if (!string.IsNullOrEmpty(folder)) EditorUtility.RevealInFinder($"{folder}/{SheetNames.Ingredient}.csv");
        }

        private static List<string> Ids(IReadOnlyList<IngredientData> list) =>
            list.Where(i => i != null).Select(i => i.Id).ToList();

        private static List<T> ReadList<T>(SerializedObject so, string field) where T : Object
        {
            var list = new List<T>();
            var prop = so?.FindProperty(field);
            if (prop == null || !prop.isArray) return list;
            for (int i = 0; i < prop.arraySize; i++)
                if (prop.GetArrayElementAtIndex(i).objectReferenceValue is T t) list.Add(t);
            return list;
        }

        private static List<T> All<T>() where T : ScriptableObject =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null).ToList();

        /// <summary>first 순서 → rest 순서, id가 비었거나 겹치면 뺀다.</summary>
        private static List<T> Ordered<T>(IEnumerable<T> first, IEnumerable<T> rest, System.Func<T, string> id) where T : Object
        {
            var seen = new HashSet<string>();
            var list = new List<T>();
            foreach (var item in first.Concat(rest))
            {
                if (item == null || string.IsNullOrEmpty(id(item)) || !seen.Add(id(item))) continue;
                list.Add(item);
            }
            return list;
        }
    }
}
