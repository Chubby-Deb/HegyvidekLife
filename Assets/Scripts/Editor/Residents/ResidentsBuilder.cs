using System;
using System.Collections.Generic;
using System.IO;
using HL.Contracts;
using HL.EditorTools.Residents;
using HL.Game.Residents;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace HL.EditorTools
{
    /// <summary>
    /// M3 builder (ProjectBuilder runs it through <c>ModuleBuildRunner.Run("ResidentsBuilder")</c>). Idempotent; writes only
    /// under <see cref="GeneratedPaths.ResidentsDir"/> and changes importer settings of the character pack in
    /// <c>Assets/ThirdParty/</c> (docs/ASSETS.md §1.6):
    /// <list type="bullet">
    /// <item><c>ResidentAnimator.controller</c> (Locomotion blend tree, IdleAlt, SitDown/SitIdle/SitTalk/StandUp, Lie/GetUp,
    /// Talk, Use, Eat, Wave, Water)</item>
    /// <item><c>Materials/Skin_&lt;look&gt;.mat</c> (URP Lit, one per skin) and <c>MoodRing.png</c> (ring sprite)</item>
    /// <item><c>Characters/Resident_&lt;n&gt;.prefab</c> (18 appearances: 9 skins × 2 body sizes) with NavMeshAgent, kinematic
    /// click capsule on the Residents layer, ResidentView, ResidentAgent, ResidentAnimatorDriver, ExposureSampler,
    /// NeighbourRoutine, MoodRing and a HeadAnchor</item>
    /// <item><c>CharacterLibrary.asset</c> and <c>ResidentsRoot.prefab</c></item>
    /// </list>
    /// </summary>
    public static class ResidentsBuilder
    {
        public const string CharactersDir = GeneratedPaths.ResidentsDir + "/Characters";
        public const string MaterialsDir = GeneratedPaths.ResidentsDir + "/Materials";
        public const string ControllerPath = GeneratedPaths.ResidentsDir + "/ResidentAnimator.controller";
        public const string LibraryPath = GeneratedPaths.ResidentsDir + "/CharacterLibrary.asset";
        public const string RingSpritePath = GeneratedPaths.ResidentsDir + "/MoodRing.png";
        private const string LitShader = "Universal Render Pipeline/Lit";
        private const float CapsuleRadius = 0.3f;

        /// <summary>The nine clean civilian skins (docs/ASSETS.md §1.3); the two stained "survivor" skins are left out.</summary>
        private static readonly string[] Looks =
        {
            "humanMaleA", "humanFemaleA", "skaterMaleA", "humanFemaleB", "criminalMaleA",
            "humanMaleB", "skaterFemaleA", "humanMaleC", "humanFemaleC"
        };

        /// <summary>Uniform body scale of the first and second set of appearances (0.95–1.05, ASSETS §1.3).</summary>
        private static readonly float[] ScaleSetA = { 1.02f, 0.98f, 1.00f, 0.97f, 1.04f, 0.99f, 0.96f, 1.03f, 1.01f };
        private static readonly float[] ScaleSetB = { 0.96f, 1.03f, 1.05f, 1.01f, 0.97f, 1.04f, 1.00f, 0.95f, 0.98f };

        private static readonly ClipSpec[] Ual1Clips =
        {
            new ClipSpec("HL_Idle", "Armature|Idle_Loop", true),
            new ClipSpec("HL_Walk", "Armature|Walk_Loop", true),
            new ClipSpec("HL_Jog", "Armature|Jog_Fwd_Loop", true),
            new ClipSpec("HL_SitDown", "Armature|Sitting_Enter", false),
            new ClipSpec("HL_SitIdle", "Armature|Sitting_Idle_Loop", true),
            new ClipSpec("HL_SitTalk", "Armature|Sitting_Talking_Loop", true),
            new ClipSpec("HL_StandUp", "Armature|Sitting_Exit", false),
            new ClipSpec("HL_Talk", "Armature|Idle_Talking_Loop", true),
            new ClipSpec("HL_Use", "Armature|Interact", true)
        };

        private static readonly ClipSpec[] Ual2Clips =
        {
            new ClipSpec("HL_IdleAlt", "Armature|Idle_FoldArms_Loop", true),
            new ClipSpec("HL_Wave", "Armature|Yes", true),
            new ClipSpec("HL_Lie", "Armature|LayToIdle", true, true),
            new ClipSpec("HL_GetUp", "Armature|LayToIdle", false),
            new ClipSpec("HL_Eat", "Armature|Consume", true),
            new ClipSpec("HL_Water", "Armature|Farm_Watering", true)
        };

        /// <summary>Entry point (public static, no parameters) called by ProjectBuilder. Throws on failure so BuildAll reports it.</summary>
        public static void Build()
        {
            HLLog.Info("ResidentsBuilder: start");
            EnsureFolder(GeneratedPaths.ResidentsDir);
            EnsureFolder(CharactersDir);
            EnsureFolder(MaterialsDir);

            Avatar avatar = CharacterImport.ConfigureKenneyModel();
            ResidentClipSet clips = ImportClips(avatar);
            AnimatorController controller = ResidentAnimatorBuilder.Build(ControllerPath, clips);
            Sprite ring = BuildRingSprite();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterImport.KenneyModel);
            if (model == null) throw new InvalidOperationException(HLLog.Prefix + "ResidentsBuilder: cannot load " + CharacterImport.KenneyModel);

            var materials = new Material[Looks.Length];
            for (int i = 0; i < Looks.Length; i++) materials[i] = BuildSkinMaterial(Looks[i]);

            // USER-008: women on even, men on odd indices (GameConstants.AppearanceIsFemale); each gender cycles its skins.
            var female = new List<int>();
            var male = new List<int>();
            for (int i = 0; i < Looks.Length; i++)
            {
                if (materials[i] == null) continue;
                (Looks[i].Contains("Female") ? female : male).Add(i);
            }
            if (female.Count == 0 || male.Count == 0) throw new InvalidOperationException(HLLog.Prefix + "ResidentsBuilder: need at least one female and one male skin");
            int count = Looks.Length * 2;   // even, so appearance % count keeps the parity
            var prefabs = new List<GameObject>(count);
            var looks = new List<string>(count);
            var uses = new int[Looks.Length];
            for (int n = 0; n < count; n++)
            {
                List<int> pool = GameConstants.AppearanceIsFemale(n) ? female : male;
                int look = pool[(n / 2) % pool.Count];
                float scale = uses[look]++ % 2 == 0 ? ScaleSetA[look] : ScaleSetB[look];
                string path = CharactersDir + "/Resident_" + prefabs.Count + ".prefab";
                GameObject prefab = BuildResidentPrefab(path, model, avatar, controller, materials[look], ring, scale, clips);
                prefabs.Add(prefab);
                looks.Add(Looks[look] + " ×" + scale.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
            }
            if (prefabs.Count < 6) throw new InvalidOperationException(HLLog.Prefix + "ResidentsBuilder: only " + prefabs.Count + " resident prefabs could be built (skins missing?)");
            RemoveStalePrefabs(prefabs.Count);

            CharacterLibrary library = LoadOrCreateAsset<CharacterLibrary>(LibraryPath);
            library.BuilderSet(prefabs.ToArray(), looks.ToArray(), ring);
            EditorUtility.SetDirty(library);

            BuildRootPrefab(library);
            AssetDatabase.SaveAssets();
            HLLog.Info("ResidentsBuilder: done (" + prefabs.Count + " appearances)");
        }

        // ------------------------------------------------------------------ clips

        private static ResidentClipSet ImportClips(Avatar kenneyAvatar)
        {
            Dictionary<string, AnimationClip> ual1 = TryConfigure(CharacterImport.Ual1, Ual1Clips);
            Dictionary<string, AnimationClip> ual2 = TryConfigure(CharacterImport.Ual2, Ual2Clips);
            var set = new ResidentClipSet
            {
                Idle = ResidentAnimatorBuilder.Pick("HL_Idle", ual1),
                Walk = ResidentAnimatorBuilder.Pick("HL_Walk", ual1),
                Jog = ResidentAnimatorBuilder.Pick("HL_Jog", ual1),
                SitDown = ResidentAnimatorBuilder.Pick("HL_SitDown", ual1),
                SitIdle = ResidentAnimatorBuilder.Pick("HL_SitIdle", ual1),
                SitTalk = ResidentAnimatorBuilder.Pick("HL_SitTalk", ual1),
                StandUp = ResidentAnimatorBuilder.Pick("HL_StandUp", ual1),
                Talk = ResidentAnimatorBuilder.Pick("HL_Talk", ual1),
                Use = ResidentAnimatorBuilder.Pick("HL_Use", ual1),
                IdleAlt = ResidentAnimatorBuilder.Pick("HL_IdleAlt", ual2),
                Wave = ResidentAnimatorBuilder.Pick("HL_Wave", ual2),
                Lie = ResidentAnimatorBuilder.Pick("HL_Lie", ual2),
                GetUp = ResidentAnimatorBuilder.Pick("HL_GetUp", ual2),
                Eat = ResidentAnimatorBuilder.Pick("HL_Eat", ual2),
                Water = ResidentAnimatorBuilder.Pick("HL_Water", ual2)
            };
            // Kenney's own clips are the last-resort locomotion (ASSETS §1.5 fallback row)
            if (set.Idle == null && set.IdleAlt == null)
            {
                set.Idle = CharacterImport.ConfigureKenneyClip(CharacterImport.KenneyIdle, "Root|Idle", "HL_KenneyIdle", kenneyAvatar);
                HLLog.Warn("ResidentsBuilder: UAL idle missing, using Kenney idle (" + (set.Idle != null ? "ok" : "missing too") + ")");
            }
            if (set.Walk == null && set.Jog == null)
            {
                set.Walk = CharacterImport.ConfigureKenneyClip(CharacterImport.KenneyRun, "Root|Run", "HL_KenneyRun", kenneyAvatar);
                HLLog.Warn("ResidentsBuilder: UAL walk missing, using Kenney run (" + (set.Walk != null ? "ok" : "missing too") + ")");
            }
            return set;
        }

        private static Dictionary<string, AnimationClip> TryConfigure(string path, ClipSpec[] specs)
        {
            try
            {
                return CharacterImport.ConfigureClips(path, specs);
            }
            catch (Exception e)
            {
                HLLog.Error("ResidentsBuilder: clips of " + path + " could not be imported: " + e.Message);
                return new Dictionary<string, AnimationClip>();
            }
        }

        // ------------------------------------------------------------------ materials and sprite

        private static Material BuildSkinMaterial(string look)
        {
            Texture2D skin = CharacterImport.ConfigureSkin(look);
            if (skin == null) return null;
            Shader shader = Shader.Find(LitShader);
            if (shader == null) throw new InvalidOperationException(HLLog.Prefix + "ResidentsBuilder: shader " + LitShader + " not found (URP missing?)");
            string path = MaterialsDir + "/Skin_" + look + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = "Skin_" + look };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", skin);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.2f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            material.mainTexture = skin;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Writes the ring texture as a PNG (only when it changed) and imports it as a sprite.</summary>
        private static Sprite BuildRingSprite()
        {
            Texture2D texture = RingSpriteFactory.CreateTexture();
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, RingSpritePath);
            bool write = !File.Exists(full);
            if (!write)
            {
                byte[] old = File.ReadAllBytes(full);
                write = old.Length != png.Length;
                for (int i = 0; !write && i < old.Length; i++) write = old[i] != png[i];
            }
            if (write)
            {
                File.WriteAllBytes(full, png);
                AssetDatabase.ImportAsset(RingSpritePath, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(RingSpritePath) as TextureImporter;
            if (importer == null)
            {
                HLLog.Warn("ResidentsBuilder: ring sprite importer missing; the runtime generates the ring instead");
                return null;
            }
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, RingSpriteFactory.Size)) { importer.spritePixelsPerUnit = RingSpriteFactory.Size; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }
            if (dirty) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(RingSpritePath);
        }

        // ------------------------------------------------------------------ resident prefab

        private static GameObject BuildResidentPrefab(string path, GameObject model, Avatar avatar, AnimatorController controller,
            Material skin, Sprite ring, float scale, ResidentClipSet clips)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                root.tag = Tags.Resident;
                root.layer = Layers.Residents;

                var body = (GameObject)PrefabUtility.InstantiatePrefab(model);
                body.name = "Model";
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = Vector3.zero;
                body.transform.localRotation = Quaternion.identity;
                body.transform.localScale = Vector3.one * scale;
                SetLayerRecursive(body.transform, Layers.Residents);
                FixFacing(root.transform, body.transform);

                Animator animator = body.GetComponent<Animator>();
                if (animator == null) animator = body.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                // AlwaysAnimate (cheap for ~14 residents): with CullUpdateTransforms a resident whose renderer was not seen by a
                // camera in the player loop keeps zero skinning matrices and renders as nothing (every batch-mode capture,
                // and the first frame a resident walks into view); head anchors and bubbles also stay correct off screen.
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.updateMode = AnimatorUpdateMode.Normal;

                SkinnedMeshRenderer[] skinned = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (skinned.Length == 0) throw new InvalidOperationException(HLLog.Prefix + "ResidentsBuilder: " + CharacterImport.KenneyModel + " has no skinned mesh");
                var renderers = new Renderer[skinned.Length];
                for (int i = 0; i < skinned.Length; i++)
                {
                    SkinnedMeshRenderer r = skinned[i];
                    var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                    for (int m = 0; m < mats.Length; m++) mats[m] = skin;
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = ShadowCastingMode.On;
                    r.receiveShadows = true;
                    r.updateWhenOffscreen = false;
                    r.skinnedMotionVectors = false;
                    r.lightProbeUsage = LightProbeUsage.BlendProbes;
                    renderers[i] = r;
                }

                // measurements in the bind pose (after scale and facing)
                float headTop = CharacterImport.BindTop(root.transform);
                if (headTop < 1.2f * scale || headTop > 2.3f * scale)
                {
                    HLLog.Warn("ResidentsBuilder: measured body height " + headTop + " m is implausible; using " + GameConstants.ResidentHeight * scale);
                    headTop = GameConstants.ResidentHeight * scale;
                }
                Transform hips = CharacterImport.FindDeep(body.transform, "Hips");
                Transform head = CharacterImport.FindDeep(body.transform, "Head");
                float hipsHeight = hips != null ? hips.position.y - root.transform.position.y : 0f;
                if (hipsHeight < 0.3f * headTop || hipsHeight > 0.7f * headTop) hipsHeight = 0.33f * headTop; // Kenney: 1.24 / 3.765
                float headAbove = head != null ? Mathf.Max(0.05f, headTop - (head.position.y - root.transform.position.y)) : 0.45f * scale;

                var anchor = new GameObject("HeadAnchor").transform;
                anchor.SetParent(root.transform, false);
                anchor.localPosition = Vector3.up * (headTop + ResidentView.HeadAnchorGap);
                anchor.gameObject.layer = Layers.Residents;

                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = CapsuleRadius;
                capsule.height = headTop;
                capsule.center = new Vector3(0f, headTop * 0.5f, 0f);
                capsule.isTrigger = false;

                var rb = root.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.None;
                rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

                var nav = root.AddComponent<NavMeshAgent>();
                nav.agentTypeID = 0; // Humanoid (the one baked surface)
                nav.radius = GameConstants.AgentRadius;
                nav.height = 1.8f;
                nav.baseOffset = 0f;
                nav.speed = 1.35f;
                nav.angularSpeed = 540f;
                nav.acceleration = 6f;
                nav.stoppingDistance = 0.08f;
                nav.autoBraking = true;
                nav.autoRepath = true;
                nav.autoTraverseOffMeshLink = true;
                nav.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                nav.avoidancePriority = 50;
                nav.enabled = false;

                var driver = root.AddComponent<ResidentAnimatorDriver>();
                driver.BuilderConfigure(animator, body.transform, hipsHeight, headTop, headAbove,
                    Length(clips.SitDown), Length(clips.StandUp), Length(clips.GetUp));
                var agent = root.AddComponent<ResidentAgent>();
                agent.BuilderConfigure(nav, driver);
                var sampler = root.AddComponent<ExposureSampler>();
                var routine = root.AddComponent<NeighbourRoutine>();
                var mood = root.AddComponent<MoodRing>();
                mood.BuilderConfigure(ring);
                var view = root.AddComponent<ResidentView>();
                view.BuilderConfigure(anchor, capsule, renderers, agent, driver, sampler, routine, mood);

                bool ok;
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path, out ok);
                if (!ok || saved == null) throw new InvalidOperationException(HLLog.Prefix + "ResidentsBuilder: could not save " + path);
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static float Length(AnimationClip clip) { return clip != null ? clip.length : 0f; }

        /// <summary>The body must face the root's +Z (ASSETS §1.4: LeftToes in front of LeftFoot); turns it 180° if not.</summary>
        private static void FixFacing(Transform root, Transform body)
        {
            Transform foot = CharacterImport.FindDeep(body, "LeftFoot");
            Transform toes = CharacterImport.FindDeep(body, "LeftToes");
            if (foot == null || toes == null)
            {
                HLLog.Warn("ResidentsBuilder: foot/toe bones not found; cannot verify the model's facing");
                return;
            }
            float forward = Vector3.Dot(toes.position - foot.position, root.forward);
            if (forward < 0f)
            {
                body.localRotation = Quaternion.Euler(0f, 180f, 0f) * body.localRotation;
                HLLog.Info("ResidentsBuilder: model faced −Z after import; turned 180° so residents face +Z");
            }
        }

        private static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursive(t.GetChild(i), layer);
        }

        /// <summary>Deletes Resident_n prefabs beyond the current count (left over from an earlier run with more skins).</summary>
        private static void RemoveStalePrefabs(int count)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab Resident_", new[] { CharactersDir });
            for (int i = 0; i < guids.Length; i++)
            {
                string p = AssetDatabase.GUIDToAssetPath(guids[i]);
                string file = Path.GetFileNameWithoutExtension(p);
                int n;
                if (file.StartsWith("Resident_", StringComparison.Ordinal) && int.TryParse(file.Substring(9), out n) && n >= count)
                    AssetDatabase.DeleteAsset(p);
            }
        }

        // ------------------------------------------------------------------ root prefab

        private static void BuildRootPrefab(CharacterLibrary library)
        {
            var root = new GameObject("ResidentsRoot");
            try
            {
                var views = new GameObject("Views").transform;
                views.SetParent(root.transform, false);
                var component = root.AddComponent<ResidentsRoot>();
                component.BuilderConfigure(library, views);
                bool ok;
                PrefabUtility.SaveAsPrefabAsset(root, GeneratedPaths.ResidentsRootPrefab, out ok);
                if (!ok) throw new InvalidOperationException(HLLog.Prefix + "ResidentsBuilder: could not save " + GeneratedPaths.ResidentsRootPrefab);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // ------------------------------------------------------------------ helpers

        private static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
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
