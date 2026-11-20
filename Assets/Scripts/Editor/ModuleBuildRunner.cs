using System;
using System.Diagnostics;
using System.Reflection;
using HL.Contracts;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools
{
    /// <summary>
    /// Glue that lets M9's ProjectBuilder call the other modules' builders and root components by NAME, so that every
    /// module compiles on its own while the others are still being written. This is the only place in the project that
    /// looks types up by name. Owned by ARCH. Called by M9 (ProjectBuilder); the folder helper may be used by every builder.
    /// </summary>
    public static class ModuleBuildRunner
    {
        /// <summary>
        /// Runs <c>HL.EditorTools.&lt;builderClassName&gt;.Build()</c> (public static, no parameters), e.g. Run("WorldBuilder").
        /// Logs "[HL] WorldBuilder.Build ok (3.2 s)" and returns true; logs an [HL] error and returns false when the class or
        /// method is missing or when Build throws (the exception is logged, not rethrown). Called by M9's ProjectBuilder.BuildAll.
        /// </summary>
        public static bool Run(string builderClassName)
        {
            Type type = typeof(ModuleBuildRunner).Assembly.GetType("HL.EditorTools." + builderClassName, false);
            if (type == null)
            {
                HLLog.Error("builder class HL.EditorTools." + builderClassName + " does not exist");
                return false;
            }
            MethodInfo method = type.GetMethod("Build", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            if (method == null)
            {
                HLLog.Error("HL.EditorTools." + builderClassName + " has no public static Build() method");
                return false;
            }
            var watch = Stopwatch.StartNew();
            try
            {
                method.Invoke(null, null);
            }
            catch (TargetInvocationException e)
            {
                HLLog.Exception(builderClassName + ".Build failed", e.InnerException ?? e);
                return false;
            }
            catch (Exception e)
            {
                HLLog.Exception(builderClassName + ".Build failed", e);
                return false;
            }
            HLLog.Info(builderClassName + ".Build ok (" + (watch.ElapsedMilliseconds / 1000f).ToString("0.0") + " s)");
            return true;
        }

        /// <summary>
        /// Adds the MonoBehaviour with the given full type name from the HL.Game assembly to the object (or returns the one
        /// already there). Returns null and logs an [HL] error when the type does not exist. Called by M9's scene builder for
        /// <see cref="GeneratedPaths.CameraInputRootType"/> (M5 has no editor folder and therefore no prefab).
        /// </summary>
        public static Component AddGameComponent(GameObject target, string fullTypeName)
        {
            if (target == null) { HLLog.Error("AddGameComponent: target is null (" + fullTypeName + ")"); return null; }
            Type type = Type.GetType(fullTypeName + ", HL.Game", false);
            if (type == null || !typeof(MonoBehaviour).IsAssignableFrom(type))
            {
                HLLog.Error("component type " + fullTypeName + " does not exist in HL.Game");
                return null;
            }
            Component existing = target.GetComponent(type);
            return existing != null ? existing : target.AddComponent(type);
        }

        /// <summary>
        /// Creates an asset folder and its parents if they are missing, e.g. EnsureFolder("Assets/Generated/World/Materials").
        /// Uses AssetDatabase so the folders get .meta files. Called by every module builder before it writes assets.
        /// </summary>
        public static void EnsureFolder(string assetFolderPath)
        {
            if (string.IsNullOrEmpty(assetFolderPath) || AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0]; // "Assets"
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
