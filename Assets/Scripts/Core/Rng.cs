using System;
namespace ECricket {
    /// Deterministic RNG so matches can be replayed identically (also used by replays).
    public class Rng {
        private Random _r;
        public int Seed { get; private set; }
        public Rng(int seed) { Seed = seed; _r = new Random(seed); }
        public Rng() { Seed = Environment.TickCount & int.MaxValue; _r = new Random(Seed); }
        public double NextDouble() { return _r.NextDouble(); }
        public float Range(float min, float max) { return min + (max - min) * (float)_r.NextDouble(); }
        public int Int(int minInclusive, int maxExclusive) { return _r.Next(minInclusive, maxExclusive); }
        public bool Chance(float probability) { return (float)_r.NextDouble() < probability; }
        public int WeightedIndex(float[] weights) {
            float total = 0f; for (int i = 0; i < weights.Length; i++) total += weights[i];
            float roll = (float)_r.NextDouble() * total;
            for (int i = 0; i < weights.Length; i++) { roll -= weights[i]; if (roll <= 0f) return i; }
            return weights.Length - 1;
        }
        public T Pick<T>(T[] arr) { return arr[_r.Next(arr.Length)]; }
    }
}
