using System.Collections.Generic;
using System.Text;

namespace Farm.Data.Sheets
{
    /// <summary>
    /// 시트 행 → CSV 글. "현재 데이터를 CSV로 내보내기"가 첫 시트를 만들 때 쓴다.
    /// 열 이름 줄 아래에 '#'으로 시작하는 한글 설명 줄을 넣는다 (가져올 때 건너뜀).
    /// </summary>
    public static class DataSheetWriter
    {
        public static string Ingredients(IEnumerable<IngredientRow> rows)
        {
            var sb = Begin(SheetNames.IngredientCols.Export, new[]
            {
                "# 재료 id (영문·숫자, 바꾸지 마세요)", "이름", "속성: Fire·Water·Earth·Wind·Light (불·물·대지·바람·빛)",
                "창고 아이템 id. 비우면 ing_+id"
            });
            foreach (var r in rows)
                Line(sb, r.Id, r.Name, r.Element.ToString(), r.InventoryItemId);
            return sb.ToString();
        }

        public static string Recipes(IEnumerable<RecipeRow> rows)
        {
            var sb = Begin(SheetNames.RecipeCols.Export, new[]
            {
                "# 요리 id", "이름", "재료id:개수 를 ;로 구분. 예: potato:2;tomato:1", "판매가 (0 이상)",
                "특징을 ;로 구분: Cooked·Warm·Red·Soup·Grilled (익힘·따뜻함·빨강·국물·구이)"
            });
            foreach (var r in rows)
            {
                var parts = new List<string>();
                foreach (var pair in r.Ingredients) parts.Add($"{pair.Key}{SheetValues.AmountSeparator}{pair.Value}");
                Line(sb, r.Id, r.Name, SheetValues.JoinList(parts), r.Price.ToString(), SheetValues.TagsToCell(r.Tags));
            }
            return sb.ToString();
        }

        public static string Customers(IEnumerable<CustomerRow> rows)
        {
            var sb = Begin(SheetNames.CustomerCols.Export, new[]
            {
                "# 손님 id", "이름", "Human·Pet (사람·펫)",
                "Ingredient·Picture·Feeling·Rumor·Name (재료형·그림형·느낌형·소문형·이름형). 랜덤 주문 때는 참고용",
                "좋아하는 재료 id (;로 구분)", "싫어하는 재료 id (;로 구분)", "원하는 재료 id (재료형·그림형)",
                "원하는 특징 (느낌형·그림형, ;로 구분)", "주문 대사. {ingredient}는 재료 이름, {customer}는 소문 낸 손님",
                "받으면 싫어하는 요리 id (;로 구분)"
            });
            foreach (var r in rows)
                Line(sb, r.Id, r.Name, r.Species.ToString(), r.OrderType.ToString(), SheetValues.JoinList(r.Likes),
                    SheetValues.JoinList(r.Dislikes), r.Wanted, SheetValues.TagsToCell(r.WantedTags), r.OrderLine,
                    SheetValues.JoinList(r.DislikedRecipes));
            return sb.ToString();
        }

        public static string Days(IEnumerable<DayRow> rows)
        {
            var sb = Begin(SheetNames.DayCols.Export, new[]
            {
                "# 일차 (1 이상). 마지막 일차 뒤로는 마지막 줄을 반복", "영업 시간(초, 아직 안 씀)",
                "손님 수 (0이면 후보 전체)", "후보 손님 id (;로 구분). 이 중 손님 수만큼 랜덤",
                "주문 유형 풀 (;로 구분). 느낌형은 발견 요리 수로만 열림"
            });
            foreach (var r in rows)
            {
                var pool = new List<string>();
                foreach (var o in r.OrderTypePool) pool.Add(o.ToString());
                Line(sb, r.Day.ToString(), r.BusinessSec.ToString(), r.CustomerCount.ToString(),
                    SheetValues.JoinList(r.NpcOrder), SheetValues.JoinList(pool));
            }
            return sb.ToString();
        }

        private static StringBuilder Begin(string[] header, string[] notes)
        {
            var sb = new StringBuilder();
            Line(sb, header);
            Line(sb, notes);
            return sb;
        }

        private static void Line(StringBuilder sb, params string[] cells) => sb.Append(CsvReader.WriteRow(cells)).Append('\n');
    }
}
