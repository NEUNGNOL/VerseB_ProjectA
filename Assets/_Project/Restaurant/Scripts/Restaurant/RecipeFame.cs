using System;
using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>
    /// 마을 인지도(데이터 아키텍처 RecipeFame) 저장소. 요리별 판매 수를 읽고 더한다.
    /// 실제 게임에서는 게임 세이브(recipeFame.timesServed)에 연결한다 (Integration).
    /// </summary>
    public interface IRecipeFameStore
    {
        /// <summary>쓸 수 있는 상태인지 (세이브가 손상됐으면 false).</summary>
        bool IsAvailable { get; }

        int GetSales(string recipeId);

        /// <summary>요리별 판매 수를 한 번에 더하고 저장한다. 실패하면 아무것도 바꾸지 않고 false.</summary>
        bool TryAddSales(IReadOnlyDictionary<string, int> sales);
    }

    /// <summary>메모리 저장소. 테스트용, 그리고 게임 세이브가 없을 때 이번 실행에서만 쓴다.</summary>
    public class InMemoryRecipeFameStore : IRecipeFameStore
    {
        private readonly Dictionary<string, int> sales = new Dictionary<string, int>();

        public bool IsAvailable => true;

        public int GetSales(string recipeId) =>
            !string.IsNullOrEmpty(recipeId) && sales.TryGetValue(recipeId, out var n) ? n : 0;

        public bool TryAddSales(IReadOnlyDictionary<string, int> add)
        {
            if (add == null) return false;
            foreach (var pair in add)
            {
                if (string.IsNullOrEmpty(pair.Key) || pair.Value < 0) return false;
            }
            foreach (var pair in add) sales[pair.Key] = GetSales(pair.Key) + pair.Value;
            return true;
        }
    }

    /// <summary>하루 인지도 반영 결과.</summary>
    public class FameDayResult
    {
        /// <summary>저장까지 됐는지. 팔린 요리가 없으면 true.</summary>
        public bool Saved { get; }

        /// <summary>오늘 판매로 처음 이름이 퍼진 요리.</summary>
        public IReadOnlyList<RecipeData> NewlyKnown { get; }

        /// <summary>오늘 요리별 판매 수 (완벽·괜찮음만).</summary>
        public IReadOnlyDictionary<RecipeData, int> Sales { get; }

        public FameDayResult(bool saved, IReadOnlyList<RecipeData> newlyKnown, IReadOnlyDictionary<RecipeData, int> sales)
        {
            Saved = saved;
            NewlyKnown = newlyKnown;
            Sales = sales;
        }
    }

    /// <summary>
    /// 마을 인지도 규칙 (시스템 디자인 1-3: 같은 요리를 여러 번 팔면 소문이 나고, 손님이 요리 이름을 배워 온다).
    /// - 판매 수: '완벽'·'괜찮음'으로 낸 요리만 센다 (실패·싫어함은 안 셈).
    /// - 이름 공개(nameKnown): 누적 판매 수가 기준(기본 3번) 이상.
    /// - 반영 시점: 하루 정산 때 한 번 (그래서 이름형 주문은 다음 날부터 나온다).
    /// </summary>
    public class RecipeFameTracker
    {
        public const int DefaultNameKnownSales = 3;

        private readonly IRecipeFameStore store;

        public int NameKnownSales { get; }
        public bool IsAvailable => store != null && store.IsAvailable;

        public RecipeFameTracker(IRecipeFameStore store, int nameKnownSales = DefaultNameKnownSales)
        {
            this.store = store;
            NameKnownSales = Math.Max(1, nameKnownSales);
        }

        public int GetSales(RecipeData recipe) =>
            recipe != null && store != null ? store.GetSales(recipe.Id) : 0;

        public bool IsNameKnown(RecipeData recipe) =>
            recipe != null && !string.IsNullOrEmpty(recipe.Id) && GetSales(recipe) >= NameKnownSales;

        public static bool CountsAsSale(JudgeGrade grade) => grade == JudgeGrade.Perfect || grade == JudgeGrade.Okay;

        /// <summary>하루 서빙 기록을 판매 수에 더하고 저장한다.</summary>
        public FameDayResult RecordDay(IEnumerable<ServiceRecord> records)
        {
            var byRecipe = new Dictionary<RecipeData, int>();
            if (records != null)
            {
                foreach (var r in records)
                {
                    if (r == null || r.Recipe == null || string.IsNullOrEmpty(r.Recipe.Id)) continue;
                    if (!CountsAsSale(r.Grade)) continue;
                    byRecipe[r.Recipe] = (byRecipe.TryGetValue(r.Recipe, out var n) ? n : 0) + 1;
                }
            }
            var newlyKnown = new List<RecipeData>();
            if (byRecipe.Count == 0) return new FameDayResult(true, newlyKnown, byRecipe);
            if (!IsAvailable) return new FameDayResult(false, newlyKnown, byRecipe);

            var before = new HashSet<RecipeData>();
            var add = new Dictionary<string, int>();
            foreach (var pair in byRecipe)
            {
                if (IsNameKnown(pair.Key)) before.Add(pair.Key);
                add[pair.Key.Id] = (add.TryGetValue(pair.Key.Id, out var n) ? n : 0) + pair.Value;
            }
            if (!store.TryAddSales(add)) return new FameDayResult(false, newlyKnown, byRecipe);

            foreach (var recipe in byRecipe.Keys)
            {
                if (!before.Contains(recipe) && IsNameKnown(recipe)) newlyKnown.Add(recipe);
            }
            return new FameDayResult(true, newlyKnown, byRecipe);
        }
    }
}
