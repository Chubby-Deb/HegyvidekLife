using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HL.Contracts;
using HL.EditorTools.UI;
using HL.Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools
{
    /// <summary>
    /// M8 builder (<see cref="BuilderNames.UI"/>), run by <c>ProjectBuilder.BuildAll</c> after the other module builders.
    /// Idempotent: it updates its own outputs in place (GUIDs kept) and never deletes other modules' files.
    /// <list type="number">
    /// <item>Makes sure TextMeshPro's Essential Resources (TMP Settings, SDF shaders, LiberationSans SDF) are imported into
    /// <c>Assets/TextMesh Pro</c>; the HUD and M4's bubbles need them.</item>
    /// <item>Copies every sprite named in <see cref="UiSprites"/> from the CC0 Kenney UI pack and Kenney game icons into
    /// <c>Assets/Generated/UI/Sprites</c> (9-sliced where useful) and the UI sounds plus the park ambience into
    /// <c>Assets/Generated/UI/Audio</c>; import settings come from <see cref="UiAssetImport"/>.</item>
    /// <item>Writes <c>Assets/Generated/UI/UiSkin.asset</c> (sprites by key, clips per <see cref="UiSound"/>, ambience,
    /// TMP font = LiberationSans SDF, which has the Hungarian ő/ű the Kenney fonts lack).</item>
    /// <item>Saves <see cref="GeneratedPaths.UIRootPrefab"/>: one object on the UI layer with <see cref="UIRoot"/> and the
    /// skin. Everything else (EventSystem, canvases, panels) is built by UIRoot at runtime.</item>
    /// </list>
    /// </summary>
    public static class UIBuilder
    {
        /// <summary>The generated skin asset.</summary>
        public const string SkinPath = GeneratedPaths.UIDir + "/UiSkin.asset";

        private const string UiPack = GeneratedPaths.ThirdPartyDir + "/Kenney_UIPack";
        private const string GameIcons = GeneratedPaths.ThirdPartyDir + "/Kenney_GameIcons";
        private const string Ambience = GeneratedPaths.ThirdPartyDir + "/OpenGameArt_ParkAmbience/" + UiAssetImport.AmbienceFile;

        private struct SoundSpec
        {
            public UiSound Sound;
            public float Volume;
            public string[] Files;
        }

        private static readonly SoundSpec[] SoundSpecs =
        {
            new SoundSpec { Sound = UiSound.Click, Volume = 0.55f, Files = new[] { "Kenney_UIAudio/click1.ogg", "Kenney_UIAudio/click2.ogg" } },
            new SoundSpec { Sound = UiSound.Open, Volume = 0.5f, Files = new[] { "Kenney_InterfaceSounds/open_001.ogg" } },
            new SoundSpec { Sound = UiSound.Close, Volume = 0.5f, Files = new[] { "Kenney_InterfaceSounds/close_001.ogg" } },
            new SoundSpec { Sound = UiSound.Place, Volume = 0.8f, Files = new[] { "Kenney_ImpactSounds/impactWood_light_000.ogg", "Kenney_ImpactSounds/impactWood_light_001.ogg", "Kenney_ImpactSounds/impactWood_light_002.ogg", "Kenney_ImpactSounds/impactSoft_medium_000.ogg" } },
            new SoundSpec { Sound = UiSound.Rotate, Volume = 0.6f, Files = new[] { "Kenney_InterfaceSounds/tick_001.ogg", "Kenney_InterfaceSounds/tick_002.ogg" } },
            new SoundSpec { Sound = UiSound.Sell, Volume = 0.8f, Files = new[] { "Kenney_InterfaceSounds/drop_003.ogg" } },
            new SoundSpec { Sound = UiSound.Error, Volume = 0.55f, Files = new[] { "Kenney_InterfaceSounds/error_004.ogg" } },
            new SoundSpec { Sound = UiSound.Notify, Volume = 0.45f, Files = new[] { "Kenney_InterfaceSounds/bong_001.ogg" } },
            new SoundSpec { Sound = UiSound.Coin, Volume = 0.6f, Files = new[] { "Kenney_InterfaceSounds/confirmation_003.ogg" } },
            new SoundSpec { Sound = UiSound.Select, Volume = 0.55f, Files = new[] { "Kenney_InterfaceSounds/select_001.ogg", "Kenney_InterfaceSounds/select_002.ogg" } },
        };

        /// <summary>Builds everything (see the class summary). Throws when the prefab cannot be written.</summary>
        public static void Build()
        {
            EnsureFolder(GeneratedPaths.UIDir);
            EnsureFolder(UiAssetImport.SpritesDir);
            EnsureFolder(UiAssetImport.AudioDir);

            EnsureTmpEssentials();

            var spriteJobs = new List<KeyValuePair<string, string>>(); // key → destination asset path
            int copied = 0;
            foreach (string key in SpriteKeys())
            {
                string source = SourceForKey(key);
                if (source == null) { HLLog.Warn("UIBuilder: no source rule for sprite key '" + key + "'"); continue; }
                string dest = UiAssetImport.SpritesDir + "/" + key.Replace('/', '_') + ".png";
                if (CopyIfChanged(source, dest)) copied++;
                spriteJobs.Add(new KeyValuePair<string, string>(key, dest));
            }

            var soundJobs = new List<KeyValuePair<SoundSpec, List<string>>>();
            foreach (var spec in SoundSpecs)
            {
                var dests = new List<string>();
                foreach (string file in spec.Files)
                {
                    string source = GeneratedPaths.ThirdPartyDir + "/" + file;
                    string dest = UiAssetImport.AudioDir + "/" + file.Replace('/', '_');
                    if (CopyIfChanged(source, dest)) copied++;
                    dests.Add(dest);
                }
                soundJobs.Add(new KeyValuePair<SoundSpec, List<string>>(spec, dests));
            }
            string ambienceDest = UiAssetImport.AudioDir + "/" + UiAssetImport.AmbienceFile;
            if (CopyIfChanged(Ambience, ambienceDest)) copied++;

            if (copied > 0) AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Reconfigure(spriteJobs, soundJobs, ambienceDest);

            // ---------------------------------------------------------------- skin
            var spriteEntries = new List<UiSkin.SpriteEntry>();
            int missingSprites = 0;
            foreach (var job in spriteJobs)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(job.Value);
                if (sprite == null) { missingSprites++; HLLog.Warn("UIBuilder: sprite missing after import: " + job.Value); continue; }
                spriteEntries.Add(new UiSkin.SpriteEntry { Key = job.Key, Sprite = sprite });
            }

            var soundEntries = new List<UiSkin.SoundEntry>();
            int missingSounds = 0;
            foreach (var job in soundJobs)
            {
                var clips = new List<AudioClip>();
                foreach (string dest in job.Value)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(dest);
                    if (clip != null) clips.Add(clip);
                    else { missingSounds++; HLLog.Warn("UIBuilder: sound missing after import: " + dest); }
                }
                if (clips.Count > 0) soundEntries.Add(new UiSkin.SoundEntry { Sound = job.Key.Sound, Volume = job.Key.Volume, Clips = clips.ToArray() });
            }
            var ambienceClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ambienceDest);
            if (ambienceClip == null) HLLog.Warn("UIBuilder: ambience clip missing: " + ambienceDest);

            TMP_FontAsset font = FindFont();

            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(SkinPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<UiSkin>();
                AssetDatabase.CreateAsset(skin, SkinPath);
            }
            skin.Configure(spriteEntries, soundEntries, ambienceClip, font);
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();

            // ---------------------------------------------------------------- prefab
            var go = new GameObject("UIRoot");
            try
            {
                go.layer = Layers.UI;
                var root = go.AddComponent<UIRoot>();
                root.SetSkin(skin);
                bool ok;
                PrefabUtility.SaveAsPrefabAsset(go, GeneratedPaths.UIRootPrefab, out ok);
                if (!ok) throw new InvalidOperationException("could not save " + GeneratedPaths.UIRootPrefab);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets();

            HLLog.Info("UIBuilder: " + spriteEntries.Count + " sprites, " + soundEntries.Count + " UI sounds, ambience "
                + (ambienceClip != null ? "yes" : "NO") + ", font " + (font != null ? font.name : "TMP default (resolved at runtime)")
                + (missingSprites + missingSounds > 0 ? ", missing: " + missingSprites + " sprites, " + missingSounds + " sounds" : string.Empty));
            if (spriteEntries.Count == 0) throw new InvalidOperationException("no UI sprites could be imported (Kenney packs missing under " + GeneratedPaths.ThirdPartyDir + ")");
        }

        /// <summary>Every sprite key the runtime asks for (the public string constants of <see cref="UiSprites"/>).</summary>
        public static IEnumerable<string> SpriteKeys()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (FieldInfo f in typeof(UiSprites).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!f.IsLiteral || f.FieldType != typeof(string)) continue;
                string key = (string)f.GetRawConstantValue();
                if (!string.IsNullOrEmpty(key) && seen.Add(key)) yield return key;
            }
        }

        /// <summary>Third-party source file of a sprite key ("grey/x" → Kenney_UIPack/Grey/x.png, "icon/x" → Kenney_GameIcons/x.png).</summary>
        public static string SourceForKey(string key)
        {
            int slash = key.IndexOf('/');
            if (slash <= 0) return null;
            string folder = key.Substring(0, slash);
            string name = key.Substring(slash + 1) + ".png";
            switch (folder)
            {
                case "grey": return UiPack + "/Grey/" + name;
                case "blue": return UiPack + "/Blue/" + name;
                case "green": return UiPack + "/Green/" + name;
                case "red": return UiPack + "/Red/" + name;
                case "yellow": return UiPack + "/Yellow/" + name;
                case "extra": return UiPack + "/Extra/" + name;
                case "icon": return GameIcons + "/" + name;
                default: return null;
            }
        }

        private static void Reconfigure(List<KeyValuePair<string, string>> sprites, List<KeyValuePair<SoundSpec, List<string>>> sounds, string ambience)
        {
            foreach (var job in sprites)
            {
                var importer = AssetImporter.GetAtPath(job.Value) as TextureImporter;
                if (importer != null && UiAssetImport.ConfigureSprite(importer, job.Value)) importer.SaveAndReimport();
            }
            var audioPaths = new List<string>();
            foreach (var job in sounds) audioPaths.AddRange(job.Value);
            audioPaths.Add(ambience);
            foreach (string path in audioPaths)
            {
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer != null && UiAssetImport.ConfigureAudio(importer, path)) importer.SaveAndReimport();
            }
        }

        /// <summary>Copies a project file when the destination is missing or differs in size; returns true when copied.</summary>
        private static bool CopyIfChanged(string sourceAssetPath, string destAssetPath)
        {
            string src = Path.GetFullPath(sourceAssetPath);
            string dst = Path.GetFullPath(destAssetPath);
            if (!File.Exists(src))
            {
                HLLog.Warn("UIBuilder: source file missing: " + sourceAssetPath);
                return false;
            }
            if (File.Exists(dst) && new FileInfo(dst).Length == new FileInfo(src).Length) return false;
            File.Copy(src, dst, true);
            return true;
        }

        private static void EnsureTmpEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) return;
            HLLog.Info("UIBuilder: importing TextMeshPro Essential Resources");
            // Package.Import (TMP's importer) is queued and never runs inside a batch-mode executeMethod, so the
            // .unitypackage (a gzip tar of guid/asset, guid/asset.meta, guid/pathname) is unpacked directly (GUIDs kept).
            var ugui = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            string package = Path.Combine(ugui != null ? ugui.resolvedPath : Path.GetFullPath("Packages/com.unity.ugui"),
                "Package Resources", "TMP Essential Resources.unitypackage");
            int written = 0;
            if (File.Exists(package))
            {
                try { written = UnpackUnityPackage(package); }
                catch (Exception ex) { HLLog.Warn("UIBuilder: unpacking TMP Essential Resources failed: " + ex.Message); }
            }
            if (written == 0) TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (written > 0) HLLog.Info("UIBuilder: TMP Essential Resources unpacked (" + written + " files)");
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
                HLLog.Warn("UIBuilder: TMP Essential Resources are not available yet (the package import may finish after this step); run BuildAll again so the skin references the TMP font");
        }

        /// <summary>Writes the assets of a .unitypackage into the project (existing files are kept). Returns files written.</summary>
        private static int UnpackUnityPackage(string packagePath)
        {
            var entries = new Dictionary<string, Dictionary<string, byte[]>>();
            using (var file = File.OpenRead(packagePath))
            using (var gz = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress))
            {
                var header = new byte[512];
                string longName = null;
                while (ReadFully(gz, header, 512))
                {
                    if (header[0] == 0) break;
                    string name = longName ?? TarString(header, 0, 100);
                    longName = null;
                    string prefix = TarString(header, 345, 155);
                    if (prefix.Length > 0 && name.IndexOf('/') < 0) name = prefix + "/" + name;
                    long size = Convert.ToInt64(TarString(header, 124, 12).Trim().Length == 0 ? "0" : TarString(header, 124, 12).Trim(), 8);
                    char type = (char)header[156];
                    var data = new byte[size];
                    if (size > 0 && !ReadFully(gz, data, (int)size)) throw new IOException("truncated package");
                    long pad = (512 - size % 512) % 512;
                    if (pad > 0) ReadFully(gz, new byte[pad], (int)pad);
                    if (type == 'L') { longName = System.Text.Encoding.UTF8.GetString(data).TrimEnd('\0'); continue; }
                    if (type != '0' && type != '\0') continue;
                    if (name.StartsWith("./")) name = name.Substring(2);
                    int slash = name.IndexOf('/');
                    if (slash <= 0) continue;
                    string guid = name.Substring(0, slash), part = name.Substring(slash + 1);
                    Dictionary<string, byte[]> e;
                    if (!entries.TryGetValue(guid, out e)) { e = new Dictionary<string, byte[]>(); entries[guid] = e; }
                    e[part] = data;
                }
            }
            string projectRoot = Path.GetFullPath(".");
            int written = 0;
            foreach (Dictionary<string, byte[]> e in entries.Values)
            {
                byte[] pathBytes;
                if (!e.TryGetValue("pathname", out pathBytes)) continue;
                string rel = System.Text.Encoding.UTF8.GetString(pathBytes).Split('\n')[0].Trim();
                if (!rel.StartsWith("Assets/") || rel.Contains("..")) continue;
                string full = Path.Combine(projectRoot, rel);
                byte[] asset, meta;
                if (e.TryGetValue("asset", out asset))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(full));
                    if (!File.Exists(full)) { File.WriteAllBytes(full, asset); written++; }
                }
                else Directory.CreateDirectory(full);
                if (e.TryGetValue("asset.meta", out meta) && !File.Exists(full + ".meta")) File.WriteAllBytes(full + ".meta", meta);
            }
            return written;
        }

        private static bool ReadFully(Stream s, byte[] buffer, int count)
        {
            int read = 0;
            while (read < count)
            {
                int n = s.Read(buffer, read, count - read);
                if (n <= 0) return false;
                read += n;
            }
            return true;
        }

        private static string TarString(byte[] header, int offset, int length)
        {
            int end = offset;
            while (end < offset + length && header[end] != 0) end++;
            return System.Text.Encoding.ASCII.GetString(header, offset, end - offset);
        }

        private static TMP_FontAsset FindFont()
        {
            foreach (string guid in AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (font != null && font.name == "LiberationSans SDF") return font;
            }
            HLLog.Warn("UIBuilder: LiberationSans SDF not found; the HUD uses TMP's default font asset at runtime");
            return null;
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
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
