namespace ZarDuello.Core
{
    /// <summary>Testlerde sabit sonuç verebilmek için rastgele sayı soyutlaması.</summary>
    public interface IRandom
    {
        /// <summary>[minInclusive, maxExclusive) aralığında tam sayı.</summary>
        int Range(int minInclusive, int maxExclusive);
    }

    public sealed class SystemRandom : IRandom
    {
        private readonly System.Random _rng;

        public SystemRandom() { _rng = new System.Random(); }
        public SystemRandom(int seed) { _rng = new System.Random(seed); }

        public int Range(int minInclusive, int maxExclusive) => _rng.Next(minInclusive, maxExclusive);
    }
}
