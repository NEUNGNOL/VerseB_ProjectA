using System;
using System.Collections.Generic;

namespace Farm.Data.Sheets
{
    /// <summary>
    /// 시트 이름과 열 이름 (노션 데이터 아키텍처 필드 이름 기준).
    /// Required: 없으면 오류. Optional: 지금 코드가 쓰는 추가 열. Ignored: 노션에는 있지만 아직 안 쓰는 열 (받기만 하고 무시).
    /// </summary>
    public static class SheetNames
    {
        public const string Ingredient = "Ingredient";
        public const string Recipe = "Recipe";
        public const string Customer = "CustomerNPC";
        public const string Day = "DayData";

        public static readonly string[] All = { Ingredient, Recipe, Customer, Day };

        public static class IngredientCols
        {
            public const string Id = "ingredientId", Name = "name", Element = "element", InventoryItemId = "inventoryItemId";
            public static readonly string[] Required = { Id, Name };
            public static readonly string[] Optional = { Element, InventoryItemId };
            public static readonly string[] Ignored = { "source" };
            public static readonly string[] Export = { Id, Name, Element, InventoryItemId };
        }

        public static class RecipeCols
        {
            public const string Id = "recipeId", Name = "name", Ingredients = "ingredients", Price = "price", Tags = "tags";
            public static readonly string[] Required = { Id, Name, Ingredients, Price };
            public static readonly string[] Optional = { Tags };
            public static readonly string[] Ignored = { "steps", "baseCookSec", "needLevel" };
            public static readonly string[] Export = { Id, Name, Ingredients, Price, Tags };
        }

        public static class CustomerCols
        {
            public const string Id = "npcId", Name = "name", Species = "species", OrderType = "orderType",
                Likes = "likes", Dislikes = "dislikes", Wanted = "wantedIngredient", WantedTags = "wantedTags",
                OrderLine = "orderLine", DislikedRecipes = "dislikedRecipes";
            public static readonly string[] Required = { Id, Name };
            public static readonly string[] Optional = { Species, OrderType, Likes, Dislikes, Wanted, WantedTags, OrderLine, DislikedRecipes };
            public static readonly string[] Ignored = { "raceId", "patienceSec", "tipRate", "contractable" };
            public static readonly string[] Export = { Id, Name, Species, OrderType, Likes, Dislikes, Wanted, WantedTags, OrderLine, DislikedRecipes };
        }

        public static class DayCols
        {
            public const string Day = "day", BusinessSec = "businessSec", CustomerCount = "customerCount",
                NpcOrder = "npcOrder", Pool = "orderTypePool";
            public static readonly string[] Required = { Day, NpcOrder };
            public static readonly string[] Optional = { BusinessSec, CustomerCount, Pool };
            public static readonly string[] Ignored = new string[0];
            public static readonly string[] Export = { Day, BusinessSec, CustomerCount, NpcOrder, Pool };
        }
    }

    public class IngredientRow
    {
        public int Line;
        public string Id;
        public string Name;
        public Element Element;
        public string InventoryItemId = string.Empty;
    }

    public class RecipeRow
    {
        public int Line;
        public string Id;
        public string Name;
        public List<KeyValuePair<string, int>> Ingredients = new List<KeyValuePair<string, int>>();
        public int Price;
        public DishTag Tags;
    }

    public class CustomerRow
    {
        public int Line;
        public string Id;
        public string Name;
        public Species Species = Species.Human;
        public OrderType OrderType = OrderType.Ingredient;
        public List<string> Likes = new List<string>();
        public List<string> Dislikes = new List<string>();
        public string Wanted = string.Empty;
        public DishTag WantedTags;
        public string OrderLine = string.Empty;
        public List<string> DislikedRecipes = new List<string>();
    }

    public class DayRow
    {
        public int Line;
        public int Day;
        public int BusinessSec;
        public int CustomerCount;
        public List<string> NpcOrder = new List<string>();
        public List<OrderType> OrderTypePool = new List<OrderType>();
    }

    public enum IssueLevel { Error, Warning }

    /// <summary>검사 결과 한 줄. 예: "Recipe 5줄 ingredients: 'potatoo' 재료가 Ingredient 시트에 없어요."</summary>
    public class SheetIssue
    {
        public IssueLevel Level { get; }
        public string Sheet { get; }
        public int Line { get; }
        public string Column { get; }
        public string Message { get; }

        public SheetIssue(IssueLevel level, string sheet, int line, string column, string message)
        {
            Level = level;
            Sheet = sheet;
            Line = line;
            Column = column;
            Message = message;
        }

        public override string ToString()
        {
            var where = Sheet ?? string.Empty;
            if (Line > 0) where += $" {Line}줄";
            if (!string.IsNullOrEmpty(Column)) where += $" {Column}";
            return string.IsNullOrEmpty(where) ? Message : $"{where}: {Message}";
        }
    }

    /// <summary>시트 4개를 읽고 검사한 결과.</summary>
    public class DataSheetSet
    {
        public List<IngredientRow> Ingredients = new List<IngredientRow>();
        public List<RecipeRow> Recipes = new List<RecipeRow>();
        public List<CustomerRow> Customers = new List<CustomerRow>();
        public List<DayRow> Days = new List<DayRow>();
        public List<SheetIssue> Issues = new List<SheetIssue>();

        public bool HasErrors => Issues.Exists(i => i.Level == IssueLevel.Error);
        public IEnumerable<SheetIssue> Errors => Issues.FindAll(i => i.Level == IssueLevel.Error);
        public IEnumerable<SheetIssue> Warnings => Issues.FindAll(i => i.Level == IssueLevel.Warning);

        public void Error(string sheet, int line, string column, string message) =>
            Issues.Add(new SheetIssue(IssueLevel.Error, sheet, line, column, message));

        public void Warn(string sheet, int line, string column, string message) =>
            Issues.Add(new SheetIssue(IssueLevel.Warning, sheet, line, column, message));
    }

    /// <summary>셀 값 ↔ enum. 영어 이름(대소문자 무시)과 한글 이름을 모두 받는다.</summary>
    public static class SheetValues
    {
        public const char ListSeparator = ';';
        public const char AmountSeparator = ':';

        private static readonly Dictionary<string, Element> Elements = Map(new Dictionary<string, Element>
        {
            { "none", Element.None }, { "없음", Element.None },
            { "fire", Element.Fire }, { "불", Element.Fire },
            { "water", Element.Water }, { "물", Element.Water },
            { "earth", Element.Earth }, { "대지", Element.Earth }, { "땅", Element.Earth },
            { "wind", Element.Wind }, { "바람", Element.Wind },
            { "light", Element.Light }, { "빛", Element.Light },
        });

        private static readonly Dictionary<string, Species> SpeciesNames = Map(new Dictionary<string, Species>
        {
            { "human", Species.Human }, { "사람", Species.Human }, { "인간", Species.Human },
            { "pet", Species.Pet }, { "펫", Species.Pet },
        });

        private static readonly Dictionary<string, OrderType> OrderTypes = Map(new Dictionary<string, OrderType>
        {
            { "ingredient", OrderType.Ingredient }, { "재료형", OrderType.Ingredient }, { "재료", OrderType.Ingredient },
            { "picture", OrderType.Picture }, { "그림형", OrderType.Picture }, { "그림", OrderType.Picture },
            { "feeling", OrderType.Feeling }, { "느낌형", OrderType.Feeling }, { "느낌", OrderType.Feeling },
            { "rumor", OrderType.Rumor }, { "소문형", OrderType.Rumor }, { "소문", OrderType.Rumor },
            { "name", OrderType.Name }, { "이름형", OrderType.Name }, { "이름", OrderType.Name },
        });

        private static readonly Dictionary<string, DishTag> Tags = Map(new Dictionary<string, DishTag>
        {
            { "none", DishTag.None }, { "없음", DishTag.None },
            { "cooked", DishTag.Cooked }, { "익힘", DishTag.Cooked }, { "익힌", DishTag.Cooked },
            { "warm", DishTag.Warm }, { "따뜻함", DishTag.Warm }, { "따뜻한", DishTag.Warm },
            { "red", DishTag.Red }, { "빨강", DishTag.Red }, { "빨간", DishTag.Red },
            { "soup", DishTag.Soup }, { "국물", DishTag.Soup }, { "수프", DishTag.Soup },
            { "grilled", DishTag.Grilled }, { "구이", DishTag.Grilled }, { "구운", DishTag.Grilled },
        });

        private static Dictionary<string, T> Map<T>(Dictionary<string, T> d) =>
            new Dictionary<string, T>(d, StringComparer.OrdinalIgnoreCase);

        public static bool TryElement(string s, out Element v) => Elements.TryGetValue(s.Trim(), out v);
        public static bool TrySpecies(string s, out Species v) => SpeciesNames.TryGetValue(s.Trim(), out v);
        public static bool TryOrderType(string s, out OrderType v) => OrderTypes.TryGetValue(s.Trim(), out v);
        public static bool TryTag(string s, out DishTag v) => Tags.TryGetValue(s.Trim(), out v);

        public static string Allowed<T>() => string.Join(", ", Enum.GetNames(typeof(T)));

        /// <summary>"a; b;;c" → [a, b, c]</summary>
        public static List<string> SplitList(string cell)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(cell)) return list;
            foreach (var part in cell.Split(ListSeparator))
            {
                var t = part.Trim();
                if (t.Length > 0) list.Add(t);
            }
            return list;
        }

        public static string JoinList(IEnumerable<string> items) => string.Join(ListSeparator.ToString(), items);

        /// <summary>DishTag → "Warm;Red" (None이면 빈칸)</summary>
        public static string TagsToCell(DishTag tags)
        {
            var parts = new List<string>();
            foreach (DishTag t in Enum.GetValues(typeof(DishTag)))
            {
                if (t != DishTag.None && (tags & t) == t) parts.Add(t.ToString());
            }
            return JoinList(parts);
        }
    }
}
