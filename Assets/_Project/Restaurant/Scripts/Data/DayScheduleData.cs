using System;
using System.Collections.Generic;
using Farm.Restaurant;
using UnityEngine;

namespace Farm.Data
{
    /// <summary>
    /// 일차별 영업 구성 (데이터 아키텍처 문서의 DayData 구조를 따른다).
    /// 팀 공용 DayData에 손님 수 · 주문 유형 풀이 생기기 전까지 레스토랑이 쓰는 데이터.
    /// 정해 둔 마지막 날보다 뒤로 가면 마지막 날 설정을 반복한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Farm/Day Schedule", fileName = "DaySchedule")]
    public class DayScheduleData : ScriptableObject, IDaySchedule
    {
        [Serializable]
        public class DayEntry
        {
            [Min(1)] public int day = 1;
            [Tooltip("영업 시간(초). 아직 쓰는 곳 없음")]
            [Min(0)] public int businessSec;
            [Tooltip("오늘 손님 수. 0이면 후보 전체. 후보보다 크면 후보 수까지만 온다")]
            [Min(0)] public int customerCount;
            [Tooltip("오늘 올 수 있는 손님 후보 (NPC와 펫 손님을 함께). 영업마다 이 중 손님 수만큼 랜덤으로 뽑고 순서를 섞는다")]
            public List<CustomerData> npcOrder = new List<CustomerData>();
            [Tooltip("오늘 나올 수 있는 주문 유형. 느낌형은 이 목록과 상관없이 발견 요리 수로만 열린다")]
            public List<OrderType> orderTypePool = new List<OrderType> { OrderType.Ingredient, OrderType.Picture };
        }

        [SerializeField] private List<DayEntry> days = new List<DayEntry>();

        public IReadOnlyList<DayEntry> Days => days;

        public DayPlan GetPlan(int day, System.Random rng = null)
        {
            var entry = Find(day);
            if (entry == null) return null;

            // 후보 (빈 칸·중복 제외)
            var candidates = new List<CustomerData>();
            foreach (var c in entry.npcOrder)
            {
                if (c != null && !candidates.Contains(c)) candidates.Add(c);
            }

            // 랜덤: 섞은 뒤 앞에서부터 손님 수만큼 (Fisher–Yates)
            if (rng != null)
            {
                for (int i = candidates.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
                }
            }

            int count = entry.customerCount > 0 ? Math.Min(entry.customerCount, candidates.Count) : candidates.Count;
            return new DayPlan(candidates.GetRange(0, count), entry.orderTypePool, entry.businessSec, entry.day);
        }

        /// <summary>day와 같은 날, 없으면 day 이전 가장 가까운 날(= 마지막 날 반복). 그보다 앞이면 첫날.</summary>
        private DayEntry Find(int day)
        {
            DayEntry best = null, first = null;
            foreach (var e in days)
            {
                if (e == null) continue;
                if (first == null || e.day < first.day) first = e;
                if (e.day <= day && (best == null || e.day > best.day)) best = e;
            }
            return best ?? first;
        }

#if UNITY_EDITOR
        public void EditorSetDays(List<DayEntry> newDays) => days = newDays ?? new List<DayEntry>();
#endif
    }
}
