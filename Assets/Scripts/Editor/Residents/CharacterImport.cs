using System;
using System.Collections.Generic;
using HL.Contracts;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools.Residents
{
    /// <summary>One animation clip to keep from a Quaternius UAL take (docs/ASSETS.md §1.5).</summary>
    internal struct ClipSpec
    {
        public string Name;
        public string Take;
        public bool Loop;
        public bool SingleFrame;

        public ClipSpec(string name, string take, bool loop, bool singleFrame = false)
        {
            Name = name;
            Take = take;
            Loop = loop;
            SingleFrame = singleFrame;
        }
    }

    /// <summary>
    /// Importer set-up of the CC0 character pack (docs/ASSETS.md §1.6): the Kenney body as a Humanoid at 1.75 m with an
    /// explicit bone map, the skin textures, and the Quaternius clips (Humanoid, in place, loop flags, root baked into the pose).
    /// Every step only changes and reimports what differs, so running it again is cheap and keeps GUIDs.
    /// </summary>
    internal static class CharacterImport
    {
        public const string KenneyModel = "Assets/ThirdParty/Kenney_AnimatedCharacters/Model/characterMedium.fbx";
        public const string KenneyIdle = "Assets/ThirdParty/Kenney_AnimatedCharacters/Animations/idle.fbx";
        public const string KenneyRun = "Assets/ThirdParty/Kenney_AnimatedCharacters/Animations/run.fbx";
        public const string SkinsDir = "Assets/ThirdParty/Kenney_AnimatedCharacters/Skins";
        public const string Ual1 = "Assets/ThirdParty/Quaternius_UAL/UAL1_Standard.fbx";
        public const string Ual2 = "Assets/ThirdParty/Quaternius_UAL/UAL2_Standard.fbx";
        /// <summary>Kenney file facts used when the renderer bounds cannot be measured (ASSETS §1.4).</summary>
        private const float KenneyFileHeight = 3.765f;
        private const float KenneyFileHeadBone = 2.70f;

        // human bone name → rig bone name
        private static readonly string[,] KenneyMap =
        {
            { "Hips", "Hips" }, { "Spine", "Spine" }, { "Chest", "Chest" }, { "UpperChest", "UpperChest" }, { "Neck", "Neck" }, { "Head", "Head" },
            { "LeftShoulder", "LeftShoulder" }, { "LeftUpperArm", "LeftArm" }, { "LeftLowerArm", "LeftForeArm" }, { "LeftHand", "LeftHand" },
            { "RightShoulder", "RightShoulder" }, { "RightUpperArm", "RightArm" }, { "RightLowerArm", "RightForeArm" }, { "RightHand", "RightHand" },
            { "LeftUpperLeg", "LeftUpLeg" }, { "LeftLowerLeg", "LeftLeg" }, { "LeftFoot", "LeftFoot" }, { "LeftToes", "LeftToes" },
            { "RightUpperLeg", "RightUpLeg" }, { "RightLowerLeg", "RightLeg" }, { "RightFoot", "RightFoot" }, { "RightToes", "RightToes" }
        };

        private static readonly string[,] UalMap =
        {
            { "Hips", "pelvis" }, { "Spine", "spine_01" }, { "Chest", "spine_02" }, { "UpperChest", "spine_03" }, { "Neck", "neck_01" }, { "Head", "Head" },
            { "LeftShoulder", "clavicle_l" }, { "LeftUpperArm", "upperarm_l" }, { "LeftLowerArm", "lowerarm_l" }, { "LeftHand", "hand_l" },
            { "RightShoulder", "clavicle_r" }, { "RightUpperArm", "upperarm_r" }, { "RightLowerArm", "lowerarm_r" }, { "RightHand", "hand_r" },
            { "LeftUpperLeg", "thigh_l" }, { "LeftLowerLeg", "calf_l" }, { "LeftFoot", "foot_l" }, { "LeftToes", "ball_l" },
            { "RightUpperLeg", "thigh_r" }, { "RightLowerLeg", "calf_r" }, { "RightFoot", "foot_r" }, { "RightToes", "ball_r" }
        };

        private static readonly HashSet<string> RequiredHumanBones = new HashSet<string>
        {
            "Hips", "Spine", "Head", "LeftUpperArm", "LeftLowerArm", "LeftHand", "RightUpperArm", "RightLowerArm", "RightHand",
            "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "RightUpperLeg", "RightLowerLeg", "RightFoot"
        };

        private static ModelImporter GetModelImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new InvalidOperationException(HLLog.Prefix + "missing model " + path + " (see docs/ASSETS.md)");
            return importer;
        }

        // ------------------------------------------------------------------ Kenney body

        /// <summary>Configures characterMedium.fbx as a 1.75 m Humanoid with the bone map of ASSETS §1.4 and returns its avatar.</summary>
        public static Avatar ConfigureKenneyModel()
        {
            ModelImporter importer = GetModelImporter(KenneyModel);
            bool dirty = false;
            if (importer.animationType != ModelImporterAnimationType.Human) { importer.animationType = ModelImporterAnimationType.Human; dirty = true; }
            if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; dirty = true; }
            if (importer.importAnimation) { importer.importAnimation = false; dirty = true; }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None) { importer.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }
            if (importer.importBlendShapes) { importer.importBlendShapes = false; dirty = true; }
            if (importer.importCameras) { importer.importCameras = false; dirty = true; }
            if (importer.importLights) { importer.importLights = false; dirty = true; }
            if (importer.optimizeGameObjects) { importer.optimizeGameObjects = false; dirty = true; } // bones are needed for the head anchor
            if (dirty) importer.SaveAndReimport();

            // scale to the target height (measured, not assumed)
            for (int pass = 0; pass < 2; pass++)
            {
                float height = MeasureModelHeight(KenneyModel);
                if (height <= 0.01f) break;
                float wanted = importer.globalScale * GameConstants.ResidentHeight / height;
                if (Mathf.Abs(wanted - importer.globalScale) / importer.globalScale < 0.01f) break;
                importer.globalScale = wanted;
                importer.SaveAndReimport();
            }

            EnsureBoneMap(importer, KenneyModel, KenneyMap, true);
            Avatar avatar = LoadAvatar(KenneyModel);
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                throw new InvalidOperationException(HLLog.Prefix + "characterMedium.fbx did not produce a valid humanoid avatar");

            // The stored T-pose skeleton can go stale (it is kept across re-imports while globalScale changes): the avatar
            // then gets a wrong human scale (74.7 instead of ~0.6) and every humanoid pose throws the body tens of metres
            // up and stretches it. Measure it; when it is off, let Unity rebuild the skeleton from the current import.
            float humanScale = MeasureHumanScale(KenneyModel, avatar);
            if (!(humanScale > 0.2f && humanScale < 3f))
            {
                HLLog.Warn("ResidentsBuilder: Kenney avatar human scale " + humanScale + " is wrong; regenerating its skeleton");
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.SaveAndReimport();
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                HumanDescription fresh = importer.humanDescription;
                fresh.skeleton = new SkeletonBone[0];
                fresh.human = new HumanBone[0];
                importer.humanDescription = fresh;
                importer.SaveAndReimport();
                EnsureBoneMap(importer, KenneyModel, KenneyMap, true);
                avatar = LoadAvatar(KenneyModel);
                if (avatar == null || !avatar.isValid || !avatar.isHuman)
                    throw new InvalidOperationException(HLLog.Prefix + "characterMedium.fbx did not produce a valid humanoid avatar after regenerating its skeleton");
                humanScale = MeasureHumanScale(KenneyModel, avatar);
                if (!(humanScale > 0.2f && humanScale < 3f))
                    throw new InvalidOperationException(HLLog.Prefix + "characterMedium.fbx avatar human scale is still " + humanScale);
            }
            HLLog.Info("ResidentsBuilder: Kenney avatar human scale " + humanScale.ToString("0.000"));
            return avatar;
        }

        /// <summary>Animator.humanScale of the model with the given avatar (hips height in metres for a sane avatar); -1 when unknown.</summary>
        public static float MeasureHumanScale(string path, Avatar avatar)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || avatar == null) return -1f;
            var instance = UnityEngine.Object.Instantiate(asset);
            try
            {
                var animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.Rebind();
                return animator.isHuman ? animator.humanScale : -1f;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        /// <summary>Height of a model asset's renderers in its bind pose (metres, after import scale); 0 when unknown.</summary>
        public static float MeasureModelHeight(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return 0f;
            var instance = UnityEngine.Object.Instantiate(asset);
            try
            {
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                float top = BindTop(instance.transform);
                if (top > 0.01f) return top;
                Transform head = FindDeep(instance.transform, "Head");
                return head != null ? head.position.y * KenneyFileHeight / KenneyFileHeadBone : 0f;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        /// <summary>Top (world y) of every skinned mesh under <paramref name="root"/> in bind pose, relative to root.y.</summary>
        public static float BindTop(Transform root)
        {
            float top = float.MinValue;
            var renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Mesh mesh = renderers[i].sharedMesh;
                if (mesh == null) continue;
                Bounds b = mesh.bounds;
                Transform t = renderers[i].transform;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                    float y = t.TransformPoint(corner).y;
                    if (y > top) top = y;
                }
            }
            return top == float.MinValue ? 0f : top - root.position.y;
        }

        /// <summary>Depth-first search of a transform by exact name.</summary>
        public static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static Avatar LoadAvatar(string path)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                var avatar = assets[i] as Avatar;
                if (avatar != null) return avatar;
            }
            return null;
        }

        /// <summary>
        /// Makes the avatar use the given bone map. With <paramref name="force"/> the map is always enforced; otherwise only
        /// when Unity's auto-mapping produced an invalid avatar. The skeleton (T-pose) of the auto set-up is kept.
        /// </summary>
        private static void EnsureBoneMap(ModelImporter importer, string path, string[,] map, bool force)
        {
            Avatar avatar = LoadAvatar(path);
            bool valid = avatar != null && avatar.isValid && avatar.isHuman;
            if (!force && valid) return;

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new InvalidOperationException(HLLog.Prefix + "cannot load " + path);
            HumanDescription description = importer.humanDescription;
            var wanted = new List<HumanBone>();
            for (int i = 0; i < map.GetLength(0); i++)
            {
                string human = map[i, 0];
                string bone = map[i, 1];
                if (FindDeep(asset.transform, bone) == null)
                {
                    if (RequiredHumanBones.Contains(human)) throw new InvalidOperationException(HLLog.Prefix + path + " lacks required bone " + bone);
                    continue;
                }
                var hb = new HumanBone { humanName = human, boneName = bone };
                hb.limit.useDefaultValues = true;
                wanted.Add(hb);
            }

            bool skeletonFixed = FixRootNameClash(ref description, asset.name);
            if (valid && !skeletonFixed && MapMatches(description.human, wanted)) return;

            description.human = wanted.ToArray();
            if (description.skeleton == null || description.skeleton.Length == 0) description.skeleton = BuildSkeleton(asset.transform);
            FixRootNameClash(ref description, asset.name);
            importer.humanDescription = description;
            importer.SaveAndReimport();
            HLLog.Info("ResidentsBuilder: applied explicit humanoid bone map to " + path);
        }

        private static bool MapMatches(HumanBone[] current, List<HumanBone> wanted)
        {
            if (current == null) return false;
            for (int i = 0; i < wanted.Count; i++)
            {
                bool found = false;
                for (int j = 0; j < current.Length; j++)
                {
                    if (current[j].humanName == wanted[i].humanName) { found = current[j].boneName == wanted[i].boneName; break; }
                }
                if (!found) return false;
            }
            return true;
        }

        /// <summary>
        /// The Kenney FBX has a mesh node with the same name as the model ("characterMedium", scale 100) next to the
        /// armature. The avatar resolves skeleton entries by name, and that entry's ×100 scale leaked into the body
        /// measurement: humanScale became 74.7 instead of ~0.75, so every humanoid pose put the hips ~55 m above the
        /// resident and the body was stretched out of view. The mesh node is not on the bone chain, so its entry gets an
        /// identity transform (the root entry, "&lt;model&gt;(Clone)", is left as Unity expects it). Returns true when changed.
        /// </summary>
        private static bool FixRootNameClash(ref HumanDescription description, string rootName)
        {
            SkeletonBone[] skeleton = description.skeleton;
            if (skeleton == null || skeleton.Length == 0) return false;
            bool changed = false;
            // repair: Unity's avatar expects the root entry to be named "<model>(Clone)" (the parentName of the armature)
            if (skeleton[0].name == rootName) { skeleton[0].name = rootName + "(Clone)"; changed = true; }
            for (int i = 1; i < skeleton.Length; i++)
            {
                if (skeleton[i].name != rootName) continue;
                if (skeleton[i].position == Vector3.zero && skeleton[i].rotation == Quaternion.identity && skeleton[i].scale == Vector3.one) continue;
                skeleton[i].position = Vector3.zero;
                skeleton[i].rotation = Quaternion.identity;
                skeleton[i].scale = Vector3.one;
                changed = true;
            }
            if (changed) description.skeleton = skeleton;
            return changed;
        }

        private static SkeletonBone[] BuildSkeleton(Transform root)
        {
            var bones = new List<SkeletonBone>();
            AddSkeleton(root, bones);
            return bones.ToArray();
        }

        private static void AddSkeleton(Transform t, List<SkeletonBone> into)
        {
            into.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
            for (int i = 0; i < t.childCount; i++) AddSkeleton(t.GetChild(i), into);
        }

        // ------------------------------------------------------------------ skins

        /// <summary>Texture importer set-up of a skin (sRGB, 256 max, mipmaps, bilinear, clamp). Returns the texture.</summary>
        public static Texture2D ConfigureSkin(string skinName)
        {
            string path = SkinsDir + "/" + skinName + ".png";
            if (AssetImporter.GetAtPath(path) == null) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { HLLog.Warn("ResidentsBuilder: skin " + path + " not found"); return null; }
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (importer.maxTextureSize != 256) { importer.maxTextureSize = 256; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }
            if (dirty) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ clips

        /// <summary>
        /// Configures a Quaternius UAL file as Humanoid with only the listed clips and returns them by name. Missing takes
        /// are logged and skipped.
        /// </summary>
        public static Dictionary<string, AnimationClip> ConfigureClips(string path, ClipSpec[] specs)
        {
            ModelImporter importer = GetModelImporter(path);
            bool dirty = false;
            if (importer.animationType != ModelImporterAnimationType.Human) { importer.animationType = ModelImporterAnimationType.Human; dirty = true; }
            if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; dirty = true; }
            if (!importer.importAnimation) { importer.importAnimation = true; dirty = true; }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None) { importer.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
            if (importer.importBlendShapes) { importer.importBlendShapes = false; dirty = true; }
            if (importer.importCameras) { importer.importCameras = false; dirty = true; }
            if (importer.importLights) { importer.importLights = false; dirty = true; }
            if (dirty) importer.SaveAndReimport();
            EnsureBoneMap(importer, path, UalMap, false);

            ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
            var wanted = new List<ModelImporterClipAnimation>();
            for (int i = 0; i < specs.Length; i++)
            {
                ModelImporterClipAnimation take = FindTake(defaults, specs[i].Take);
                if (take == null)
                {
                    HLLog.Warn("ResidentsBuilder: take " + specs[i].Take + " not found in " + path + "; clip " + specs[i].Name + " falls back");
                    continue;
                }
                ClipSpec s = specs[i];
                wanted.Add(new ModelImporterClipAnimation
                {
                    name = s.Name,
                    takeName = take.takeName,
                    firstFrame = take.firstFrame,
                    lastFrame = s.SingleFrame ? take.firstFrame + 1f : take.lastFrame,
                    loopTime = s.Loop,
                    loopPose = s.Loop && !s.SingleFrame,
                    wrapMode = s.Loop ? WrapMode.Loop : WrapMode.Once,
                    lockRootRotation = true,
                    keepOriginalOrientation = false, // based upon body orientation: the body faces the root's +Z
                    lockRootHeightY = true,
                    keepOriginalPositionY = true,    // based upon original: sitting/lying lower the hips
                    lockRootPositionXZ = true,
                    keepOriginalPositionXZ = true,   // feet stay at the root (seated hips move back onto the seat)
                    heightFromFeet = false,
                    mirror = false
                });
            }
            if (!SameClips(importer.clipAnimations, wanted))
            {
                importer.clipAnimations = wanted.ToArray();
                importer.SaveAndReimport();
            }

            var clips = new Dictionary<string, AnimationClip>();
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                var clip = assets[i] as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview__", StringComparison.Ordinal)) continue;
                clips[clip.name] = clip;
            }
            return clips;
        }

        /// <summary>Kenney's own idle/run clip on the Kenney avatar (last-resort fallback for locomotion).</summary>
        public static AnimationClip ConfigureKenneyClip(string path, string take, string clipName, Avatar kenneyAvatar)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) return null;
            bool dirty = false;
            if (importer.animationType != ModelImporterAnimationType.Human) { importer.animationType = ModelImporterAnimationType.Human; dirty = true; }
            if (importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther) { importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; dirty = true; }
            if (importer.sourceAvatar != kenneyAvatar) { importer.sourceAvatar = kenneyAvatar; dirty = true; }
            if (!importer.importAnimation) { importer.importAnimation = true; dirty = true; }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None) { importer.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
            if (dirty) importer.SaveAndReimport();
            ModelImporterClipAnimation found = FindTake(importer.defaultClipAnimations, take);
            if (found == null) return null;
            var wanted = new List<ModelImporterClipAnimation>
            {
                new ModelImporterClipAnimation
                {
                    name = clipName, takeName = found.takeName, firstFrame = found.firstFrame, lastFrame = found.lastFrame,
                    loopTime = true, loopPose = true, wrapMode = WrapMode.Loop,
                    lockRootRotation = true, keepOriginalOrientation = false, lockRootHeightY = true, keepOriginalPositionY = true,
                    lockRootPositionXZ = true, keepOriginalPositionXZ = true
                }
            };
            if (!SameClips(importer.clipAnimations, wanted))
            {
                importer.clipAnimations = wanted.ToArray();
                importer.SaveAndReimport();
            }
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                var clip = assets[i] as AnimationClip;
                if (clip != null && clip.name == clipName) return clip;
            }
            return null;
        }

        private static ModelImporterClipAnimation FindTake(ModelImporterClipAnimation[] takes, string take)
        {
            if (takes == null) return null;
            for (int i = 0; i < takes.Length; i++) if (takes[i].takeName == take) return takes[i];
            string suffix = "|" + take;
            for (int i = 0; i < takes.Length; i++)
            {
                string n = takes[i].takeName;
                if (n == null) continue;
                if (n.EndsWith(suffix, StringComparison.Ordinal)) return takes[i];
                int bar = take.IndexOf('|');
                if (bar >= 0 && n == take.Substring(bar + 1)) return takes[i];
                if (bar >= 0 && n.EndsWith("|" + take.Substring(bar + 1), StringComparison.Ordinal)) return takes[i];
            }
            return null;
        }

        private static bool SameClips(ModelImporterClipAnimation[] current, List<ModelImporterClipAnimation> wanted)
        {
            if (current == null || current.Length != wanted.Count) return false;
            for (int i = 0; i < wanted.Count; i++)
            {
                ModelImporterClipAnimation a = current[i];
                ModelImporterClipAnimation b = wanted[i];
                if (a.name != b.name || a.takeName != b.takeName || !Mathf.Approximately(a.firstFrame, b.firstFrame) ||
                    !Mathf.Approximately(a.lastFrame, b.lastFrame) || a.loopTime != b.loopTime || a.loopPose != b.loopPose ||
                    a.lockRootRotation != b.lockRootRotation || a.keepOriginalOrientation != b.keepOriginalOrientation ||
                    a.lockRootHeightY != b.lockRootHeightY || a.keepOriginalPositionY != b.keepOriginalPositionY ||
                    a.lockRootPositionXZ != b.lockRootPositionXZ || a.keepOriginalPositionXZ != b.keepOriginalPositionXZ ||
                    a.heightFromFeet != b.heightFromFeet)
                    return false;
            }
            return true;
        }
    }
}
