using System.Collections.Generic;
using Gacha.Core;
using UnityEngine;

namespace Gacha.Tests
{
    /// <summary>테스트마다 메모리에 펫 25종(노멀 10 · 희귀 10 · 신화 5)과 GachaDatabase를 만든다 (에셋 파일 없이).</summary>
    public sealed class GachaTestData
    {
        public readonly GachaDatabase Database;
        public readonly List<GachaPetData> Normals = new List<GachaPetData>();
        public readonly List<GachaPetData> Rares = new List<GachaPetData>();
        public readonly List<GachaPetData> Mythics = new List<GachaPetData>();
        private readonly List<Object> created = new List<Object>();

        public GachaTestData(int normalCount = 10, int rareCount = 10, int mythicCount = 5,
            int normalRate = 8000, int rareRate = 1700, int mythicRate = 300)
        {
            var all = new List<GachaPetData>();
            Add(all, Normals, PetGrade.Normal, normalCount, "n");
            Add(all, Rares, PetGrade.Rare, rareCount, "r");
            Add(all, Mythics, PetGrade.Mythic, mythicCount, "m");
            Database = Make<GachaDatabase>();
            Database.Setup(all, normalRate, rareRate, mythicRate);
        }

        private void Add(List<GachaPetData> all, List<GachaPetData> list, PetGrade grade, int count, string prefix)
        {
            for (int i = 0; i < count; i++)
            {
                var pet = Make<GachaPetData>();
                pet.Setup($"pet_{prefix}{i}", $"{prefix}{i}", grade, new[] { PetElement.Fire },
                    new[] { PetWork.Cooking }, PetWork.TomatoFarming, PetWork.MushroomFarming);
                list.Add(pet);
                all.Add(pet);
            }
        }

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            created.Add(o);
            return o;
        }

        public void Destroy()
        {
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }
    }

    /// <summary>정해 둔 값을 차례로 돌려주는 난수. 다 쓰면 0.</summary>
    public sealed class FixedRandom : IRandomSource
    {
        private readonly Queue<int> values;
        public FixedRandom(params int[] values) => this.values = new Queue<int>(values);
        public int Next(int maxExclusive) => values.Count > 0 ? values.Dequeue() : 0;
    }

    /// <summary>메모리 가짜 저장소. failSave를 켜면 저장 실패를 흉내 낸다.</summary>
    public sealed class FakeGachaStore : IGachaStore
    {
        public bool available = true;
        public bool failSave;
        public int tickets;
        public int slots = 9;
        public readonly List<string> pets = new List<string>();
        public int commitCount;

        public bool IsAvailable => available;
        public int TicketCount => tickets;
        public int FreePetSlots => System.Math.Max(0, slots - pets.Count);

        public bool TryCommit(int ticketCost, IReadOnlyList<string> petIds)
        {
            if (tickets < ticketCost || FreePetSlots < petIds.Count || failSave) return false;
            tickets -= ticketCost;
            pets.AddRange(petIds);
            commitCount++;
            return true;
        }

        public bool TryAddTickets(int amount)
        {
            if (failSave || amount <= 0) return false;
            tickets += amount;
            return true;
        }
    }
}
