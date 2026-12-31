using System.Collections.Generic;

namespace Showdown.Core
{
    /// <summary>
    /// Her platformda aynı tohumdan aynı diziyi üreten rastgele sayı üreteci (SplitMix64).
    /// Online modda sunucunun ve tekrar oynatmanın aynı sonucu vermesi için System.Random kullanılmaz.
    /// </summary>
    public sealed class Rng
    {
        ulong _state;

        // Tohum karıştırılarak kullanılır; yoksa ardışık tohumlar aynı dizinin kaydırılmış halini üretir.
        public Rng(int seed) { _state = Mix(unchecked((ulong)seed + 0xD1B54A32D192ED03UL)); }

        ulong NextRaw()
        {
            unchecked { _state += 0x9E3779B97F4A7C15UL; }
            return Mix(_state);
        }

        static ulong Mix(ulong z)
        {
            unchecked
            {
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>[0, 1) aralığında sayı.</summary>
        public double NextDouble() => (NextRaw() >> 11) * (1.0 / (1UL << 53));

        /// <summary>[0, maxExclusive) aralığında tam sayı.</summary>
        public int Next(int maxExclusive) => (int)(NextDouble() * maxExclusive);

        public int RollDie() => Next(6) + 1;

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
