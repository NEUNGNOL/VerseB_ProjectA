using System.Collections.Generic;

namespace Gacha.Core
{
    /// <summary>
    /// 가챠가 바깥(세이브)과 통하는 유일한 창구: 티켓 수, 펫 관리 빈 칸, 저장.
    /// 게임 세이브용 구현은 Gacha.Integration.SaveServiceGachaStore 하나뿐이고,
    /// 테스트에서는 메모리 가짜로 바꿔 끼운다.
    /// </summary>
    public interface IGachaStore
    {
        /// <summary>세이브가 불러와져 있고 쓰기가 막히지 않았는지.</summary>
        bool IsAvailable { get; }

        /// <summary>가진 가챠 티켓 수.</summary>
        int TicketCount { get; }

        /// <summary>펫 관리 칸 수 - 보유 펫 수. 0보다 작아지지 않는다.</summary>
        int FreePetSlots { get; }

        /// <summary>
        /// 티켓 차감 + 펫 추가 + 저장을 한 번에 한다.
        /// 티켓·칸이 모자라거나 저장에 실패하면 아무것도 바꾸지 않고 false.
        /// </summary>
        bool TryCommit(int ticketCost, IReadOnlyList<string> petIds);

        /// <summary>티켓을 준다 (보상형 광고·주민 호감도·지식 팩토리 보상이 나중에 부를 입구). 실패하면 그대로 두고 false.</summary>
        bool TryAddTickets(int amount);
    }
}

namespace Gacha.Core
{
    /// <summary>세이브에 쓰는 ID.</summary>
    public static class GachaIds
    {
        /// <summary>가챠 티켓의 인벤토리 아이템 ID (SaveData.inventory.items).</summary>
        public const string TicketItemId = "ticket_gacha";
    }
}
