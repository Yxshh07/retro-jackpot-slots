using System;

namespace RetroJackpotSlots.Core
{
    public sealed class SystemRngProvider : IRngProvider
    {
        private readonly Random random;

        public SystemRngProvider()
        {
            // Combine tick count and a fresh GUID hash so quick restarts never repeat seeds.
            int seed = Environment.TickCount ^ Guid.NewGuid().GetHashCode();
            random = new Random(seed);
        }

        public SystemRngProvider(int fixedSeed)
        {
            random = new Random(fixedSeed);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            return random.Next(minInclusive, maxExclusive);
        }

        public double NextDouble()
        {
            return random.NextDouble();
        }
    }
}
