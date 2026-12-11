using System.Collections.Generic;
using System.Linq;
using System.Text;
using Farm.Data;
using Farm.Data.Sheets;
using NUnit.Framework;

namespace Farm.Tests
{
    /// <summary>구글 시트(CSV) 읽기·검사·내보내기.</summary>
    public class DataSheetTests
    {
        private const string Ing =
            "ingredientId,name,element,source\n" +
            "# 설명 줄,무시,,\n" +
            "potato,감자,Earth,농장\n" +
            "tomato,토마토,불,\n";

        private const string Rec =
            "recipeId,name,ingredients,price,tags,needLevel\n" +
            "hash_brown,해시브라운,potato:2,50,Cooked;Grilled,1\n" +
            "stew,\"토마토 감자 스튜\",potato;tomato,70,익힘;따뜻함;빨강;국물,\n";

        private const string Cus =
            "npcId,name,species,orderType,likes,dislikes,wantedIngredient,wantedTags,orderLine,dislikedRecipes,raceId\n" +
            "tom,톰,Human,재료형,potato;tomato,,potato,,\"{ingredient} 하나, 부탁하네!\",,human\n" +
            "mungchi,뭉치,펫,Picture,potato,tomato,potato,,,hash_brown,\n";

        private const string Day =
            "day,businessSec,customerCount,npcOrder,orderTypePool\n" +
            "2,0,2,tom;mungchi,재료형;Picture;Rumor\n" +
            "1,0,1,tom,\n";

        private static Dictionary<string, string> Sheets(string ing = Ing, string rec = Rec, string cus = Cus, string day = Day) =>
            new Dictionary<string, string>
            {
                { SheetNames.Ingredient, ing }, { SheetNames.Recipe, rec },
                { SheetNames.Customer, cus }, { SheetNames.Day, day },
            };

        private static string Dump(DataSheetSet set) => string.Join("\n", set.Issues.Select(i => i.ToString()));

        // ---------- CSV ----------

        [Test]
        public void CSV_따옴표_쉼표_줄바꿈_BOM()
        {
            var rows = CsvReader.Parse("﻿a,\"b,c\",\"say \"\"hi\"\"\"\r\nx,\"두\n줄\",z\n", out var error);
            Assert.IsNull(error);
            Assert.AreEqual(2, rows.Count);
            CollectionAssert.AreEqual(new[] { "a", "b,c", "say \"hi\"" }, rows[0].Cells);
            CollectionAssert.AreEqual(new[] { "x", "두\n줄", "z" }, rows[1].Cells);
            Assert.AreEqual(2, rows[1].Line);
        }

        [Test]
        public void CSV_닫히지_않은_따옴표는_오류()
        {
            CsvReader.Parse("a,\"bc\n", out var error);
            StringAssert.Contains("따옴표", error);
        }

        [Test]
        public void UTF8이_아니면_읽지_않는다()
        {
            Assert.IsTrue(CsvReader.TryDecodeUtf8(Encoding.UTF8.GetBytes("감자"), out var text));
            Assert.AreEqual("감자", text);
            // CP949 "감자" = B0 A8 C0 DA
            Assert.IsFalse(CsvReader.TryDecodeUtf8(new byte[] { 0xB0, 0xA8, 0xC0, 0xDA }, out _));
        }

        [Test]
        public void CSV_쓰기_후_다시_읽으면_같다()
        {
            var cells = new[] { "a", "b,c", "\"q\"", "두\n줄", "" };
            var rows = CsvReader.Parse(CsvReader.WriteRow(cells), out var error);
            Assert.IsNull(error);
            CollectionAssert.AreEqual(cells, rows[0].Cells);
        }

        // ---------- 정상 시트 ----------

        [Test]
        public void 정상_시트는_오류없이_읽는다()
        {
            var set = DataSheetParser.Parse(Sheets());
            Assert.IsFalse(set.HasErrors, Dump(set));

            Assert.AreEqual(2, set.Ingredients.Count);
            Assert.AreEqual(Element.Fire, set.Ingredients[1].Element);

            var stew = set.Recipes[1];
            Assert.AreEqual("토마토 감자 스튜", stew.Name);
            Assert.AreEqual(DishTag.Cooked | DishTag.Warm | DishTag.Red | DishTag.Soup, stew.Tags);
            Assert.AreEqual(1, stew.Ingredients[0].Value); // 개수 생략 = 1

            var tom = set.Customers[0];
            Assert.AreEqual(OrderType.Ingredient, tom.OrderType);
            CollectionAssert.AreEqual(new[] { "potato", "tomato" }, tom.Likes);
            Assert.AreEqual("{ingredient} 하나, 부탁하네!", tom.OrderLine);
            Assert.AreEqual(Species.Pet, set.Customers[1].Species);

            Assert.AreEqual(1, set.Days[0].Day); // 일차 순으로 정렬
            CollectionAssert.AreEqual(new[] { OrderType.Ingredient, OrderType.Picture, OrderType.Rumor }, set.Days[1].OrderTypePool);
        }

        [Test]
        public void 노션에만_있는_열은_경고없이_무시()
        {
            var set = DataSheetParser.Parse(Sheets());
            Assert.IsFalse(set.Warnings.Any(w => w.Column == "source" || w.Column == "needLevel" || w.Column == "raceId"), Dump(set));
        }

        [Test]
        public void 빈_주문유형풀은_기본값과_경고()
        {
            var set = DataSheetParser.Parse(Sheets());
            CollectionAssert.AreEqual(new[] { OrderType.Ingredient, OrderType.Picture }, set.Days[0].OrderTypePool);
            Assert.IsTrue(set.Warnings.Any(w => w.Sheet == SheetNames.Day && w.Column == "orderTypePool"));
        }

        // ---------- 오류 ----------

        [Test]
        public void 시트가_없으면_오류()
        {
            var sheets = Sheets();
            sheets.Remove(SheetNames.Recipe);
            var set = DataSheetParser.Parse(sheets);
            Assert.IsTrue(set.Errors.Any(e => e.Sheet == SheetNames.Recipe), Dump(set));
        }

        [Test]
        public void 필수_열이_없으면_오류()
        {
            var set = DataSheetParser.Parse(Sheets(rec: "recipeId,name,price\nx,엑스,1\n"));
            Assert.IsTrue(set.Errors.Any(e => e.Column == "ingredients"), Dump(set));
        }

        [Test]
        public void 없는_재료를_가리키면_줄번호와_함께_오류()
        {
            var set = DataSheetParser.Parse(Sheets(rec: "recipeId,name,ingredients,price\nx,엑스,potatoo:1,10\n"));
            var e = set.Errors.Single(x => x.Sheet == SheetNames.Recipe); // 뭉치의 dislikedRecipes(hash_brown)도 없어져 손님 시트 오류가 하나 더 있다
            Assert.AreEqual(SheetNames.Recipe, e.Sheet);
            Assert.AreEqual(2, e.Line);
            StringAssert.Contains("potatoo", e.ToString());
        }

        [Test]
        public void id_중복_잘못된값_음수는_오류()
        {
            var set = DataSheetParser.Parse(Sheets(
                ing: "ingredientId,name,element\npotato,감자,Earth\npotato,감자2,돌\ntomato,토마토,\n",
                rec: "recipeId,name,ingredients,price\nx,엑스,potato:0,-5\n"));
            var text = Dump(set);
            StringAssert.Contains("두 번", text);
            StringAssert.Contains("'돌'", text);
            StringAssert.Contains("potato:0", text);
            StringAssert.Contains("0 이상", text);
        }

        [Test]
        public void 없는_손님_요리_주문유형은_오류()
        {
            var set = DataSheetParser.Parse(Sheets(
                cus: "npcId,name,orderType,dislikedRecipes\ntom,톰,소문,pizza\nann,앤,뭐든,\n",
                day: "day,npcOrder,orderTypePool\n1,tom;bob,Ingredient;Lunch\n1,tom,\n"));
            var text = Dump(set);
            StringAssert.Contains("'pizza'", text);
            StringAssert.Contains("'뭐든'", text);
            StringAssert.Contains("'bob'", text);
            StringAssert.Contains("'Lunch'", text);
            StringAssert.Contains("1일차가 두 번", text);
        }

        [Test]
        public void 경고_펫_비그림형_원하는데싫어함_손님수초과_같은조합()
        {
            var set = DataSheetParser.Parse(Sheets(
                rec: "recipeId,name,ingredients,price\na,에이,potato:1,1\nb,비,potato,1\n",
                cus: "npcId,name,species,orderType,dislikes,wantedIngredient\nmung,뭉,Pet,Rumor,potato,potato\n",
                day: "day,customerCount,npcOrder\n1,5,mung\n"));
            Assert.IsFalse(set.HasErrors, Dump(set));
            var text = string.Join("\n", set.Warnings.Select(w => w.ToString()));
            StringAssert.Contains("그림형으로만", text);
            StringAssert.Contains("원하면서 싫어해요", text);
            StringAssert.Contains("후보(1명)보다 많아요", text);
            StringAssert.Contains("재료 조합이", text);
        }

        [Test]
        public void 모르는_열은_경고()
        {
            var set = DataSheetParser.Parse(Sheets(ing: "ingredientId,name,colour\npotato,감자,x\ntomato,토마토,\n"));
            Assert.IsTrue(set.Warnings.Any(w => w.Column == "colour"), Dump(set));
        }

        // ---------- 내보내기 → 다시 읽기 ----------

        [Test]
        public void 내보낸_CSV를_다시_읽으면_같다()
        {
            var first = DataSheetParser.Parse(Sheets());
            var again = DataSheetParser.Parse(new Dictionary<string, string>
            {
                { SheetNames.Ingredient, DataSheetWriter.Ingredients(first.Ingredients) },
                { SheetNames.Recipe, DataSheetWriter.Recipes(first.Recipes) },
                { SheetNames.Customer, DataSheetWriter.Customers(first.Customers) },
                { SheetNames.Day, DataSheetWriter.Days(first.Days) },
            });
            Assert.IsFalse(again.HasErrors, Dump(again));
            Assert.AreEqual(first.Recipes[1].Tags, again.Recipes[1].Tags);
            CollectionAssert.AreEqual(first.Recipes[0].Ingredients, again.Recipes[0].Ingredients);
            Assert.AreEqual(first.Customers[0].OrderLine, again.Customers[0].OrderLine);
            CollectionAssert.AreEqual(first.Customers[1].DislikedRecipes, again.Customers[1].DislikedRecipes);
            CollectionAssert.AreEqual(first.Days[1].NpcOrder, again.Days[1].NpcOrder);
            CollectionAssert.AreEqual(first.Days[1].OrderTypePool, again.Days[1].OrderTypePool);
        }
    }
}
