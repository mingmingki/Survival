using System.Collections.Generic;

namespace Survival
{
    /// <summary>Deterministic random numbers (same seed = same city).</summary>
    public class Rng
    {
        readonly System.Random r;

        public Rng(int seed) { r = new System.Random(seed); }

        public float Value => (float)r.NextDouble();
        public float Range(float min, float max) => min + (max - min) * (float)r.NextDouble();
        /// <summary>Integer in [min, max) like UnityEngine.Random.Range.</summary>
        public int Range(int min, int max) => max <= min ? min : r.Next(min, max);
        public bool Chance(float p) => r.NextDouble() < p;
        public int NextSeed() => r.Next();

        public T Pick<T>(IList<T> list) => list[r.Next(list.Count)];

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = r.Next(i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        public static int Hash(int a, int b)
        {
            unchecked
            {
                int h = (int)2166136261;
                h = (h ^ a) * 16777619;
                h = (h ^ b) * 16777619;
                return h;
            }
        }
    }
}
