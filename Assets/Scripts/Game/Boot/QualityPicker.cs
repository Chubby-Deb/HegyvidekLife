using System;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Boot
{
    /// <summary>
    /// WIN-1: picks the quality level at start. Quality level 0 uses the cheaper "school PC" URP asset
    /// (ProjectSettingsBuilder.SchoolPipelineAssetPath); every other level uses the full one.
    /// <c>-quality school</c> forces level 0 and <c>-quality full</c> keeps the platform default. Without the flag, a Windows
    /// player on an integrated GPU gets level 0; everything else (the Mac, the editor) keeps the platform default.
    /// </summary>
    public static class QualityPicker
    {
        /// <summary>Quality level that uses the school-PC pipeline.</summary>
        public const int SchoolLevel = 0;

        /// <summary>GPUs with at most this much dedicated memory (MB) count as integrated (shared memory reports small values).</summary>
        public const int IntegratedMaxVramMb = 1024;

        private static readonly string[] IntegratedNames = { "intel", "uhd", "iris", "hd graphics", "radeon(tm) graphics", "radeon graphics", "vega" };

        /// <summary>Applies the choice once, before any rendering module starts.</summary>
        public static void Apply()
        {
            string[] args;
            try { args = Environment.GetCommandLineArgs(); }
            catch (Exception) { args = new string[0]; }
            bool windows = Application.platform == RuntimePlatform.WindowsPlayer;
            int current = QualitySettings.GetQualityLevel();
            int level = Choose(args, windows, SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize, current);
            if (level != current) QualitySettings.SetQualityLevel(level, true);
            HLLog.Info("quality: " + QualitySettings.names[QualitySettings.GetQualityLevel()] + " (GPU '" + SystemInfo.graphicsDeviceName
                + "', " + SystemInfo.graphicsMemorySize + " MB)");
        }

        /// <summary>The quality level to use. Pure, for tests.</summary>
        public static int Choose(string[] args, bool windowsPlayer, string gpuName, int vramMb, int platformDefault)
        {
            if (args != null)
            {
                for (int i = 0; i + 1 < args.Length; i++)
                {
                    if (!string.Equals(args[i], "-quality", StringComparison.OrdinalIgnoreCase)) continue;
                    string v = args[i + 1].ToLowerInvariant();
                    if (v == "school") return SchoolLevel;
                    if (v == "full") return platformDefault;
                }
            }
            if (!windowsPlayer) return platformDefault;
            return IsIntegrated(gpuName, vramMb) ? SchoolLevel : platformDefault;
        }

        /// <summary>True for a GPU that looks integrated (name or small dedicated memory).</summary>
        public static bool IsIntegrated(string gpuName, int vramMb)
        {
            string n = (gpuName ?? "").ToLowerInvariant();
            if (n.Contains("nvidia") || n.Contains("geforce") || n.Contains("radeon rx") || n.Contains("arc a")) return vramMb > 0 && vramMb <= IntegratedMaxVramMb;
            for (int i = 0; i < IntegratedNames.Length; i++) if (n.Contains(IntegratedNames[i])) return true;
            return vramMb > 0 && vramMb <= IntegratedMaxVramMb;
        }
    }
}
