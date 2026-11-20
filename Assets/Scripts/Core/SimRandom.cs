using System;
using System.Globalization;

namespace HL.Core
{
    /// <summary>
    /// Deterministic random numbers for the simulation (xorshift128+ seeded through splitmix64). Unlike System.Random its
    /// state is two numbers, so it can be saved and restored exactly. Never uses UnityEngine.Random. Allocation-free.
    /// </summary>
    public sealed class SimRandom
    {
        private ulong s0;
        private ulong s1;

        /// <summary>Creates a generator from a seed; the same seed gives the same sequence.</summary>
        public SimRandom(int seed) { Reseed(seed); }

        /// <summary>Restarts the sequence from a seed.</summary>
        public void Reseed(int seed)
        {
            ulong x = unchecked((ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL);
            s0 = SplitMix(ref x);
            s1 = SplitMix(ref x);
            if (s0 == 0 && s1 == 0) s1 = 1;
        }

        private static ulong SplitMix(ref ulong x)
        {
            unchecked
            {
                x += 0x9E3779B97F4A7C15UL;
                ulong z = x;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>Next raw 64-bit value.</summary>
        public ulong NextULong()
        {
            unchecked
            {
                ulong x = s0;
                ulong y = s1;
                s0 = y;
                x ^= x << 23;
                s1 = x ^ y ^ (x >> 17) ^ (y >> 26);
                return s1 + y;
            }
        }

        /// <summary>Uniform value in [0, 1).</summary>
        public double NextDouble() { return (NextULong() >> 11) * (1.0 / 9007199254740992.0); }

        /// <summary>Uniform float in [0, 1).</summary>
        public float Value01() { return (float)NextDouble(); }

        /// <summary>Uniform float in [min, max).</summary>
        public float Range(float min, float max) { return min + (max - min) * (float)NextDouble(); }

        /// <summary>Uniform int in [min, maxExclusive); returns min when the range is empty.</summary>
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min) return min;
            ulong span = (ulong)((long)maxExclusive - min);
            return (int)(min + (long)(NextULong() % span));
        }

        /// <summary>True with probability p.</summary>
        public bool Chance(float p) { return NextDouble() < p; }

        /// <summary>The state as text ("hex:hex") for <see cref="HL.Contracts.SimSave.Extra"/>.</summary>
        public string SaveState()
        {
            return s0.ToString("x16", CultureInfo.InvariantCulture) + ":" + s1.ToString("x16", CultureInfo.InvariantCulture);
        }

        /// <summary>Restores a state written by <see cref="SaveState"/>; returns false (state unchanged) when unreadable.</summary>
        public bool LoadState(string state)
        {
            if (string.IsNullOrEmpty(state)) return false;
            int colon = state.IndexOf(':');
            if (colon <= 0) return false;
            ulong a, b;
            if (!ulong.TryParse(state.Substring(0, colon), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out a)) return false;
            if (!ulong.TryParse(state.Substring(colon + 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b)) return false;
            if (a == 0 && b == 0) return false;
            s0 = a;
            s1 = b;
            return true;
        }

        /// <summary>Stable hash of a few integers (for per-resident constants derived from the seed).</summary>
        public static uint Hash(int a, int b, int c)
        {
            unchecked
            {
                ulong x = (ulong)(uint)a * 0x9E3779B97F4A7C15UL ^ (ulong)(uint)b * 0xC2B2AE3D27D4EB4FUL ^ (ulong)(uint)c * 0x165667B19E3779F9UL;
                ulong z = SplitMix(ref x);
                return (uint)(z ^ (z >> 32));
            }
        }

        /// <summary>Hash mapped to [−1, 1].</summary>
        public static float HashSigned(int a, int b, int c)
        {
            return (Hash(a, b, c) / (float)uint.MaxValue) * 2f - 1f;
        }
    }
}
