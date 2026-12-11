using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Farm.Data;
using Farm.Data.Sheets;
using Farm.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Farm.Editor
{
    /// <summary>
    /// 구글 시트에서 받은 CSV 4개(Ingredient · Recipe · CustomerNPC · DayData)로 레스토랑 데이터 에셋을 만들거나 갱신한다.
    ///
    /// 1. 4개 시트를 모두 먼저 검사한다. 오류가 하나라도 있으면 에셋을 하나도 바꾸지 않는다.
    /// 2. 같은 id의 에셋이 프로젝트에 있으면 그 에셋을 갱신한다 (GUID 유지 → 씬 연결 유지, 아이콘·초상화 유지).
    ///    없으면 Data/Imported 아래에 새로 만든다.
    /// 3. 스케줄은 라우터가 기본으로 읽는 Resources/Restaurant/DaySchedule.asset에 쓴다.
    /// 4. 열린 씬에 RestaurantScreenRouter가 있으면 요리·손님 목록을 시트 순서로 바꾸고 스케줄을 연결한다.
    /// 시트에서 지운 행의 에셋은 지우지 않고 경고만 한다.
    /// </summary>
    public static class DataSheetImporter
    {
        public const string SheetFolder = "Assets/_Project/Restaurant/Data/Sheets";
        public const string ImportRoot = "Assets/_Project/Restaurant/Data/Imported";

        [MenuItem("Tools/Farm/구글 시트 데이터 가져오기 (CSV)")]
        public static void Import()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("시트 가져오기", "플레이 중에는 가져올 수 없어요. 플레이를 멈춘 뒤 다시 눌러 주세요.", "확인");
                return;
            }

            var set = ReadSheets(out var files);
            foreach (var issue in set.Issues)
            {
                if (issue.Level == IssueLevel.Error) Debug.LogError($"[시트] {issue}");
                else Debug.LogWarning($"[시트] {issue}");
            }

            if (set.HasErrors)
            {
                var errors = set.Errors.ToList();
                var shown = string.Join("\n", errors.Take(12).Select(e => "• " + e));
                if (errors.Count > 12) shown += $"\n… 외 {errors.Count - 12}개 (콘솔에서 전체 보기)";
                EditorUtility.DisplayDialog("시트 가져오기 - 오류",
                    $"오류가 {errors.Count}개 있어서 아무것도 바꾸지 않았어요.\n\n{shown}", "확인");
                return;
            }

            var result = Apply(set);
            foreach (var w in result.Warnings) Debug.LogWarning($"[시트] {w}");

            int warnCount = set.Warnings.Count() + result.Warnings.Count;
            var summary = new StringBuilder();
            summary.AppendLine($"재료 {set.Ingredients.Count}개 (새로 {result.NewIngredients})");
            summary.AppendLine($"요리 {set.Recipes.Count}개 (새로 {result.NewRecipes})");
            summary.AppendLine($"손님 {set.Customers.Count}명 (새로 {result.NewCustomers})");
            summary.AppendLine($"일차 {set.Days.Count}개 → {TestDataGenerator.SchedulePath}");
            summary.AppendLine(result.RouterUpdated
                ? "\n열린 씬의 라우터 목록을 바꿨어요. 씬을 저장해 주세요."
                : "\n열린 씬에 레스토랑 라우터가 없어서 목록은 그대로예요 (스케줄은 라우터가 자동으로 읽어요).");
            if (warnCount > 0) summary.AppendLine($"\n경고 {warnCount}개는 콘솔에서 확인해 주세요.");
            summary.AppendLine($"\n읽은 파일: {string.Join(", ", files.Select(Path.GetFileName))}");
            Debug.Log($"[시트] 가져오기 완료\n{summary}");
            EditorUtility.DisplayDialog("시트 가져오기 완료", summary.ToString(), "확인");
        }

        // ---------- 읽기 ----------

        /// <summary>
        /// Sheets 폴더에서 시트별 CSV를 찾는다. 파일 이름이 시트 이름이거나 "… - 시트이름.csv"(구글 시트 다운로드 이름)면 된다.
        /// </summary>
        private static DataSheetSet ReadSheets(out List<string> files)
        {
            files = new List<string>();
            var texts = new Dictionary<string, string>();
            var readErrors = new List<SheetIssue>();
            var all = Directory.Exists(SheetFolder)
                ? Directory.GetFiles(SheetFolder, "*.csv").Select(p => p.Replace('\\', '/')).ToList()
                : new List<string>();

            foreach (var sheet in SheetNames.All)
            {
                var matches = all.Where(p =>
                {
                    var name = Path.GetFileNameWithoutExtension(p).Trim();
                    return name.Equals(sheet, System.StringComparison.OrdinalIgnoreCase)
                           || name.EndsWith("- " + sheet, System.StringComparison.OrdinalIgnoreCase);
                }).ToList();

                if (matches.Count == 0)
                {
                    readErrors.Add(new SheetIssue(IssueLevel.Error, sheet, 0, null,
                        $"{SheetFolder}에 '{sheet}.csv' 파일이 없어요. 구글 시트에서 '{sheet}' 시트를 CSV로 받아 넣어 주세요."));
                    continue;
                }
                if (matches.Count > 1)
                {
                    readErrors.Add(new SheetIssue(IssueLevel.Error, sheet, 0, null,
                        $"'{sheet}' 시트 파일이 여러 개예요: {string.Join(", ", matches.Select(Path.GetFileName))}. 하나만 남겨 주세요."));
                    continue;
                }

                var path = matches[0];
                if (!CsvReader.TryDecodeUtf8(File.ReadAllBytes(path), out var text))
                {
                    readErrors.Add(new SheetIssue(IssueLevel.Error, sheet, 0, null,
                        $"{Path.GetFileName(path)}이(가) UTF-8이 아니라서 한글이 깨져요. 구글 시트 '파일 → 다운로드 → CSV'로 받은 파일을 그대로 넣거나, 엑셀이면 'CSV UTF-8'로 저장해 주세요."));
                    continue;
                }
                texts[sheet] = text;
                files.Add(path);
            }

            var set = DataSheetParser.Parse(texts);
            // 파일을 못 읽은 시트는 위의 이유만 보여 준다 (파서의 '파일이 없어요'는 뺀다).
            var failed = new HashSet<string>(readErrors.Select(e => e.Sheet));
            set.Issues.RemoveAll(i => i.Line == 0 && i.Column == null && failed.Contains(i.Sheet) && i.Level == IssueLevel.Error);
            set.Issues.InsertRange(0, readErrors);
            return set;
        }

        // ---------- 에셋에 쓰기 ----------

        private class ApplyResult
        {
            public int NewIngredients, NewRecipes, NewCustomers;
            public bool RouterUpdated;
            public List<string> Warnings = new List<string>();
        }

        private static ApplyResult Apply(DataSheetSet set)
        {
            var result = new ApplyResult();
            var ingredients = Index<IngredientData>(a => a.Id, result);
            var recipes = Index<RecipeData>(a => a.Id, result);
            var customers = Index<CustomerData>(a => a.Id, result);

            // 1) 재료
            var ingById = new Dictionary<string, IngredientData>();
            foreach (var row in set.Ingredients)
            {
                var asset = GetOrCreate(ingredients, row.Id, "Ingredients", "Ingredient_", ref result.NewIngredients);
                asset.EditorSetup(row.Id, row.Name, row.Element);
                asset.EditorSetInventoryItemId(row.InventoryItemId);
                EditorUtility.SetDirty(asset);
                ingById[row.Id] = asset;
            }

            // 2) 요리
            var recById = new Dictionary<string, RecipeData>();
            var recipeList = new List<RecipeData>();
            foreach (var row in set.Recipes)
            {
                var asset = GetOrCreate(recipes, row.Id, "Recipes", "Recipe_", ref result.NewRecipes);
                var amounts = row.Ingredients.Select(p => new IngredientAmount(ingById[p.Key], p.Value)).ToArray();
                asset.EditorSetup(row.Id, row.Name, row.Tags, row.Price, amounts);
                EditorUtility.SetDirty(asset);
                recById[row.Id] = asset;
                recipeList.Add(asset);
            }

            // 3) 손님
            var cusById = new Dictionary<string, CustomerData>();
            var customerList = new List<CustomerData>();
            foreach (var row in set.Customers)
            {
                var asset = GetOrCreate(customers, row.Id, "Customers", "Customer_", ref result.NewCustomers);
                asset.EditorSetup(row.Id, row.Name, row.Species, row.OrderType,
                    row.Wanted.Length > 0 ? ingById[row.Wanted] : null, row.WantedTags, row.OrderLine,
                    row.Likes.Select(id => ingById[id]).ToArray(),
                    row.Dislikes.Select(id => ingById[id]).ToArray(),
                    row.DislikedRecipes.Select(id => recById[id]).ToArray());
                EditorUtility.SetDirty(asset);
                cusById[row.Id] = asset;
                customerList.Add(asset);
            }

            // 4) 스케줄
            TestDataGenerator.EnsureFolder(TestDataGenerator.ScheduleFolder);
            var schedule = AssetDatabase.LoadAssetAtPath<DayScheduleData>(TestDataGenerator.SchedulePath);
            if (schedule == null)
            {
                schedule = ScriptableObject.CreateInstance<DayScheduleData>();
                AssetDatabase.CreateAsset(schedule, TestDataGenerator.SchedulePath);
            }
            schedule.EditorSetDays(set.Days.Select(d => new DayScheduleData.DayEntry
            {
                day = d.Day,
                businessSec = d.BusinessSec,
                customerCount = d.CustomerCount,
                npcOrder = d.NpcOrder.Distinct().Select(id => cusById[id]).ToList(),
                orderTypePool = new List<OrderType>(d.OrderTypePool)
            }).ToList());
            EditorUtility.SetDirty(schedule);

            // 시트에 없는 에셋은 남겨 둔다.
            NotInSheet(ingredients, ingById.Keys, "재료", result);
            NotInSheet(recipes, recById.Keys, "요리", result);
            NotInSheet(customers, cusById.Keys, "손님", result);

            AssetDatabase.SaveAssets();
            result.RouterUpdated = UpdateOpenSceneRouter(recipeList, customerList, schedule);
            return result;
        }

        private static Dictionary<string, T> Index<T>(System.Func<T, string> id, ApplyResult result) where T : ScriptableObject
        {
            var map = new Dictionary<string, T>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset == null || string.IsNullOrEmpty(id(asset))) continue;
                if (map.TryGetValue(id(asset), out var first))
                {
                    result.Warnings.Add($"id '{id(asset)}' 에셋이 두 개예요: {AssetDatabase.GetAssetPath(first)}, {path}. 앞의 것만 갱신해요.");
                    continue;
                }
                map[id(asset)] = asset;
            }
            return map;
        }

        private static T GetOrCreate<T>(Dictionary<string, T> existing, string id, string folder, string prefix, ref int created)
            where T : ScriptableObject
        {
            if (existing.TryGetValue(id, out var asset)) return asset;
            var dir = $"{ImportRoot}/{folder}";
            TestDataGenerator.EnsureFolder(dir);
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath($"{dir}/{prefix}{SafeFileName(id)}.asset"));
            existing[id] = asset;
            created++;
            return asset;
        }

        private static string SafeFileName(string id)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) id = id.Replace(c, '_');
            return id;
        }

        private static void NotInSheet<T>(Dictionary<string, T> all, IEnumerable<string> inSheet, string what, ApplyResult result)
            where T : ScriptableObject
        {
            var keep = new HashSet<string>(inSheet);
            foreach (var pair in all)
            {
                if (keep.Contains(pair.Key)) continue;
                result.Warnings.Add($"시트에 없는 {what} '{pair.Key}' 에셋은 지우지 않고 남겨 뒀어요: {AssetDatabase.GetAssetPath(pair.Value)}");
            }
        }

        private static bool UpdateOpenSceneRouter(List<RecipeData> recipes, List<CustomerData> customers, DayScheduleData schedule)
        {
            var router = Object.FindObjectOfType<RestaurantScreenRouter>();
            if (router == null) return false;
            var so = new SerializedObject(router);
            SetList(so.FindProperty("recipes"), recipes);
            SetList(so.FindProperty("customers"), customers);
            var scheduleProp = so.FindProperty("daySchedule");
            if (scheduleProp != null) scheduleProp.objectReferenceValue = schedule;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(router.gameObject.scene);
            return true;
        }

        private static void SetList<T>(SerializedProperty prop, List<T> items) where T : Object
        {
            if (prop == null || !prop.isArray) return;
            prop.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }
}
