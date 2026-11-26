using System;
using System.Collections.Generic;
using HL.Contracts;
using UnityEngine.Localization.Settings;

namespace HL.Game.Species
{
    /// <summary>
    /// Reads the species text from the com.unity.localization String Table <see cref="Table"/> (Hungarian locale, EDU-1 §6).
    /// Falls back to the importer's copy when the localization system or the key is not available, logging once, so the
    /// game never fails over a missing table.
    /// </summary>
    public static class SpeciesText
    {
        /// <summary>String Table Collection name.</summary>
        public const string Table = "Species";

        private static readonly Dictionary<string, string> cache = new Dictionary<string, string>(StringComparer.Ordinal);
        private static bool tableBroken;
        private static bool warned;

        /// <summary>The localized string for <paramref name="key"/>, else <paramref name="fallback"/>.</summary>
        public static string Get(string key, string fallback)
        {
            string value;
            if (cache.TryGetValue(key, out value)) return value;
            value = null;
            if (!tableBroken)
            {
                try
                {
                    if (LocalizationSettings.HasSettings)
                        value = LocalizationSettings.StringDatabase.GetLocalizedString(Table, key);
                    else tableBroken = true;
                }
                catch (Exception e)
                {
                    tableBroken = true;
                    if (!warned) { warned = true; HLLog.Warn("species text: localization table '" + Table + "' unavailable, using the importer's copy (" + e.Message + ")"); }
                }
            }
            if (string.IsNullOrEmpty(value) || value.StartsWith("No translation found", StringComparison.Ordinal)) value = fallback ?? string.Empty;
            cache[key] = value;
            return value;
        }

        /// <summary>Clears the cache (locale or table changed; tests).</summary>
        public static void Reset()
        {
            cache.Clear();
            tableBroken = false;
        }
    }
}
