using System;
using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>하루 영업 구성 (데이터 아키텍처 문서 DayData: 손님 수 · 등장 NPC 순서 · 주문 유형 풀).</summary>
    public class DayPlan
    {
        /// <summary>오늘 올 손님 (NPC와 펫 손님이 같은 목록에 순서대로).</summary>
        public IReadOnlyList<CustomerData> Customers { get; }
        /// <summary>오늘 나올 수 있는 주문 유형. 여기 없는 유형은 재료형으로 바뀐다 (느낌형 제외: 발견 요리 수만 본다).</summary>
        public IReadOnlyCollection<OrderType> OrderTypePool { get; }
        /// <summary>영업 시간(초). 아직 쓰는 곳 없음.</summary>
        public int BusinessSec { get; }
        /// <summary>실제로 쓴 스케줄의 일차. 정해 둔 날 이후면 마지막 날 (반복).</summary>
        public int SourceDay { get; }

        public DayPlan(IReadOnlyList<CustomerData> customers, IEnumerable<OrderType> orderTypePool, int businessSec = 0,
            int sourceDay = 0)
        {
            SourceDay = sourceDay;
            Customers = customers ?? Array.Empty<CustomerData>();
            OrderTypePool = new HashSet<OrderType>(orderTypePool ?? AllTypes);
            BusinessSec = businessSec;
        }

        public static IReadOnlyList<OrderType> AllTypes { get; } =
            (OrderType[])Enum.GetValues(typeof(OrderType));
    }

    /// <summary>일차별 영업 구성. 정해 둔 날이 없으면 null.</summary>
    public interface IDaySchedule
    {
        /// <summary>rng가 있으면 후보 중 손님 수만큼 랜덤으로 뽑고 순서를 섞는다. 없으면 목록 앞에서부터 순서대로.</summary>
        DayPlan GetPlan(int day, Random rng = null);
    }

    /// <summary>DayPlan의 손님 목록을 DaySession이 받는 형태로 넘긴다.</summary>
    public class DayPlanCustomerSource : ICustomerSource
    {
        private readonly DayPlan plan;

        public DayPlanCustomerSource(DayPlan plan)
        {
            this.plan = plan ?? throw new ArgumentNullException(nameof(plan));
        }

        public IReadOnlyList<CustomerData> GetCustomersForToday() => plan.Customers;
    }
}
