using HL.Contracts;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools.Project
{
    /// <summary>
    /// Small helpers to change serialized fields of settings assets and ScriptableObjects that have no public setter in
    /// this Unity/URP version. Every missing property is reported with an [HL] warning instead of being skipped silently.
    /// </summary>
    internal static class SerializedSettings
    {
        /// <summary>Loads the settings object stored in a ProjectSettings/*.asset file, or null with an error.</summary>
        public static SerializedObject OpenProjectSettings(string path)
        {
            Object[] objects = AssetDatabase.LoadAllAssetsAtPath(path);
            if (objects == null || objects.Length == 0 || objects[0] == null)
            {
                HLLog.Error("cannot open " + path);
                return null;
            }
            return new SerializedObject(objects[0]);
        }

        public static SerializedProperty Find(SerializedObject so, string name, string context)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null) HLLog.Warn(context + ": serialized property '" + name + "' not found in this Unity version; left unchanged");
            return p;
        }

        public static void SetBool(SerializedObject so, string name, bool value, string context)
        {
            SerializedProperty p = Find(so, name, context);
            if (p != null) p.boolValue = value;
        }

        public static void SetInt(SerializedObject so, string name, int value, string context)
        {
            SerializedProperty p = Find(so, name, context);
            if (p != null) p.intValue = value; // also correct for enum properties (intValue is the enum's value)
        }

        public static void SetFloat(SerializedObject so, string name, float value, string context)
        {
            SerializedProperty p = Find(so, name, context);
            if (p != null) p.floatValue = value;
        }

        public static void SetObject(SerializedObject so, string name, Object value, string context)
        {
            SerializedProperty p = Find(so, name, context);
            if (p != null) p.objectReferenceValue = value;
        }

        public static void SetRelativeFloat(SerializedProperty parent, string name, float value, string context)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p == null) { HLLog.Warn(context + ": serialized property '" + name + "' not found; left unchanged"); return; }
            p.floatValue = value;
        }

        public static void SetRelativeInt(SerializedProperty parent, string name, int value, string context)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p == null) { HLLog.Warn(context + ": serialized property '" + name + "' not found; left unchanged"); return; }
            p.intValue = value;
        }
    }
}
