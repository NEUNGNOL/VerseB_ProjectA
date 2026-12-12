using System.Collections.Generic;

namespace Gacha.Core
{
    /// <summary>보유 펫 1마리 (세이브의 PetState를 코어에서 읽는 모양).</summary>
    public readonly struct OwnedPet
    {
        public readonly string InstanceId;
        public readonly string PetId;
        public readonly int Level;
        /// <summary>지금 레벨에서 쌓인 경험치.</summary>
        public readonly int Exp;
        /// <summary>배치 위치 ("farm", "kitchen" 등). 비어 있으면 대기 중.</summary>
        public readonly string Assignment;

        public OwnedPet(string instanceId, string petId, int level, string assignment, int exp = 0)
        {
            InstanceId = instanceId;
            PetId = petId;
            Level = level < 1 ? 1 : level;
            Assignment = assignment ?? "";
            Exp = exp < 0 ? 0 : exp;
        }

        public bool IsWorking => !string.IsNullOrEmpty(Assignment);
    }

    /// <summary>
    /// 펫 관리 칸 창구: 칸 수, 보유 펫 목록, 펫 내보내기.
    /// 게임 세이브용 구현은 Gacha.Integration.SaveServiceGachaStore (IGachaStore와 같은 파일).
    /// </summary>
    public interface IPetRoster
    {
        bool IsAvailable { get; }

        /// <summary>열려 있는 펫 관리 칸 수.</summary>
        int PetSlots { get; }

        /// <summary>보유 펫 (얻은 순서).</summary>
        IReadOnlyList<OwnedPet> OwnedPets { get; }

        /// <summary>펫 1마리를 빼고 저장한다. 없거나 저장에 실패하면 아무것도 안 바꾸고 false.</summary>
        bool TryRemovePet(string instanceId);
    }

    /// <summary>숲으로 돌려보내지 못한 이유.</summary>
    public enum ReleaseFail
    {
        None,
        StoreUnavailable, // 세이브가 없거나 손상됨
        NotFound,         // 이미 없는 펫
        Working,          // 농장·주방에 배치된 펫
        SaveFailed,
    }

    /// <summary>
    /// 숲으로 돌려보내기 (노션 '시스템 디자인 - 펫 관리', '컨텐츠 리스트 - 펫' 중복 획득):
    /// 필요 없는 펫을 내보내 펫 관리 칸을 비운다. 돌려보낸 펫은 되돌릴 수 없다.
    /// 농장·주방에서 일하는 펫은 먼저 배치를 빼야 한다 (배치 정보가 남아 꼬이지 않도록).
    /// </summary>
    public sealed class PetReleaseService
    {
        private readonly IPetRoster roster;

        public PetReleaseService(IPetRoster roster) => this.roster = roster;

        /// <summary>돌려보낼 수 있는지 확인만 한다.</summary>
        public ReleaseFail Check(string instanceId)
        {
            if (roster == null || !roster.IsAvailable) return ReleaseFail.StoreUnavailable;
            if (!TryFind(instanceId, out var pet)) return ReleaseFail.NotFound;
            if (pet.IsWorking) return ReleaseFail.Working;
            return ReleaseFail.None;
        }

        /// <summary>돌려보내고 저장한다. 실패하면 펫은 그대로다.</summary>
        public ReleaseFail Release(string instanceId)
        {
            var fail = Check(instanceId);
            if (fail != ReleaseFail.None) return fail;
            return roster.TryRemovePet(instanceId) ? ReleaseFail.None : ReleaseFail.SaveFailed;
        }

        public bool TryFind(string instanceId, out OwnedPet pet)
        {
            pet = default;
            if (roster == null || string.IsNullOrEmpty(instanceId)) return false;
            foreach (var p in roster.OwnedPets)
            {
                if (p.InstanceId != instanceId) continue;
                pet = p;
                return true;
            }
            return false;
        }
    }
}
