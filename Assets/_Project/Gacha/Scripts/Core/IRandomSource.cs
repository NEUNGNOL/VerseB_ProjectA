using System;

namespace Gacha.Core
{
    /// <summary>뽑기 난수. 테스트에서는 정해진 값을 돌려주는 가짜로 바꿔 끼운다.</summary>
    public interface IRandomSource
    {
        /// <summary>0 이상 maxExclusive 미만의 정수.</summary>
        int Next(int maxExclusive);
    }

    /// <summary>System.Random 기반 난수. 시드를 주면 같은 순서가 나온다 (시뮬레이션·테스트용).</summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly Random random;

        public SystemRandomSource() => random = new Random();
        public SystemRandomSource(int seed) => random = new Random(seed);

        public int Next(int maxExclusive) => random.Next(maxExclusive);
    }
}
