using System;
using System.Collections.Generic;

namespace Gacha.Core
{
    /// <summary>
    /// 확률 계산만 한다 (저장·티켓은 모른다).
    /// 1회 = 난수 2개: ① rng.Next(10000)으로 등급 → ② 그 등급 펫 목록에서 rng.Next(펫 수)로 1마리.
    /// 노멀 0~7999, 희귀 8000~9699, 신화 9700~9999 (기본 확률 기준).
    /// </summary>
    public sealed class GachaDrawer
    {
        private static readonly PetGrade[] GradeOrder = { PetGrade.Normal, PetGrade.Rare, PetGrade.Mythic };

        private readonly GachaDatabase database;
        private readonly Dictionary<PetGrade, List<GachaPetData>> pools = new Dictionary<PetGrade, List<GachaPetData>>();

        /// <summary>데이터에 문제가 있으면 이유, 없으면 null. 문제가 있으면 뽑지 않는다.</summary>
        public string DataError { get; }

        public GachaDrawer(GachaDatabase database)
        {
            this.database = database;
            DataError = database == null ? "가챠 데이터가 없어요." : database.Validate();
            if (database == null) return;
            foreach (var grade in GradeOrder) pools[grade] = database.PetsOf(grade);
        }

        /// <summary>0~9999 값에 해당하는 등급.</summary>
        public PetGrade GradeForRoll(int roll)
        {
            int upper = 0;
            foreach (var grade in GradeOrder)
            {
                upper += database.RateOf(grade);
                if (roll < upper) return grade;
            }
            return GradeOrder[GradeOrder.Length - 1];
        }

        /// <summary>1회 뽑기.</summary>
        public GachaPetData DrawOne(IRandomSource rng)
        {
            if (DataError != null) throw new InvalidOperationException(DataError);
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            var grade = GradeForRoll(rng.Next(GachaDatabase.RateTotal));
            var pool = pools[grade];
            return pool[rng.Next(pool.Count)];
        }

        /// <summary>count회 뽑기. 매번 독립이고 보장(천장)은 없다.</summary>
        public List<GachaPetData> Draw(int count, IRandomSource rng)
        {
            var result = new List<GachaPetData>(count);
            for (int i = 0; i < count; i++) result.Add(DrawOne(rng));
            return result;
        }
    }
}
