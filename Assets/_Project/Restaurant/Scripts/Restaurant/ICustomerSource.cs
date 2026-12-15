using System.Collections.Generic;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>
    /// 오늘 올 손님 목록. 등장 스케줄(일차·튜토리얼)은 다른 담당이라 M2는 결과 목록만 받는다.
    /// </summary>
    public interface ICustomerSource
    {
        IReadOnlyList<CustomerData> GetCustomersForToday();
    }

    /// <summary>인스펙터나 테스트에서 정한 순서 그대로 손님을 보낸다.</summary>
    public class FixedCustomerSource : ICustomerSource
    {
        private readonly List<CustomerData> customers;

        public FixedCustomerSource(IEnumerable<CustomerData> customers)
        {
            this.customers = new List<CustomerData>(customers);
        }

        public IReadOnlyList<CustomerData> GetCustomersForToday() => customers;
    }
}
