using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Street
{
    /// <summary>
    /// What a plot shows (EDU-3 §2): grass height and flower heads by flowering, insects by visitors, the yard surface colour,
    /// the water sheet and flow to the drain during the storm, the barrel and its fill, the attractants and rooted turf.
    /// Built from primitives at run time; the world changes, no text tells the student what is good (CHARTER 1.3).
    /// </summary>
    public sealed class StreetPlotView : MonoBehaviour
    {
        /// <summary>Grass heights (m) for kevés / néhány / sok flowering.</summary>
        public static readonly float[] GrassHeights = { 0.04f, 0.14f, 0.28f };
        /// <summary>Flower heads shown for kevés / néhány / sok.</summary>
        public static readonly int[] FlowerCounts = { 0, 7, 18 };
        /// <summary>Insects shown for kevés / néhány / sok visitors.</summary>
        public static readonly int[] InsectCounts = { 0, 3, 9 };

        private static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        private static readonly Color[] flowerColours = { new Color(0.98f, 0.85f, 0.2f), Color.white, new Color(0.6f, 0.4f, 0.85f), new Color(0.95f, 0.5f, 0.6f) };

        private Transform grass, grassMesh, yard, water, flow, barrel, barrelFill, fruitRoot, waste, bowl;
        private readonly List<Transform> flowers = new List<Transform>();
        private readonly List<Transform> insects = new List<Transform>();
        private readonly List<Transform> rooting = new List<Transform>();
        private Vector3 stripSize = new Vector3(3f, 1f, 1.2f);
        private int insectCount;

        /// <summary>Grass strip collider object.</summary>
        public Transform Grass { get { return grass; } }
        /// <summary>Yard collider object.</summary>
        public Transform Yard { get { return yard; } }
        /// <summary>Gutter collider object.</summary>
        public Transform Gutter { get; private set; }
        /// <summary>Attractant area collider object.</summary>
        public Transform AttractantArea { get; private set; }
        /// <summary>Shown grass height (tests).</summary>
        public float GrassHeight { get; private set; }
        /// <summary>Visible flower heads (tests).</summary>
        public int VisibleFlowers { get; private set; }
        /// <summary>Visible insects (tests).</summary>
        public int VisibleInsects { get { return insectCount; } }
        /// <summary>The water sheet is showing (tests).</summary>
        public bool WaterShowing { get { return water != null && water.gameObject.activeSelf; } }
        /// <summary>Rooted turf is showing (tests).</summary>
        public bool RootingShowing { get { return rooting.Count > 0 && rooting[0].gameObject.activeSelf; } }
        /// <summary>Barrel fill 0…1 (tests).</summary>
        public float BarrelFill { get; private set; }

        /// <summary>Builds the plot's objects. Local frame: +z towards the street, +x along it.</summary>
        public void Build(bool household)
        {
            grass = Box("GrassStrip", new Vector3(3f, 0f, 2.2f), new Vector3(3f, 0.04f, 1.2f), new Color(0.36f, 0.55f, 0.24f), true);
            grassMesh = grass.GetChild(0);
            var rnd = new System.Random(household ? 16 : Mathf.RoundToInt(transform.position.x * 7f + transform.position.z * 13f));
            for (int i = 0; i < FlowerCounts[2]; i++)
            {
                Transform f = Prim(PrimitiveType.Sphere, "Flower", transform, flowerColours[i % flowerColours.Length]);
                f.localScale = Vector3.one * 0.09f;
                f.localPosition = new Vector3(3f + (float)(rnd.NextDouble() - 0.5) * 2.8f, 0f, 2.2f + (float)(rnd.NextDouble() - 0.5) * 1.0f);
                flowers.Add(f);
            }
            for (int i = 0; i < InsectCounts[2]; i++)
            {
                Transform b = Prim(PrimitiveType.Sphere, "Insect", transform, new Color(0.15f, 0.12f, 0.05f));
                b.localScale = Vector3.one * 0.035f;
                insects.Add(b);
            }
            for (int i = 0; i < 3; i++)
            {
                Transform r = Prim(PrimitiveType.Cylinder, "Rooted", transform, new Color(0.3f, 0.2f, 0.12f));
                r.localScale = new Vector3(0.5f + 0.15f * i, 0.01f, 0.4f + 0.1f * i);
                r.localPosition = new Vector3(2.2f + i * 0.8f, 0.05f, 2.0f + 0.25f * (i % 2));
                rooting.Add(r);
            }

            yard = Box("Yard", new Vector3(-2.5f, 0f, 1.2f), new Vector3(3f, 0.03f, 2.4f), Color.grey, true);
            water = Prim(PrimitiveType.Cube, "WaterSheet", transform, new Color(0.35f, 0.55f, 0.8f));
            water.localPosition = new Vector3(-2.5f, 0.04f, 1.2f);
            water.localScale = new Vector3(2.9f, 0.01f, 2.3f);
            flow = Prim(PrimitiveType.Cube, "FlowToDrain", transform, new Color(0.3f, 0.5f, 0.85f));
            flow.localPosition = new Vector3(-2.5f, 0.05f, 3.6f);
            flow.localScale = new Vector3(0.25f, 0.02f, 2.4f);

            Gutter = Box("Gutter", new Vector3(-4.6f, 0f, 0.3f), new Vector3(0.9f, 2.6f, 0.9f), new Color(0.45f, 0.45f, 0.48f), false);
            Transform pipe = Prim(PrimitiveType.Cylinder, "Downpipe", Gutter, new Color(0.45f, 0.45f, 0.48f));
            pipe.localScale = new Vector3(0.12f, 1.3f, 0.12f);
            pipe.localPosition = new Vector3(0f, 1.3f, -0.2f);
            barrel = Prim(PrimitiveType.Cylinder, "RainBarrel", Gutter, new Color(0.2f, 0.32f, 0.22f));
            barrel.localScale = new Vector3(0.7f, 0.45f, 0.7f);
            barrel.localPosition = new Vector3(0f, 0.45f, 0.15f);
            barrelFill = Prim(PrimitiveType.Cylinder, "BarrelFill", Gutter, new Color(0.35f, 0.55f, 0.8f));

            AttractantArea = Box("Attractants", new Vector3(5.6f, 0f, 1.6f), new Vector3(1.6f, 0.6f, 1.4f), Color.clear, false);
            fruitRoot = new GameObject("FallenFruit").transform;
            fruitRoot.SetParent(transform, false);
            for (int i = 0; i < 6; i++)
            {
                Transform f = Prim(PrimitiveType.Sphere, "Fruit", fruitRoot, new Color(0.75f, 0.2f, 0.12f));
                f.localScale = Vector3.one * 0.08f;
                f.localPosition = new Vector3(5.2f + 0.13f * i, 0.04f, 1.3f + 0.11f * (i % 3));
            }
            waste = Prim(PrimitiveType.Cube, "GreenWaste", transform, new Color(0.3f, 0.42f, 0.15f));
            waste.localScale = new Vector3(0.7f, 0.35f, 0.5f);
            waste.localPosition = new Vector3(5.9f, 0.17f, 1.9f);
            bowl = Prim(PrimitiveType.Cylinder, "PetBowl", transform, new Color(0.8f, 0.3f, 0.3f));
            bowl.localScale = new Vector3(0.22f, 0.03f, 0.22f);
            bowl.localPosition = new Vector3(5.2f, 0.03f, 2.1f);
        }

        /// <summary>Shows a plot state. <paramref name="visitorsShown"/> false hides insects (autumn); <paramref name="storm"/> shows water.</summary>
        public void Show(StreetPlotSave state, StreetLevel visitors, bool visitorsShown, bool storm, float barrelCapacity, Color surfaceColour)
        {
            int fl = Mathf.Clamp(state.Flowering, 0, 2);
            GrassHeight = GrassHeights[fl];
            Vector3 s = grassMesh.localScale;
            grassMesh.localScale = new Vector3(s.x, GrassHeight, s.z);
            grassMesh.localPosition = Vector3.up * GrassHeight * 0.5f;
            VisibleFlowers = FlowerCounts[fl];
            for (int i = 0; i < flowers.Count; i++)
            {
                flowers[i].gameObject.SetActive(i < VisibleFlowers);
                Vector3 p = flowers[i].localPosition;
                flowers[i].localPosition = new Vector3(p.x, GrassHeight + 0.05f, p.z);
            }
            insectCount = visitorsShown ? InsectCounts[Mathf.Clamp((int)visitors, 0, 2)] : 0;
            for (int i = 0; i < insects.Count; i++) insects[i].gameObject.SetActive(i < insectCount);
            for (int i = 0; i < rooting.Count; i++) rooting[i].gameObject.SetActive(state.RootedToday);

            SetColour(yard.GetChild(0), surfaceColour);
            water.gameObject.SetActive(storm);
            flow.gameObject.SetActive(storm);

            barrel.gameObject.SetActive(state.HasBarrel);
            BarrelFill = state.HasBarrel && barrelCapacity > 0f ? Mathf.Clamp01(state.BarrelLitres / barrelCapacity) : 0f;
            barrelFill.gameObject.SetActive(BarrelFill > 0.001f);
            barrelFill.localScale = new Vector3(0.6f, 0.45f * BarrelFill, 0.6f);
            barrelFill.localPosition = new Vector3(0f, 0.9f * BarrelFill * 0.5f + 0.02f, 0.15f);

            fruitRoot.gameObject.SetActive(state.Fruit);
            waste.gameObject.SetActive(state.GreenWaste);
            bowl.gameObject.SetActive(state.PetBowl);
        }

        private void Update()
        {
            if (insectCount == 0) return;
            float t = Time.time;
            float h = GrassHeight + 0.25f;
            for (int i = 0; i < insectCount; i++)
            {
                float a = t * (1.3f + 0.17f * i) + i * 2.1f;
                insects[i].localPosition = new Vector3(3f + Mathf.Sin(a) * 1.2f, h + 0.12f * Mathf.Sin(a * 2.3f), 2.2f + Mathf.Cos(a * 0.8f) * 0.45f);
            }
        }

        private Transform Box(string name, Vector3 pos, Vector3 size, Color colour, bool visible)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.layer = Layers.Interactable;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(size.x, Mathf.Max(size.y, 0.4f), size.z);
            box.center = Vector3.up * box.size.y * 0.5f;
            if (visible)
            {
                Transform mesh = Prim(PrimitiveType.Cube, name + "Mesh", go.transform, colour);
                mesh.localScale = size;
                mesh.localPosition = Vector3.up * size.y * 0.5f;
            }
            return go.transform;
        }

        private static Transform Prim(PrimitiveType type, string name, Transform parent, Color colour)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = PrimitiveMesh(type);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialFor(colour);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        private static readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();

        private static Mesh PrimitiveMesh(PrimitiveType type)
        {
            Mesh m;
            if (meshes.TryGetValue(type, out m) && m != null) return m;
            GameObject tmp = GameObject.CreatePrimitive(type);
            m = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            meshes[type] = m;
            return m;
        }

        private static void SetColour(Transform t, Color c)
        {
            var r = t.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = MaterialFor(c);
        }

        private static Material MaterialFor(Color c)
        {
            Material m;
            if (materials.TryGetValue(c, out m) && m != null) return m;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader) { name = "HL_Street_" + ColorUtility.ToHtmlStringRGB(c) };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.color = c;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            materials[c] = m;
            return m;
        }

        /// <summary>Colour of a yard surface.</summary>
        public static Color SurfaceColour(string surface)
        {
            switch (surface)
            {
                case "asphalt": return new Color(0.22f, 0.22f, 0.24f);
                case "paving_on_sand": return new Color(0.55f, 0.5f, 0.46f);
                case "gravel": return new Color(0.72f, 0.66f, 0.55f);
                case "grassgrid": return new Color(0.45f, 0.55f, 0.38f);
                default: return new Color(0.42f, 0.36f, 0.26f);
            }
        }
    }
}
