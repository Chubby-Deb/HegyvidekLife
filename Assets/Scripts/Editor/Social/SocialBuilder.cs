using System;
using System.Collections.Generic;
using System.IO;
using HL.Contracts;
using HL.EditorTools.Social;
using HL.Game.Social;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools
{
    /// <summary>
    /// M4 builder (<see cref="BuilderNames.Social"/>), run by M9's ProjectBuilder.BuildAll through ModuleBuildRunner.
    /// Idempotent: every output is overwritten in place (same paths, so GUIDs are kept).
    /// <list type="number">
    /// <item>Copies the CC0 emote/icon pictures named by <see cref="IconMap"/> from <c>Assets/ThirdParty/</c> into
    /// <see cref="SocialIconImport.IconsFolder"/> (same relative paths) and imports them as sprites
    /// (<see cref="SocialIconImport.Configure"/>, also applied on first import by <see cref="SocialIconPostprocessor"/>).</item>
    /// <item>Cuts the empty Kenney speech balloon into a 9-sliced body and a tail (<see cref="SocialIconImport.FramesFolder"/>).</item>
    /// <item>Writes <c>IconLibrary.asset</c> (every key of <see cref="IconKeys.AddAll"/>, verified) with the bubble art.</item>
    /// <item>Saves <c>Bubbles/Speech.prefab</c>, <c>Reaction.prefab</c>, <c>Thought.prefab</c> built by
    /// <see cref="BubbleFactory"/>, and <see cref="GeneratedPaths.SocialRootPrefab"/>.</item>
    /// </list>
    /// Never opens or saves scenes.
    /// </summary>
    public static class SocialBuilder
    {
        /// <summary>Generated icon library asset.</summary>
        public const string IconLibraryPath = GeneratedPaths.SocialDir + "/IconLibrary.asset";
        /// <summary>Folder of the bubble prefabs.</summary>
        public const string BubblesFolder = GeneratedPaths.SocialDir + "/Bubbles";
        /// <summary>Speech bubble prefab.</summary>
        public const string SpeechPrefabPath = BubblesFolder + "/Speech.prefab";
        /// <summary>Reaction bubble prefab.</summary>
        public const string ReactionPrefabPath = BubblesFolder + "/Reaction.prefab";
        /// <summary>Thought bubble prefab.</summary>
        public const string ThoughtPrefabPath = BubblesFolder + "/Thought.prefab";

        /// <summary>Speech blip clips (docs/ASSETS.md section 4), relative to <see cref="GeneratedPaths.ThirdPartyDir"/>.</summary>
        private static readonly string[] BlipClipFiles =
        {
            "Kenney_InterfaceSounds/pluck_001.ogg",
            "Kenney_InterfaceSounds/pluck_002.ogg",
            "Kenney_InterfaceSounds/question_001.ogg",
            "Kenney_InterfaceSounds/question_002.ogg",
            "Kenney_InterfaceSounds/question_003.ogg",
            "Kenney_InterfaceSounds/question_004.ogg",
            "Kenney_InterfaceSounds/glass_001.ogg",
            "Kenney_InterfaceSounds/glass_002.ogg",
            "Kenney_InterfaceSounds/glass_003.ogg",
        };

        // Crop rectangles in the 32×38 empty balloon, in texture coordinates (origin bottom-left, as Texture2D.LoadImage
        // returns them): the circle is the top 32×32, the tail the bottom-centre 12×8 (it overlaps the circle by 2 px so
        // the tail joins the body seamlessly when it is drawn over the body's bottom border).
        private static readonly RectInt BodyCrop = new RectInt(0, 6, 32, 32);
        private static readonly RectInt TailCrop = new RectInt(10, 0, 12, 8);

        [MenuItem("Hegyvidek Life/Builders/Social (M4)")]
        private static void BuildFromMenu()
        {
            Build();
        }

        /// <summary>Builds every M4 asset. Logs and returns on a fatal problem; never throws for missing optional input.</summary>
        public static void Build()
        {
            HLLog.Info("SocialBuilder: start");
            ModuleBuildRunner.EnsureFolder(GeneratedPaths.SocialDir);
            ModuleBuildRunner.EnsureFolder(SocialIconImport.IconsFolder);
            ModuleBuildRunner.EnsureFolder(SocialIconImport.FramesFolder);
            ModuleBuildRunner.EnsureFolder(BubblesFolder);

            Dictionary<string, string> keyToSource = IconMap.Build();

            // every source picture the library needs: the keyed icons, the thought cloud, the reaction balloons
            var sources = new List<string>(keyToSource.Count + 16);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in keyToSource) AddUnique(sources, seen, pair.Value);
            AddUnique(sources, seen, IconMap.ThoughtCloud);
            ReactionType[] reactions = (ReactionType[])Enum.GetValues(typeof(ReactionType));
            for (int i = 0; i < reactions.Length; i++) AddUnique(sources, seen, IconMap.ReactionBalloon(reactions[i]));

            var copied = new Dictionary<string, string>(sources.Count, StringComparer.Ordinal); // source → generated path
            var written = new List<string>(sources.Count + 2);
            foreach (string source in sources)
            {
                string target = CopyIcon(source, written);
                if (target != null) copied[source] = target;
            }
            bool framesOk = CutSpeechFrames(written);

            ImportAll(written);
            var allGenerated = new List<string>(copied.Values);
            if (framesOk)
            {
                allGenerated.Add(SocialIconImport.SpeechBodyPath);
                allGenerated.Add(SocialIconImport.SpeechTailPath);
            }
            EnforceImportSettings(allGenerated);

            IconLibrary library = BuildLibrary(keyToSource, copied, reactions, framesOk);
            if (library == null) return;

            SpeechBubble speech = SavePrefab(BubbleFactory.CreateSpeech(library), SpeechPrefabPath);
            ReactionBubble reaction = SavePrefab(BubbleFactory.CreateReaction(library), ReactionPrefabPath);
            ThoughtBubble thought = SavePrefab(BubbleFactory.CreateThought(library), ThoughtPrefabPath);

            AudioClip[] blips = LoadBlips();
            TMP_FontAsset font = FindBubbleFont();
            SaveRoot(library, speech, reaction, thought, blips, font);

            AssetDatabase.SaveAssets();
            HLLog.Info("SocialBuilder: done (" + library.Count + " icon keys, " + copied.Count + " pictures, "
                + blips.Length + " blip clips, bubble font " + (font != null ? font.name : "TMP default / built-in") + ")");
        }

        private static void AddUnique(List<string> list, HashSet<string> seen, string value)
        {
            if (!string.IsNullOrEmpty(value) && seen.Add(value)) list.Add(value);
        }

        // ---------------------------------------------------------------- files

        private static string ProjectRoot
        {
            get { return Path.GetDirectoryName(Application.dataPath); }
        }

        private static string ToDisk(string assetPath)
        {
            return Path.Combine(ProjectRoot, assetPath);
        }

        /// <summary>Copies one source picture (relative to ThirdParty) unless an identical copy exists. Returns the asset path.</summary>
        private static string CopyIcon(string relativeSource, List<string> written)
        {
            string sourceAsset = GeneratedPaths.ThirdPartyDir + "/" + relativeSource;
            string targetAsset = SocialIconImport.IconsFolder + "/" + relativeSource;
            string sourceDisk = ToDisk(sourceAsset);
            if (!File.Exists(sourceDisk))
            {
                HLLog.Error("SocialBuilder: icon source missing: " + sourceAsset + " (see docs/ASSETS.md section 3)");
                return File.Exists(ToDisk(targetAsset)) ? targetAsset : null;
            }
            string folder = targetAsset.Substring(0, targetAsset.LastIndexOf('/'));
            ModuleBuildRunner.EnsureFolder(folder);
            byte[] bytes = File.ReadAllBytes(sourceDisk);
            if (WriteIfChanged(targetAsset, bytes)) written.Add(targetAsset);
            return targetAsset;
        }

        /// <summary>Writes bytes to the asset path only when the file is missing or differs (keeps imports to a minimum).</summary>
        private static bool WriteIfChanged(string assetPath, byte[] bytes)
        {
            string disk = ToDisk(assetPath);
            if (File.Exists(disk))
            {
                byte[] old = File.ReadAllBytes(disk);
                if (SameBytes(old, bytes)) return false;
            }
            File.WriteAllBytes(disk, bytes);
            return true;
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>Cuts the empty Kenney speech balloon into body and tail PNGs. Returns false when it cannot.</summary>
        private static bool CutSpeechFrames(List<string> written)
        {
            string sourceAsset = GeneratedPaths.ThirdPartyDir + "/" + IconMap.SpeechBalloon;
            string sourceDisk = ToDisk(sourceAsset);
            if (!File.Exists(sourceDisk))
            {
                HLLog.Error("SocialBuilder: speech balloon source missing: " + sourceAsset + "; speech bubbles use a plain panel");
                return File.Exists(ToDisk(SocialIconImport.SpeechBodyPath)) && File.Exists(ToDisk(SocialIconImport.SpeechTailPath));
            }

            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(sourceDisk), false))
                {
                    HLLog.Error("SocialBuilder: could not decode " + sourceAsset);
                    return false;
                }
                if (source.width < BodyCrop.xMax || source.height < BodyCrop.yMax || source.width < TailCrop.xMax)
                {
                    HLLog.Error("SocialBuilder: " + sourceAsset + " is " + source.width + "×" + source.height
                        + ", expected 32×38 (docs/ASSETS.md); speech bubbles use a plain panel");
                    return false;
                }
                if (WriteIfChanged(SocialIconImport.SpeechBodyPath, Crop(source, BodyCrop))) written.Add(SocialIconImport.SpeechBodyPath);
                if (WriteIfChanged(SocialIconImport.SpeechTailPath, Crop(source, TailCrop))) written.Add(SocialIconImport.SpeechTailPath);
                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
            }
        }

        private static byte[] Crop(Texture2D source, RectInt rect)
        {
            Color32[] all = source.GetPixels32();
            var pixels = new Color32[rect.width * rect.height];
            for (int y = 0; y < rect.height; y++)
                for (int x = 0; x < rect.width; x++)
                    pixels[y * rect.width + x] = all[(rect.y + y) * source.width + rect.x + x];
            var cut = new Texture2D(rect.width, rect.height, TextureFormat.RGBA32, false);
            try
            {
                cut.SetPixels32(pixels);
                cut.Apply(false, false);
                return cut.EncodeToPNG();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cut);
            }
        }

        // ---------------------------------------------------------------- import

        private static void ImportAll(List<string> assetPaths)
        {
            if (assetPaths.Count == 0) return;
            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < assetPaths.Count; i++)
                    AssetDatabase.ImportAsset(assetPaths[i], ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        /// <summary>Re-checks the importer of every generated picture (covers copies imported before the postprocessor existed).</summary>
        private static void EnforceImportSettings(List<string> assetPaths)
        {
            var fix = new List<string>();
            for (int i = 0; i < assetPaths.Count; i++)
            {
                var importer = AssetImporter.GetAtPath(assetPaths[i]) as TextureImporter;
                if (importer == null)
                {
                    HLLog.Error("SocialBuilder: no texture importer for " + assetPaths[i]);
                    continue;
                }
                if (SocialIconImport.Configure(importer, assetPaths[i])) fix.Add(assetPaths[i]);
            }
            if (fix.Count == 0) return;
            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < fix.Count; i++)
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(fix[i]);
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            HLLog.Info("SocialBuilder: fixed import settings of " + fix.Count + " pictures");
        }

        private static Sprite LoadSprite(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null) HLLog.Error("SocialBuilder: " + assetPath + " did not import as a sprite");
            return sprite;
        }

        // ---------------------------------------------------------------- library

        private static IconLibrary BuildLibrary(Dictionary<string, string> keyToSource, Dictionary<string, string> copied,
            ReactionType[] reactions, bool framesOk)
        {
            var spriteCache = new Dictionary<string, Sprite>(copied.Count, StringComparer.Ordinal);
            Func<string, Sprite> spriteOfSource = source =>
            {
                Sprite s;
                if (spriteCache.TryGetValue(source, out s)) return s;
                string generated;
                s = copied.TryGetValue(source, out generated) ? LoadSprite(generated) : null;
                spriteCache[source] = s;
                return s;
            };

            var keys = new List<string>(200);
            IconKeys.AddAll(keys);
            var entries = new List<IconLibrary.Entry>(keys.Count);
            var missing = new List<string>();
            var added = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                if (!added.Add(key)) continue;
                string source;
                Sprite sprite = keyToSource.TryGetValue(key, out source) ? spriteOfSource(source) : null;
                if (sprite == null) { missing.Add(key); continue; }
                entries.Add(new IconLibrary.Entry { Key = key, Sprite = sprite });
            }

            string fallbackSource;
            Sprite fallback = keyToSource.TryGetValue(IconKeys.Fallback, out fallbackSource) ? spriteOfSource(fallbackSource) : null;
            Sprite body = framesOk ? LoadSprite(SocialIconImport.SpeechBodyPath) : null;
            Sprite tail = framesOk ? LoadSprite(SocialIconImport.SpeechTailPath) : null;
            Sprite cloud = spriteOfSource(IconMap.ThoughtCloud);

            int balloonCount = 0;
            for (int i = 0; i < reactions.Length; i++) balloonCount = Mathf.Max(balloonCount, (int)reactions[i] + 1);
            var balloons = new Sprite[balloonCount];
            for (int i = 0; i < reactions.Length; i++)
            {
                Sprite balloon = spriteOfSource(IconMap.ReactionBalloon(reactions[i]));
                if (balloon == null) HLLog.Warn("SocialBuilder: no reaction balloon for " + reactions[i] + "; the plain reaction icon is used");
                balloons[(int)reactions[i]] = balloon;
            }

            IconLibrary library = AssetDatabase.LoadAssetAtPath<IconLibrary>(IconLibraryPath);
            if (library == null)
            {
                if (File.Exists(ToDisk(IconLibraryPath)))
                {
                    HLLog.Error("SocialBuilder: " + IconLibraryPath + " exists but is not an IconLibrary; it is replaced");
                    AssetDatabase.DeleteAsset(IconLibraryPath);
                }
                library = ScriptableObject.CreateInstance<IconLibrary>();
                library.name = "IconLibrary";
                AssetDatabase.CreateAsset(library, IconLibraryPath);
            }
            library.SetContent(entries, fallback, body, tail, cloud, balloons);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssetIfDirty(library);

            // verification (ARCHITECTURE M4: every key of IconKeys.AddAll)
            if (missing.Count > 0)
                HLLog.Error("SocialBuilder: " + missing.Count + " icon keys have no sprite and show the fallback: " + string.Join(", ", missing));
            int unresolved = 0;
            for (int i = 0; i < keys.Count; i++) if (!library.Contains(keys[i])) unresolved++;
            if (fallback == null) HLLog.Error("SocialBuilder: the fallback icon is missing; the run-time generated circle is used");
            if (body == null || tail == null) HLLog.Error("SocialBuilder: speech balloon frames missing; speech bubbles use a plain panel");
            if (cloud == null) HLLog.Error("SocialBuilder: thought cloud missing; thought bubbles show a plain panel");
            if (unresolved == 0 && fallback != null && body != null && tail != null && cloud != null)
                HLLog.Info("SocialBuilder: IconLibrary verified, all " + added.Count + " keys resolve to their own sprite");
            return library;
        }

        // ---------------------------------------------------------------- prefabs

        private static T SavePrefab<T>(T view, string path) where T : BubbleView
        {
            if (view == null)
            {
                HLLog.Error("SocialBuilder: BubbleFactory returned nothing for " + path);
                return null;
            }
            GameObject go = view.gameObject;
            try
            {
                bool ok;
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path, out ok);
                if (!ok || saved == null)
                {
                    HLLog.Error("SocialBuilder: could not save " + path);
                    return null;
                }
                return saved.GetComponent<T>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static AudioClip[] LoadBlips()
        {
            var clips = new List<AudioClip>(BlipClipFiles.Length);
            for (int i = 0; i < BlipClipFiles.Length; i++)
            {
                string path = GeneratedPaths.ThirdPartyDir + "/" + BlipClipFiles[i];
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) clips.Add(clip);
                else HLLog.Warn("SocialBuilder: speech blip clip missing: " + path);
            }
            if (clips.Count == 0) HLLog.Warn("SocialBuilder: no speech blip clips; conversations are silent");
            return clips.ToArray();
        }

        /// <summary>
        /// The TMP font asset M8's UIBuilder generates (it runs after this builder, so the first BuildAll finds none and
        /// bubbles use TMP's default font; the second run links it). Prefers a name containing "Body" or "Narrow".
        /// </summary>
        private static TMP_FontAsset FindBubbleFont()
        {
            if (!AssetDatabase.IsValidFolder(GeneratedPaths.UIDir)) return null;
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { GeneratedPaths.UIDir });
            TMP_FontAsset best = null;
            for (int i = 0; i < guids.Length; i++)
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (font == null) continue;
                bool preferred = font.name.IndexOf("Body", StringComparison.OrdinalIgnoreCase) >= 0
                    || font.name.IndexOf("Narrow", StringComparison.OrdinalIgnoreCase) >= 0;
                if (best == null || preferred) best = font;
                if (preferred) break;
            }
            return best;
        }

        private static void SaveRoot(IconLibrary library, SpeechBubble speech, ReactionBubble reaction, ThoughtBubble thought,
            AudioClip[] blips, TMP_FontAsset font)
        {
            var go = new GameObject("SocialRoot");
            try
            {
                go.layer = Layers.Bubbles;
                var root = go.AddComponent<SocialRoot>();
                go.AddComponent<BubbleManager>();
                go.AddComponent<ConversationChoreographer>();
                go.AddComponent<SpeechBlips>();
                go.AddComponent<SocialEncounters>();
                root.Configure(library, speech, reaction, thought, blips, font);
                bool ok;
                PrefabUtility.SaveAsPrefabAsset(go, GeneratedPaths.SocialRootPrefab, out ok);
                if (!ok) HLLog.Error("SocialBuilder: could not save " + GeneratedPaths.SocialRootPrefab);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
