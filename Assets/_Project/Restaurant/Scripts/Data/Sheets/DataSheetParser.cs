using System;
using System.Collections.Generic;

namespace Farm.Data.Sheets
{
    /// <summary>
    /// 시트 4개(Ingredient · Recipe · CustomerNPC · DayData)의 CSV를 읽고 검사한다. Unity 없이 돈다.
    /// - 첫 줄(빈 줄·# 줄 제외)은 열 이름. 열 순서는 자유.
    /// - '#'으로 시작하는 줄과 빈 줄은 건너뛴다 (설명 줄로 쓸 수 있음).
    /// - 오류가 하나라도 있으면 가져오기를 하지 않는다 (DataSheetSet.HasErrors). 경고는 알리기만 한다.
    /// </summary>
    public static class DataSheetParser
    {
        public static DataSheetSet Parse(IReadOnlyDictionary<string, string> sheetTexts)
        {
            var set = new DataSheetSet();
            var tables = new Dictionary<string, Table>();
            foreach (var sheet in SheetNames.All)
            {
                if (sheetTexts == null || !sheetTexts.TryGetValue(sheet, out var text) || text == null)
                {
                    set.Error(sheet, 0, null, $"'{sheet}' 시트(CSV) 파일이 없어요.");
                    continue;
                }
                tables[sheet] = Table.Read(sheet, text, set);
            }

            if (tables.TryGetValue(SheetNames.Ingredient, out var t1)) ReadIngredients(t1, set);
            if (tables.TryGetValue(SheetNames.Recipe, out var t2)) ReadRecipes(t2, set);
            if (tables.TryGetValue(SheetNames.Customer, out var t3)) ReadCustomers(t3, set);
            if (tables.TryGetValue(SheetNames.Day, out var t4)) ReadDays(t4, set);

            // 다른 시트를 가리키는 값은 시트가 다 있을 때만 검사한다 (없는 시트 오류가 이미 있음).
            if (tables.Count == SheetNames.All.Length) CheckReferences(set);
            return set;
        }

        // ---------- 표 ----------

        private class Table
        {
            public string Sheet;
            public Dictionary<string, int> Columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            public List<CsvReader.Row> Rows = new List<CsvReader.Row>();
            public bool Ok;

            public static Table Read(string sheet, string text, DataSheetSet set)
            {
                var table = new Table { Sheet = sheet };
                var rows = CsvReader.Parse(text, out var csvError);
                if (csvError != null) set.Error(sheet, 0, null, csvError);

                bool headerFound = false;
                foreach (var row in rows)
                {
                    if (IsSkipped(row)) continue;
                    if (!headerFound)
                    {
                        headerFound = true;
                        for (int i = 0; i < row.Cells.Count; i++)
                        {
                            var name = row.Cells[i].Trim();
                            if (name.Length == 0) continue;
                            if (table.Columns.ContainsKey(name))
                                set.Error(sheet, row.Line, name, "같은 이름의 열이 두 번 있어요.");
                            else
                                table.Columns[name] = i;
                        }
                        continue;
                    }
                    table.Rows.Add(row);
                }
                if (!headerFound) set.Error(sheet, 0, null, "열 이름 줄(첫 줄)이 없어요.");
                table.Ok = headerFound;
                return table;
            }

            private static bool IsSkipped(CsvReader.Row row)
            {
                bool allEmpty = true;
                foreach (var c in row.Cells) if (!string.IsNullOrWhiteSpace(c)) { allEmpty = false; break; }
                if (allEmpty) return true;
                return row.Cells.Count > 0 && row.Cells[0].TrimStart().StartsWith("#");
            }

            public bool CheckColumns(string[] required, string[] optional, string[] ignored, DataSheetSet set)
            {
                if (!Ok) return false;
                bool ok = true;
                foreach (var col in required)
                {
                    if (!Columns.ContainsKey(col))
                    {
                        set.Error(Sheet, 0, col, $"꼭 필요한 열 '{col}'이 없어요.");
                        ok = false;
                    }
                }
                var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                known.UnionWith(required);
                known.UnionWith(optional);
                known.UnionWith(ignored);
                foreach (var col in Columns.Keys)
                {
                    if (!known.Contains(col))
                        set.Warn(Sheet, 0, col, $"모르는 열이라 무시해요. (쓸 수 있는 열: {string.Join(", ", required)}, {string.Join(", ", optional)})");
                }
                return ok;
            }

            public string Get(CsvReader.Row row, string column)
            {
                if (!Columns.TryGetValue(column, out var i) || i >= row.Cells.Count) return string.Empty;
                return row.Cells[i].Trim();
            }
        }

        // ---------- 시트별 ----------

        private static void ReadIngredients(Table t, DataSheetSet set)
        {
            if (!t.CheckColumns(SheetNames.IngredientCols.Required, SheetNames.IngredientCols.Optional,
                    SheetNames.IngredientCols.Ignored, set)) return;
            var ids = new HashSet<string>();
            foreach (var row in t.Rows)
            {
                var r = new IngredientRow { Line = row.Line };
                r.Id = RequireId(t, row, SheetNames.IngredientCols.Id, ids, set);
                r.Name = RequireText(t, row, SheetNames.IngredientCols.Name, set);
                var element = t.Get(row, SheetNames.IngredientCols.Element);
                if (element.Length > 0)
                {
                    if (SheetValues.TryElement(element, out var e)) r.Element = e;
                    else set.Error(t.Sheet, row.Line, SheetNames.IngredientCols.Element,
                        $"'{element}'은(는) 없는 속성이에요. ({SheetValues.Allowed<Element>()} 또는 불·물·대지·바람·빛)");
                }
                r.InventoryItemId = t.Get(row, SheetNames.IngredientCols.InventoryItemId);
                set.Ingredients.Add(r);
            }
        }

        private static void ReadRecipes(Table t, DataSheetSet set)
        {
            if (!t.CheckColumns(SheetNames.RecipeCols.Required, SheetNames.RecipeCols.Optional,
                    SheetNames.RecipeCols.Ignored, set)) return;
            var ids = new HashSet<string>();
            foreach (var row in t.Rows)
            {
                var r = new RecipeRow { Line = row.Line };
                r.Id = RequireId(t, row, SheetNames.RecipeCols.Id, ids, set);
                r.Name = RequireText(t, row, SheetNames.RecipeCols.Name, set);
                r.Price = ReadInt(t, row, SheetNames.RecipeCols.Price, 0, true, set);
                r.Tags = ReadTags(t, row, SheetNames.RecipeCols.Tags, set);

                var cell = t.Get(row, SheetNames.RecipeCols.Ingredients);
                var seen = new HashSet<string>();
                foreach (var part in SheetValues.SplitList(cell))
                {
                    var bits = part.Split(SheetValues.AmountSeparator);
                    var id = bits[0].Trim();
                    int count = 1;
                    if (bits.Length > 2 || id.Length == 0 ||
                        (bits.Length == 2 && (!int.TryParse(bits[1].Trim(), out count) || count < 1)))
                    {
                        set.Error(t.Sheet, row.Line, SheetNames.RecipeCols.Ingredients,
                            $"'{part}'을(를) 읽을 수 없어요. '재료id:개수' 형식이고 개수는 1 이상이에요. 예: potato:2;tomato:1");
                        continue;
                    }
                    if (!seen.Add(id))
                    {
                        set.Error(t.Sheet, row.Line, SheetNames.RecipeCols.Ingredients, $"'{id}'이(가) 두 번 적혀 있어요. 개수로 합쳐 주세요.");
                        continue;
                    }
                    r.Ingredients.Add(new KeyValuePair<string, int>(id, count));
                }
                if (r.Ingredients.Count == 0 && cell.Length == 0)
                    set.Error(t.Sheet, row.Line, SheetNames.RecipeCols.Ingredients, "재료가 비어 있어요.");
                set.Recipes.Add(r);
            }
        }

        private static void ReadCustomers(Table t, DataSheetSet set)
        {
            if (!t.CheckColumns(SheetNames.CustomerCols.Required, SheetNames.CustomerCols.Optional,
                    SheetNames.CustomerCols.Ignored, set)) return;
            var ids = new HashSet<string>();
            foreach (var row in t.Rows)
            {
                var r = new CustomerRow { Line = row.Line };
                r.Id = RequireId(t, row, SheetNames.CustomerCols.Id, ids, set);
                r.Name = RequireText(t, row, SheetNames.CustomerCols.Name, set);

                var species = t.Get(row, SheetNames.CustomerCols.Species);
                if (species.Length > 0)
                {
                    if (SheetValues.TrySpecies(species, out var s)) r.Species = s;
                    else set.Error(t.Sheet, row.Line, SheetNames.CustomerCols.Species, $"'{species}'은(는) 없는 종류예요. (Human·Pet 또는 사람·펫)");
                }
                var type = t.Get(row, SheetNames.CustomerCols.OrderType);
                if (type.Length > 0)
                {
                    if (SheetValues.TryOrderType(type, out var o)) r.OrderType = o;
                    else set.Error(t.Sheet, row.Line, SheetNames.CustomerCols.OrderType,
                        $"'{type}'은(는) 없는 주문 유형이에요. ({SheetValues.Allowed<OrderType>()} 또는 재료형·그림형·느낌형·소문형·이름형)");
                }
                r.Likes = SheetValues.SplitList(t.Get(row, SheetNames.CustomerCols.Likes));
                r.Dislikes = SheetValues.SplitList(t.Get(row, SheetNames.CustomerCols.Dislikes));
                r.Wanted = t.Get(row, SheetNames.CustomerCols.Wanted);
                r.WantedTags = ReadTags(t, row, SheetNames.CustomerCols.WantedTags, set);
                r.OrderLine = t.Get(row, SheetNames.CustomerCols.OrderLine);
                r.DislikedRecipes = SheetValues.SplitList(t.Get(row, SheetNames.CustomerCols.DislikedRecipes));

                if (r.Species == Species.Pet && r.OrderType != OrderType.Picture)
                    set.Warn(t.Sheet, row.Line, SheetNames.CustomerCols.OrderType, "펫 손님은 그림형으로만 주문해요. 이 값은 쓰이지 않아요.");
                if (r.Species == Species.Human && r.OrderType == OrderType.Picture)
                    set.Warn(t.Sheet, row.Line, SheetNames.CustomerCols.OrderType, "그림형은 펫 손님 전용이라 사람 손님은 재료형으로 주문해요.");
                if (r.Wanted.Length > 0 && r.Dislikes.Contains(r.Wanted))
                    set.Warn(t.Sheet, row.Line, SheetNames.CustomerCols.Wanted, $"'{r.Wanted}'을(를) 원하면서 싫어해요.");
                foreach (var like in r.Likes)
                {
                    if (r.Dislikes.Contains(like))
                        set.Warn(t.Sheet, row.Line, SheetNames.CustomerCols.Likes, $"'{like}'이(가) 좋아하는 재료와 싫어하는 재료에 모두 있어요.");
                }
                set.Customers.Add(r);
            }
        }

        private static void ReadDays(Table t, DataSheetSet set)
        {
            if (!t.CheckColumns(SheetNames.DayCols.Required, SheetNames.DayCols.Optional,
                    SheetNames.DayCols.Ignored, set)) return;
            var days = new HashSet<int>();
            foreach (var row in t.Rows)
            {
                var r = new DayRow { Line = row.Line };
                r.Day = ReadInt(t, row, SheetNames.DayCols.Day, 1, true, set);
                if (r.Day >= 1 && !days.Add(r.Day))
                    set.Error(t.Sheet, row.Line, SheetNames.DayCols.Day, $"{r.Day}일차가 두 번 있어요.");
                r.BusinessSec = ReadInt(t, row, SheetNames.DayCols.BusinessSec, 0, false, set);
                r.CustomerCount = ReadInt(t, row, SheetNames.DayCols.CustomerCount, 0, false, set);
                r.NpcOrder = SheetValues.SplitList(t.Get(row, SheetNames.DayCols.NpcOrder));
                if (r.NpcOrder.Count == 0)
                    set.Error(t.Sheet, row.Line, SheetNames.DayCols.NpcOrder, "후보 손님이 비어 있어요.");
                var dup = new HashSet<string>();
                foreach (var id in r.NpcOrder)
                {
                    if (!dup.Add(id)) set.Warn(t.Sheet, row.Line, SheetNames.DayCols.NpcOrder, $"'{id}'이(가) 두 번 있어요. 한 번만 와요.");
                }
                if (r.CustomerCount > dup.Count && dup.Count > 0)
                    set.Warn(t.Sheet, row.Line, SheetNames.DayCols.CustomerCount,
                        $"손님 수({r.CustomerCount})가 후보({dup.Count}명)보다 많아요. 후보 수까지만 와요.");

                var pool = t.Get(row, SheetNames.DayCols.Pool);
                foreach (var part in SheetValues.SplitList(pool))
                {
                    if (!SheetValues.TryOrderType(part, out var o))
                        set.Error(t.Sheet, row.Line, SheetNames.DayCols.Pool,
                            $"'{part}'은(는) 없는 주문 유형이에요. ({SheetValues.Allowed<OrderType>()} 또는 재료형·그림형·느낌형·소문형·이름형)");
                    else if (!r.OrderTypePool.Contains(o)) r.OrderTypePool.Add(o);
                }
                if (pool.Length == 0)
                {
                    r.OrderTypePool.Add(OrderType.Ingredient);
                    r.OrderTypePool.Add(OrderType.Picture);
                    set.Warn(t.Sheet, row.Line, SheetNames.DayCols.Pool, "비어 있어서 기본값(Ingredient;Picture)을 써요.");
                }
                set.Days.Add(r);
            }
            set.Days.Sort((a, b) => a.Day.CompareTo(b.Day));
        }

        // ---------- 시트 사이 참조 ----------

        private static void CheckReferences(DataSheetSet set)
        {
            var ingredients = new HashSet<string>();
            foreach (var i in set.Ingredients) if (!string.IsNullOrEmpty(i.Id)) ingredients.Add(i.Id);
            var recipes = new HashSet<string>();
            foreach (var r in set.Recipes) if (!string.IsNullOrEmpty(r.Id)) recipes.Add(r.Id);
            var customers = new HashSet<string>();
            foreach (var c in set.Customers) if (!string.IsNullOrEmpty(c.Id)) customers.Add(c.Id);

            void Need(HashSet<string> known, string id, string targetSheet, string sheet, int line, string col, string what)
            {
                if (!known.Contains(id)) set.Error(sheet, line, col, $"'{id}' {what}이(가) {targetSheet} 시트에 없어요.");
            }

            var combos = new Dictionary<string, RecipeRow>();
            foreach (var r in set.Recipes)
            {
                foreach (var pair in r.Ingredients)
                    Need(ingredients, pair.Key, SheetNames.Ingredient, SheetNames.Recipe, r.Line, SheetNames.RecipeCols.Ingredients, "재료");

                var parts = new List<string>();
                foreach (var pair in r.Ingredients) parts.Add($"{pair.Key}:{pair.Value}");
                parts.Sort(StringComparer.Ordinal);
                var key = string.Join(";", parts);
                if (key.Length == 0) continue;
                if (combos.TryGetValue(key, out var first))
                    set.Warn(SheetNames.Recipe, r.Line, SheetNames.RecipeCols.Ingredients,
                        $"재료 조합이 {first.Line}줄 '{first.Id}'와 같아요. 조리하면 위쪽 요리가 나와요.");
                else combos[key] = r;
            }

            foreach (var c in set.Customers)
            {
                foreach (var id in c.Likes) Need(ingredients, id, SheetNames.Ingredient, SheetNames.Customer, c.Line, SheetNames.CustomerCols.Likes, "재료");
                foreach (var id in c.Dislikes) Need(ingredients, id, SheetNames.Ingredient, SheetNames.Customer, c.Line, SheetNames.CustomerCols.Dislikes, "재료");
                if (c.Wanted.Length > 0) Need(ingredients, c.Wanted, SheetNames.Ingredient, SheetNames.Customer, c.Line, SheetNames.CustomerCols.Wanted, "재료");
                foreach (var id in c.DislikedRecipes) Need(recipes, id, SheetNames.Recipe, SheetNames.Customer, c.Line, SheetNames.CustomerCols.DislikedRecipes, "요리");
            }

            foreach (var d in set.Days)
            {
                foreach (var id in d.NpcOrder) Need(customers, id, SheetNames.Customer, SheetNames.Day, d.Line, SheetNames.DayCols.NpcOrder, "손님");
            }
        }

        // ---------- 셀 ----------

        private static string RequireId(Table t, CsvReader.Row row, string col, HashSet<string> ids, DataSheetSet set)
        {
            var id = t.Get(row, col);
            if (id.Length == 0)
            {
                set.Error(t.Sheet, row.Line, col, "id가 비어 있어요.");
                return id;
            }
            if (id.IndexOf(SheetValues.ListSeparator) >= 0 || id.IndexOf(SheetValues.AmountSeparator) >= 0)
                set.Error(t.Sheet, row.Line, col, $"id '{id}'에는 ';'나 ':'를 쓸 수 없어요.");
            if (!ids.Add(id)) set.Error(t.Sheet, row.Line, col, $"id '{id}'가 두 번 있어요.");
            return id;
        }

        private static string RequireText(Table t, CsvReader.Row row, string col, DataSheetSet set)
        {
            var v = t.Get(row, col);
            if (v.Length == 0) set.Error(t.Sheet, row.Line, col, "비어 있어요.");
            return v;
        }

        private static int ReadInt(Table t, CsvReader.Row row, string col, int min, bool required, DataSheetSet set)
        {
            var v = t.Get(row, col);
            if (v.Length == 0)
            {
                if (required) set.Error(t.Sheet, row.Line, col, "비어 있어요.");
                return min;
            }
            if (!int.TryParse(v, out var n))
            {
                set.Error(t.Sheet, row.Line, col, $"'{v}'은(는) 정수가 아니에요.");
                return min;
            }
            if (n < min)
            {
                set.Error(t.Sheet, row.Line, col, $"{min} 이상이어야 해요. (지금 {n})");
                return min;
            }
            return n;
        }

        private static DishTag ReadTags(Table t, CsvReader.Row row, string col, DataSheetSet set)
        {
            var result = DishTag.None;
            foreach (var part in SheetValues.SplitList(t.Get(row, col)))
            {
                if (SheetValues.TryTag(part, out var tag)) result |= tag;
                else set.Error(t.Sheet, row.Line, col,
                    $"'{part}'은(는) 없는 특징이에요. ({SheetValues.Allowed<DishTag>()} 또는 익힘·따뜻함·빨강·국물·구이)");
            }
            return result;
        }
    }
}
