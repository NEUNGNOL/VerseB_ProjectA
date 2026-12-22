using System.Collections.Generic;
using UnityEngine;

namespace Gacha.Core
{
    /// <summary>
    /// 가챠 설정 한 묶음: 펫 25종 목록, 등급 확률, 광고 보상 값.
    /// 확률은 만분율 정수(합 10000)로 둬서 소수점 오차 없이 나눈다. (노멀 8000 = 80%)
    /// 런타임에서는 읽기만 한다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectA/Gacha/Gacha Database", fileName = "GachaDatabase")]
    public class GachaDatabase : ScriptableObject
    {
        /// <summary>등급 확률의 합. 만분율이라 10000.</summary>
        public const int RateTotal = 10000;

        [SerializeField] private List<GachaPetData> pets = new List<GachaPetData>();

        [Header("등급 확률 (만분율, 합 10000)")]
        [SerializeField] private int normalRate = 8000;
        [SerializeField] private int rareRate = 1700;
        [SerializeField] private int mythicRate = 300;

        [Header("레스토랑 기본 정확도 (%) — 레스토랑 주방이 읽는다")]
        [SerializeField] private int normalAccuracy = 60;
        [SerializeField] private int rareAccuracy = 70;
        [SerializeField] private int mythicAccuracy = 85;

        [Header("보상형 광고 (광고 1번 = 티켓 adTicketReward장, 하루 adDailyLimit번)")]
        [SerializeField] private int adTicketReward = 1;
        [SerializeField] private int adDailyLimit = 10;

        private Dictionary<string, GachaPetData> lookup;

        public IReadOnlyList<GachaPetData> Pets => pets;
        public int AdTicketReward => adTicketReward;
        public int AdDailyLimit => adDailyLimit;

        public int RateOf(PetGrade grade)
        {
            switch (grade)
            {
                case PetGrade.Normal: return normalRate;
                case PetGrade.Rare: return rareRate;
                case PetGrade.Mythic: return mythicRate;
                default: return 0;
            }
        }

        public int RestaurantAccuracyOf(PetGrade grade)
        {
            switch (grade)
            {
                case PetGrade.Normal: return normalAccuracy;
                case PetGrade.Rare: return rareAccuracy;
                case PetGrade.Mythic: return mythicAccuracy;
                default: return 0;
            }
        }

        /// <summary>ID로 펫을 찾는다. 없으면 null.</summary>
        public GachaPetData Get(string petId)
        {
            if (string.IsNullOrEmpty(petId)) return null;
            if (lookup == null)
            {
                lookup = new Dictionary<string, GachaPetData>();
                foreach (var p in pets)
                    if (p != null && !string.IsNullOrEmpty(p.Id) && !lookup.ContainsKey(p.Id)) lookup.Add(p.Id, p);
            }
            return lookup.TryGetValue(petId, out var pet) ? pet : null;
        }

        /// <summary>해당 등급의 펫 목록 (목록 순서 그대로).</summary>
        public List<GachaPetData> PetsOf(PetGrade grade)
        {
            var list = new List<GachaPetData>();
            foreach (var p in pets) if (p != null && p.Grade == grade) list.Add(p);
            return list;
        }

        /// <summary>뽑기를 할 수 있는 데이터인지 검사한다. 문제가 없으면 null, 있으면 이유.</summary>
        public string Validate()
        {
            int sum = normalRate + rareRate + mythicRate;
            if (normalRate < 0 || rareRate < 0 || mythicRate < 0) return "등급 확률에 음수가 있어요.";
            if (sum != RateTotal) return $"등급 확률 합이 {sum}이에요. {RateTotal}이어야 해요.";

            var seen = new HashSet<string>();
            foreach (var p in pets)
            {
                if (p == null) return "펫 목록에 빈 칸이 있어요.";
                if (string.IsNullOrEmpty(p.Id)) return $"ID가 빈 펫이 있어요: {p.name}";
                if (!seen.Add(p.Id)) return $"펫 ID가 겹쳐요: {p.Id}";
            }

            foreach (PetGrade grade in new[] { PetGrade.Normal, PetGrade.Rare, PetGrade.Mythic })
            {
                if (RateOf(grade) > 0 && PetsOf(grade).Count == 0)
                    return $"{PetText.Grade(grade)} 확률이 {RateOf(grade)}인데 {PetText.Grade(grade)} 펫이 없어요.";
            }
            return null;
        }

        /// <summary>에디터 도구와 테스트에서만 쓴다.</summary>
        public void Setup(List<GachaPetData> newPets, int normal = 8000, int rare = 1700, int mythic = 300)
        {
            pets = newPets ?? new List<GachaPetData>();
            normalRate = normal;
            rareRate = rare;
            mythicRate = mythic;
            lookup = null;
        }

        /// <summary>에디터 도구와 테스트에서만 쓴다: 광고 보상 값.</summary>
        public void SetupAdReward(int ticketReward, int dailyLimit)
        {
            adTicketReward = ticketReward;
            adDailyLimit = dailyLimit;
        }

        private void OnEnable() => lookup = null;

#if UNITY_EDITOR
        private void OnValidate()
        {
            lookup = null;
            string error = Validate();
            if (error != null) Debug.LogWarning($"[GachaDatabase] {error}", this);
        }
#endif
    }
}
