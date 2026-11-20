using UnityEditor;

namespace HL.EditorTools.World
{
    /// <summary>
    /// Creates asset folders (and their parents) through the AssetDatabase so they get .meta files. Same behaviour as
    /// ModuleBuildRunner.EnsureFolder; kept local so the M2 editor folder type-checks on its own. Editor-only (M2).
    /// </summary>
    public static class WorldFolders
    {
        /// <summary>Ensures e.g. "Assets/Generated/World/Materials" exists.</summary>
        public static void Ensure(string assetFolderPath)
        {
            if (string.IsNullOrEmpty(assetFolderPath) || AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
