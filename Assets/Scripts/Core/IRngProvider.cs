namespace RetroJackpotSlots.Core
{
    public interface IRngProvider
    {
        int NextInt(int minInclusive, int maxExclusive);
        double NextDouble();
    }
}
