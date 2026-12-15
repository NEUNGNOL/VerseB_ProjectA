using System.Collections.Generic;

namespace Farm.Restaurant
{
    /// <summary>
    /// 아이템 ID(string) 단위로 개수를 읽고 바꾸는 저장소.
    /// InventoryWarehouse가 실제 게임 세이브에 접근하는 유일한 창구라서, 테스트에서는 가짜로 바꿔 끼운다.
    /// </summary>
    public interface IInventoryStore
    {
        /// <summary>읽을 수 있는 상태인지 (세이브가 불러와져 있고 쓰기가 막히지 않았는지).</summary>
        bool IsAvailable { get; }

        int GetCount(string itemId);

        /// <summary>
        /// 여러 아이템의 개수를 한 번에 바꾸고 저장한다 (음수 = 빼기).
        /// 결과가 하나라도 0보다 작아지거나 저장에 실패하면 아무것도 바꾸지 않고 false.
        /// </summary>
        bool TryApply(IReadOnlyDictionary<string, int> deltas);
    }
}
