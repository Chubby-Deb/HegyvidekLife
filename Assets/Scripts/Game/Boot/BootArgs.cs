using System;
using System.Globalization;
using HL.Contracts;

namespace HL.Game.Boot
{
    /// <summary>What GameFlow does by itself once every module has started.</summary>
    public enum AutoStartMode
    {
        /// <summary>Show the start menu and wait for the player (default).</summary>
        None = 0,
        /// <summary>Start a new game immediately (command-line flag <c>-autostart</c>).</summary>
        NewGame = 1,
        /// <summary>Continue the newest save immediately, or start a new game when there is none (<c>-continue</c>).</summary>
        Continue = 2
    }

    /// <summary>
    /// Command-line options of the player and of batch runs (M9). Parsed once, lazily.
    /// <c>-autostart</c> starts a new game, <c>-continue</c> continues the newest save, <c>-seed N</c> fixes the seed of new games.
    /// Tests may override the parsed values through <see cref="Override"/>.
    /// </summary>
    public static class BootArgs
    {
        private static bool parsed;
        private static AutoStartMode mode;
        private static int seed;
        private static bool hasSeed;

        /// <summary>Automatic start requested on the command line (or by a test override).</summary>
        public static AutoStartMode Mode { get { Parse(); return mode; } }

        /// <summary>True when <c>-seed N</c> was given.</summary>
        public static bool HasSeed { get { Parse(); return hasSeed; } }

        /// <summary>The seed given with <c>-seed N</c> (only meaningful when <see cref="HasSeed"/>).</summary>
        public static int Seed { get { Parse(); return seed; } }

        /// <summary>Replaces the parsed values (tests). Pass <paramref name="fixedSeed"/> &lt;= 0 for a random seed.</summary>
        public static void Override(AutoStartMode startMode, int fixedSeed)
        {
            parsed = true;
            mode = startMode;
            hasSeed = fixedSeed > 0;
            seed = hasSeed ? fixedSeed : 0;
        }

        /// <summary>Forgets overrides and parses the real command line again on next use.</summary>
        public static void Reset() { parsed = false; }

        private static void Parse()
        {
            if (parsed) return;
            parsed = true;
            mode = AutoStartMode.None;
            hasSeed = false;
            seed = 0;
            string[] args;
            try { args = Environment.GetCommandLineArgs(); }
            catch (Exception e) { HLLog.Exception("reading the command line failed", e); return; }
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.Equals(a, "-autostart", StringComparison.OrdinalIgnoreCase)) mode = AutoStartMode.NewGame;
                else if (string.Equals(a, "-continue", StringComparison.OrdinalIgnoreCase)) mode = AutoStartMode.Continue;
                else if (string.Equals(a, "-seed", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    int value;
                    if (int.TryParse(args[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value > 0)
                    {
                        seed = value;
                        hasSeed = true;
                    }
                    else HLLog.Warn("ignoring invalid -seed value '" + args[i + 1] + "' (expected a positive integer)");
                    i++;
                }
            }
        }
    }
}
