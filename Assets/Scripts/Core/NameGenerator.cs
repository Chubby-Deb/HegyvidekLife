using System.Collections.Generic;

namespace HL.Core
{
    /// <summary>
    /// Hungarian given and family names (Hungarian order: family name first). Only Latin-1 letters are used so every
    /// name renders with the default UI font. Deterministic for a <see cref="SimRandom"/>.
    /// </summary>
    internal static class NameGenerator
    {
        private static readonly string[] givenFemale =
        {
            "Anna", "Eszter", "Zsófia", "Katalin", "Réka", "Dóra", "Júlia", "Lilla", "Petra", "Ilona", "Erzsébet", "Mária",
            "Noémi", "Boglárka", "Kinga", "Judit", "Orsolya", "Viktória", "Hanna", "Emese"
        };

        private static readonly string[] givenMale =
        {
            "Bence", "Máté", "Dávid", "Péter", "László", "Gábor", "Zoltán", "Attila", "Balázs", "Tamás", "András", "István",
            "Levente", "Ádám", "Márton", "Csaba", "Bálint", "Gergely", "Ferenc", "Dániel"
        };

        private static readonly string[] family =
        {
            "Nagy", "Kovács", "Tóth", "Szabó", "Horváth", "Varga", "Kiss", "Molnár", "Németh", "Farkas", "Balogh", "Papp",
            "Takács", "Juhász", "Lakatos", "Mészáros", "Simon", "Rácz", "Fekete", "Szilágyi", "Török", "Fehér", "Balázs",
            "Gál", "Kis", "Vincze", "Pintér", "Fodor", "Sipos", "Magyar", "Lukács", "Gulyás", "Bíró", "Király", "Katona", "Jakab"
        };

        /// <summary>
        /// Picks a unique (given, family) pair not in <paramref name="used"/> (full names "Family Given") and records it.
        /// <paramref name="familyOverride"/> forces the family name (household members share one).
        /// </summary>
        public static void Next(SimRandom rng, HashSet<string> used, string familyOverride, out string given, out string familyName)
        {
            Next(rng, used, familyOverride, rng.Chance(0.5f), out given, out familyName);
        }

        /// <summary>Like <see cref="Next(SimRandom,HashSet{string},string,out string,out string)"/> with the given name's gender fixed (USER-008).</summary>
        public static void Next(SimRandom rng, HashSet<string> used, string familyOverride, bool female, out string given, out string familyName)
        {
            string[] pool = female ? givenFemale : givenMale;
            for (int attempt = 0; attempt < 64; attempt++)
            {
                given = pool[rng.Range(0, pool.Length)];
                familyName = familyOverride ?? family[rng.Range(0, family.Length)];
                string full = familyName + " " + given;
                if (used.Add(full)) return;
            }
            // practically unreachable: fall back to a numbered name so ids stay unique
            given = pool[rng.Range(0, pool.Length)];
            familyName = (familyOverride ?? family[rng.Range(0, family.Length)]);
            int n = 2;
            while (!used.Add(familyName + " " + given + " " + n)) n++;
            given = given + " " + n;
        }

        /// <summary>A random family name (for the household).</summary>
        public static string Family(SimRandom rng) { return family[rng.Range(0, family.Length)]; }
    }
}
