using System;
using Farm.Data;

namespace Farm.Restaurant
{
    /// <summary>
    /// 창고 (노션 0장 순환: 농장 수확물 → 창고 → 레스토랑 재료).
    /// 레스토랑 코드는 창고를 이 인터페이스로만 다룬다. 실제 저장 방식은 구현체가 숨긴다.
    /// </summary>
    public interface IWarehouse : IIngredientStock
    {
        /// <summary>재료를 창고에 넣는다 (트레이에 남은 재료 돌려놓기 등). 실패하면 false.</summary>
        bool Add(IngredientData ingredient, int count);

        /// <summary>재고가 바뀔 때마다 (UI 갱신용).</summary>
        event Action Changed;
    }
}
