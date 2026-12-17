using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Adds natural-looking detail to the distant shrine drawn by MashhadSkyDetails without removing it: soft glow and
/// hazy buildings behind it, shading and highlights on the domes and minarets, muqarnas and arched lantern windows,
/// a glowing niche, a silhouette crowd, battlements, cypress trees and lamps in front and an atmospheric haze veil.
/// The original pigeons keep flying; a second flock circles the minarets and the dome.
///
/// The sky layers are drawn by render queue (no depth), so every layer gets its own queue number and the queues of
/// the original shrine and pigeons are re-asserted twice a second:
///   1007 glow and hazy buildings behind, 1008 original shrine, 1010 details, 1011 haze veil,
///   1012 original pigeons, 1013 extra pigeons.
/// Visual only.
/// </summary>
public sealed class MashhadShrineDetail : MonoBehaviour
{
    private const float ShrineAngle = Mathf.PI * 0.5f;
    private const float ShrineRadius = 265f;
    private const float Scale = 0.64f;
    private const int BirdCount = 14;

    private const int QueueBack = 1007;
    private const int QueueShrine = 1008;
    private const int QueueDetail = 1010;
    private const int QueueVeil = 1011;
    private const int QueueOldBirds = 1012;
    private const int QueueNewBirds = 1013;

    private static readonly Color Haze = new Color(0.60f, 0.80f, 0.96f, 1f);
    private static readonly Color GoldHi = new Color(1f, 0.93f, 0.62f, 1f);
    private static readonly Color GoldBright = new Color(1f, 0.84f, 0.38f, 1f);
    private static readonly Color GoldMid = new Color(0.92f, 0.68f, 0.24f, 1f);
    private static readonly Color GoldShadow = new Color(0.60f, 0.38f, 0.14f, 1f);
    private static readonly Color Dark = new Color(0.30f, 0.17f, 0.04f, 1f);
    private static readonly Color Teal = new Color(0.10f, 0.52f, 0.58f, 1f);
    private static readonly Color TealLight = new Color(0.30f, 0.76f, 0.80f, 1f);
    private static readonly Color Warm = new Color(1f, 0.92f, 0.62f, 1f);
    private static readonly Color WarmDeep = new Color(0.98f, 0.74f, 0.36f, 1f);
    private static readonly Color Cream = new Color(0.98f, 0.94f, 0.88f, 1f);
    private static readonly Color BuildingHaze = new Color(0.62f, 0.69f, 0.80f, 1f);
    private static readonly Color Leaf = new Color(0.10f, 0.32f, 0.20f, 1f);
    private static readonly Color LeafLight = new Color(0.20f, 0.46f, 0.26f, 1f);

    private sealed class MeshBuilder
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Color> colors = new List<Color>();
        public readonly List<int> triangles = new List<int>();

        public int Add(Vector3 position, Color color)
        {
            vertices.Add(position);
            colors.Add(color);
            return vertices.Count - 1;
        }

        public void Triangle(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            int i = Add(a, ca);
            Add(b, cb);
            Add(c, cc);
            Triangle(i, i + 1, i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            int i = Add(a, ca);
            Add(b, cb);
            Add(c, cc);
            Add(d, cd);
            Triangle(i, i + 1, i + 2);
            Triangle(i, i + 2, i + 3);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    private readonly List<Mesh> meshes = new List<Mesh>();
    private readonly List<Material> materials = new List<Material>();
    private Vector3 origin;
    private Vector3 tangent;
    private Vector3 inward;
    private Transform detailRoot;
    private Material shrineMaterial;
    private Material oldBirdMaterial;
    private Transform[] birds;
    private Transform[] wingsL;
    private Transform[] wingsR;
    private float[] phases;
    private float[] speeds;
    private float[] radii;
    private float[] heights;
    private Vector3[] centers;
    private float flockTime;
    private float nextCheck;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadShrineDetail>() != null) return;
        var host = new GameObject("MR_Shrine_Detail");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadShrineDetail>();
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + 0.5f;
            if (detailRoot == null) TryBuild();
            else AssertQueues();
        }
        if (detailRoot == null) return;

        if (!detailRoot.gameObject.activeInHierarchy) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        flockTime += dt;
        AnimateFlock();
    }

    private void AssertQueues()
    {
        if (shrineMaterial != null && shrineMaterial.renderQueue != QueueShrine) shrineMaterial.renderQueue = QueueShrine;
        if (oldBirdMaterial != null && oldBirdMaterial.renderQueue != QueueOldBirds) oldBirdMaterial.renderQueue = QueueOldBirds;
    }

    private void TryBuild()
    {
        GameObject host = GameObject.Find("MR_Sky_Environment");
        if (host == null) return;
        Transform root = host.transform.Find("MR_Sky_Root");
        if (root == null) return;
        Transform shrine = root.Find("Sky_Shrine_Detail");
        Transform pigeon = root.Find("Sky_Pigeon");
        if (shrine == null || pigeon == null) return;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            enabled = false;
            return;
        }

        origin = new Vector3(Mathf.Cos(ShrineAngle) * ShrineRadius, 0f, Mathf.Sin(ShrineAngle) * ShrineRadius);
        tangent = new Vector3(-Mathf.Sin(ShrineAngle), 0f, Mathf.Cos(ShrineAngle));
        inward = new Vector3(-origin.x, 0f, -origin.z).normalized;

        MeshRenderer shrineRenderer = shrine.GetComponent<MeshRenderer>();
        shrineMaterial = shrineRenderer != null ? shrineRenderer.sharedMaterial : null;
        MeshRenderer oldBirdRenderer = pigeon.GetComponentInChildren<MeshRenderer>();
        oldBirdMaterial = oldBirdRenderer != null ? oldBirdRenderer.sharedMaterial : null;
        AssertQueues();

        detailRoot = new GameObject("Sky_Shrine_Extra").transform;
        detailRoot.SetParent(root, false);
        Part("Back", BuildBack(), shader, QueueBack);
        Part("Front", BuildFront(), shader, QueueDetail);
        Part("Veil", BuildVeil(), shader, QueueVeil);
        BuildFlock(shader);
    }

    private void Part(string name, Mesh mesh, Shader shader, int queue)
    {
        meshes.Add(mesh);
        var material = new Material(shader);
        material.name = "MR_Shrine_" + name;
        material.renderQueue = queue;
        materials.Add(material);
        MakePart(name, mesh, material, detailRoot);
    }

    private static Transform MakePart(string name, Mesh mesh, Material material, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var meshRenderer = go.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.lightProbeUsage = LightProbeUsage.Off;
        meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return go.transform;
    }

    // ------------------------------------------------------------------ helpers

    private static Color A(Color c, float alpha)
    {
        return new Color(c.r, c.g, c.b, alpha);
    }

    private Vector3 P(float x, float y)
    {
        return origin + tangent * (x * Scale) + Vector3.up * (y * Scale);
    }

    private void Rect(MeshBuilder m, float x0, float y0, float x1, float y1, Color bottom, Color top)
    {
        m.Quad(P(x0, y0), P(x0, y1), P(x1, y1), P(x1, y0), bottom, top, top, bottom);
    }

    private void RectLR(MeshBuilder m, float x0, float y0, float x1, float y1, Color left, Color right)
    {
        m.Quad(P(x0, y0), P(x0, y1), P(x1, y1), P(x1, y0), left, left, right, right);
    }

    private void Poly(MeshBuilder m, float[] xy, Color bottom, Color top)
    {
        int n = xy.Length / 2;
        float cx = 0f;
        float cy = 0f;
        float minY = float.MaxValue;
        float maxY = float.MinValue;
        for (int i = 0; i < n; i++)
        {
            cx += xy[i * 2];
            cy += xy[i * 2 + 1];
            minY = Mathf.Min(minY, xy[i * 2 + 1]);
            maxY = Mathf.Max(maxY, xy[i * 2 + 1]);
        }
        cx /= n;
        cy /= n;
        float range = Mathf.Max(0.001f, maxY - minY);
        int ci = m.Add(P(cx, cy), Color.Lerp(bottom, top, (cy - minY) / range));
        int first = -1;
        for (int i = 0; i < n; i++)
        {
            float y = xy[i * 2 + 1];
            int vi = m.Add(P(xy[i * 2], y), Color.Lerp(bottom, top, (y - minY) / range));
            if (first < 0) first = vi;
        }
        for (int i = 0; i < n; i++) m.Triangle(ci, first + i, first + (i + 1) % n);
    }

    private void Disc(MeshBuilder m, float cx, float cy, float rx, float ry, Color center, Color edge, int points)
    {
        int ci = m.Add(P(cx, cy), center);
        int first = -1;
        for (int k = 0; k < points; k++)
        {
            float theta = k * Mathf.PI * 2f / points;
            int vi = m.Add(P(cx + Mathf.Cos(theta) * rx, cy + Mathf.Sin(theta) * ry), edge);
            if (first < 0) first = vi;
        }
        for (int k = 0; k < points; k++) m.Triangle(ci, first + k, first + (k + 1) % points);
    }

    private static float[] Arch(float cx, float baseY, float halfW, float springY, float apexY)
    {
        var list = new List<float>();
        list.Add(cx - halfW);
        list.Add(baseY);
        list.Add(cx - halfW);
        list.Add(springY);
        for (int k = 1; k <= 8; k++)
        {
            float a = k / 8f * Mathf.PI * 0.5f;
            list.Add(cx - halfW * Mathf.Cos(a));
            list.Add(springY + (apexY - springY) * Mathf.Pow(Mathf.Sin(a), 0.85f));
        }
        for (int k = 7; k >= 1; k--)
        {
            float a = k / 8f * Mathf.PI * 0.5f;
            list.Add(cx + halfW * Mathf.Cos(a));
            list.Add(springY + (apexY - springY) * Mathf.Pow(Mathf.Sin(a), 0.85f));
        }
        list.Add(cx + halfW);
        list.Add(springY);
        list.Add(cx + halfW);
        list.Add(baseY);
        return list.ToArray();
    }

    private void ShadedDome(MeshBuilder m, float cx, float cy, float rx, float ry, Color shade, Color lit, Color hi)
    {
        const int seg = 28;
        for (int k = 0; k < seg; k++)
        {
            float u0 = -1f + 2f * k / seg;
            float u1 = -1f + 2f * (k + 1) / seg;
            float y0 = cy + ry * Mathf.Sqrt(Mathf.Max(0f, 1f - u0 * u0));
            float y1 = cy + ry * Mathf.Sqrt(Mathf.Max(0f, 1f - u1 * u1));
            float s0 = u0 < 0.2f ? Mathf.Clamp01((0.2f - u0) / 1.2f) * 0.8f : 0f;
            float s1 = u1 < 0.2f ? Mathf.Clamp01((0.2f - u1) / 1.2f) * 0.8f : 0f;
            float h0 = 0.8f * Mathf.Exp(-((u0 - 0.38f) * (u0 - 0.38f)) / 0.03f);
            float h1 = 0.8f * Mathf.Exp(-((u1 - 0.38f) * (u1 - 0.38f)) / 0.03f);
            m.Quad(P(cx + u0 * rx, cy), P(cx + u0 * rx, y0), P(cx + u1 * rx, y1), P(cx + u1 * rx, cy),
                A(shade, s0 * 0.9f), A(shade, s0 * 0.35f), A(shade, s1 * 0.35f), A(shade, s1 * 0.9f));
            m.Quad(P(cx + u0 * rx, cy), P(cx + u0 * rx, y0), P(cx + u1 * rx, y1), P(cx + u1 * rx, cy),
                A(hi, h0 * 0.25f), A(hi, h0 * 0.7f), A(hi, h1 * 0.7f), A(hi, h1 * 0.25f));
        }
    }

    private void Cypress(MeshBuilder m, float x, float y0, float h, float w)
    {
        Poly(m, new float[]
        {
            x, y0 + h,
            x + w * 0.5f, y0 + h * 0.6f,
            x + w * 0.55f, y0 + h * 0.25f,
            x + w * 0.35f, y0,
            x - w * 0.35f, y0,
            x - w * 0.55f, y0 + h * 0.25f,
            x - w * 0.5f, y0 + h * 0.6f
        }, Leaf, LeafLight);
    }

    // ------------------------------------------------------------------ layers

    private Mesh BuildBack()
    {
        var m = new MeshBuilder();
        var rng = new System.Random(131);

        Disc(m, 0f, 60f, 150f, 110f, new Color(1f, 0.88f, 0.6f, 0.22f), new Color(1f, 0.88f, 0.6f, 0f), 36);
        Disc(m, 0f, 62f, 48f, 42f, new Color(1f, 0.92f, 0.66f, 0.3f), new Color(1f, 0.92f, 0.66f, 0f), 30);

        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 6; i++)
            {
                float x = side * (68f + i * 8.5f);
                float h = 18f + (float)rng.NextDouble() * 26f;
                Rect(m, x - 4.2f, -20f, x + 4.2f, h, Haze, BuildingHaze);
                for (float y = 6f; y < h - 3f; y += 6f)
                {
                    if (rng.NextDouble() > 0.4) continue;
                    float wx = x - 2.8f + (float)rng.NextDouble() * 4f;
                    Rect(m, wx, y, wx + 1.2f, y + 2.2f, WarmDeep, Warm);
                }
            }

            float dx = side * 78f;
            Rect(m, dx - 3f, 30f, dx + 3f, 40f, Haze, Color.Lerp(Teal, Haze, 0.45f));
            ShadedDome(m, dx, 40f, 7f, 8.5f, Color.Lerp(Teal, Haze, 0.45f), Color.Lerp(TealLight, Haze, 0.4f), Color.white);

            float mx = side * 93f;
            Rect(m, mx - 1.6f, -20f, mx + 1.6f, 58f, A(GoldShadow, 0.5f), A(GoldMid, 0.55f));
            Rect(m, mx - 3f, 58f, mx + 3f, 60f, A(GoldShadow, 0.55f), A(GoldMid, 0.55f));
            m.Tri(P(mx - 1.6f, 60f), P(mx, 68f), P(mx + 1.6f, 60f), A(GoldMid, 0.55f), A(GoldBright, 0.55f), A(GoldMid, 0.55f));
        }
        return m.ToMesh("MR_Shrine_Back");
    }

    private void Minaret(MeshBuilder m, float x)
    {
        RectLR(m, x - 2.8f, -20f, x, 56f, A(Dark, 0.42f), A(Dark, 0f));
        RectLR(m, x + 0.6f, -20f, x + 2.8f, 56f, A(GoldHi, 0f), A(GoldHi, 0.5f));
        Rect(m, x - 3f, -20f, x + 3f, 12f, A(Haze, 0.55f), A(Haze, 0f));

        for (int i = -2; i <= 2; i++)
        {
            Rect(m, x + i * 1.1f - 0.3f, 19.2f, x + i * 1.1f + 0.3f, 21.2f, A(TealLight, 0.95f), A(Cream, 0.95f));
            Rect(m, x + i * 1.1f - 0.3f, 37.2f, x + i * 1.1f + 0.3f, 39.2f, A(TealLight, 0.95f), A(Cream, 0.95f));
        }

        for (int i = -4; i <= 4; i++)
        {
            Color c = i % 2 == 0 ? GoldMid : Teal;
            m.Tri(P(x + i * 1.1f - 0.55f, 56f), P(x + i * 1.1f + 0.55f, 56f), P(x + i * 1.1f, 53.8f), c, c, A(c, 0.6f));
        }
        for (int i = -5; i <= 5; i++)
        {
            Rect(m, x + i * 0.9f - 0.12f, 58f, x + i * 0.9f + 0.12f, 59.1f, A(Dark, 0.9f), A(Dark, 0.9f));
        }

        Disc(m, x, 66f, 7f, 7f, A(Warm, 0.32f), A(Warm, 0f), 16);
        for (int i = -1; i <= 1; i++)
        {
            Poly(m, Arch(x + i * 1.3f, 60.2f, 0.4f, 62.4f, 64.2f), WarmDeep, Warm);
        }
        Disc(m, x, 82.4f, 0.7f, 0.7f, GoldBright, GoldMid, 8);
        Disc(m, x, 84.3f, 0.5f, 0.5f, GoldBright, GoldMid, 8);
    }

    private Mesh BuildFront()
    {
        var m = new MeshBuilder();
        var rng = new System.Random(211);

        ShadedDome(m, 0f, 55.8f, 19f, 21f, Dark, GoldBright, GoldHi);
        Rect(m, -19f, 55.8f, 19f, 57.2f, A(Dark, 0.5f), A(Dark, 0.1f));
        Disc(m, 0f, 82.4f, 0.8f, 0.8f, GoldBright, GoldMid, 8);

        for (int i = -3; i <= 3; i++)
        {
            Poly(m, Arch(i * 3.8f, 50f, 0.9f, 51.5f, 53f), A(WarmDeep, 0.9f), A(Warm, 0.9f));
        }
        for (int i = -7; i <= 7; i++)
        {
            Rect(m, i * 2f - 0.3f, 41.4f, i * 2f + 0.3f, 42.4f, A(TealLight, 0.9f), A(Cream, 0.9f));
        }

        Minaret(m, -41f);
        Minaret(m, 41f);

        Poly(m, Arch(0f, 8f, 6.1f, 25f, 34f), A(WarmDeep, 0.9f), A(GoldHi, 0.95f));
        for (int r = 0; r < 4; r++)
        {
            float y0 = 27f + r * 1.8f;
            int n = 5 - r;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) * 0.5f) * 2.2f;
                Color c = (i + r) % 2 == 0 ? GoldMid : Warm;
                m.Tri(P(x - 1f, y0 + 1.6f), P(x + 1f, y0 + 1.6f), P(x, y0), A(c, 0.85f), A(c, 0.85f), A(Dark, 0.5f));
            }
        }
        for (int i = -4; i <= 4; i++)
        {
            float x = i * 1.35f;
            float h = 2.2f + (float)rng.NextDouble() * 1.1f;
            Rect(m, x - 0.32f, 8f, x + 0.32f, 8f + h, new Color(0.25f, 0.12f, 0.1f, 0.95f), new Color(0.25f, 0.12f, 0.1f, 0.95f));
            Disc(m, x, 8f + h + 0.3f, 0.3f, 0.3f, new Color(0.25f, 0.12f, 0.1f, 0.95f), new Color(0.25f, 0.12f, 0.1f, 0.95f), 6);
        }
        for (int i = -2; i <= 2; i++)
        {
            Rect(m, i * 2.2f - 0.3f, 36.5f, i * 2.2f + 0.3f, 38.3f, A(TealLight, 0.9f), A(Cream, 0.9f));
        }

        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int i = 0; i < 15; i++)
            {
                float x = sx * (34f + i * 2f);
                float dx = sx * 49f;
                if (Mathf.Abs(x - dx) < 6.5f) continue;
                Rect(m, x - 0.45f, 28.2f, x + 0.45f, 30.2f, A(Cream, 0.95f), A(GoldHi, 0.95f));
            }
            for (int row = 0; row < 2; row++)
            {
                float y = 4f + row * 8f;
                for (int i = 0; i < 6; i++)
                {
                    float x = sx * (38f + i * 4.2f);
                    Poly(m, Arch(x, y + 4.4f, 0.9f, y + 4.9f, y + 6.3f), A(WarmDeep, 0.9f), A(Warm, 0.9f));
                }
            }
            ShadedDome(m, sx * 49f, 35f, 8.5f, 10f, Dark, GoldBright, GoldHi);
            Disc(m, sx * 49f, 47.3f, 0.5f, 0.5f, GoldBright, GoldMid, 6);
        }

        for (int sx = -1; sx <= 1; sx += 2)
        {
            Cypress(m, sx * 24.5f, -2f, 17f, 3.4f);
            Cypress(m, sx * 28.5f, -2f, 13f, 3f);
            Cypress(m, sx * 70f, -2f, 16f, 3.2f);
            Cypress(m, sx * 82f, -2f, 13f, 3f);
            Cypress(m, sx * 94f, -2f, 18f, 3.4f);
        }
        for (int i = -5; i <= 5; i++)
        {
            float x = i * 17f + (float)(rng.NextDouble() - 0.5) * 6f;
            if (Mathf.Abs(x) < 22f) continue;
            Disc(m, x, 2.5f, 7f, 4.8f, A(LeafLight, 0.96f), A(Leaf, 0.96f), 14);
        }
        for (int i = 0; i < 6; i++)
        {
            float x = (i < 3 ? -1 : 1) * (16f + (i % 3) * 22f);
            Rect(m, x - 0.12f, -2f, x + 0.12f, 9f, A(Dark, 0.9f), A(Dark, 0.9f));
            Disc(m, x, 10f, 2.6f, 2.6f, new Color(1f, 0.88f, 0.5f, 0.9f), new Color(1f, 0.88f, 0.5f, 0f), 10);
        }

        return m.ToMesh("MR_Shrine_Front");
    }

    /// <summary>Atmospheric haze over the whole shrine, thicker towards the ground. Drawn after the details and before the pigeons.</summary>
    private Mesh BuildVeil()
    {
        var m = new MeshBuilder();
        Rect(m, -115f, -20f, 115f, 30f, A(Haze, 0.62f), A(Haze, 0.2f));
        Rect(m, -115f, 30f, 115f, 95f, A(Haze, 0.2f), A(Haze, 0.04f));
        return m.ToMesh("MR_Shrine_Veil");
    }

    // ------------------------------------------------------------------ extra pigeons

    private void BuildFlock(Shader shader)
    {
        Mesh bodyMesh = BuildBirdBody();
        Mesh wingMesh = BuildBirdWing();
        meshes.Add(bodyMesh);
        meshes.Add(wingMesh);
        var material = new Material(shader);
        material.name = "MR_Shrine_Birds2";
        material.renderQueue = QueueNewBirds;
        materials.Add(material);

        birds = new Transform[BirdCount];
        wingsL = new Transform[BirdCount];
        wingsR = new Transform[BirdCount];
        phases = new float[BirdCount];
        speeds = new float[BirdCount];
        radii = new float[BirdCount];
        heights = new float[BirdCount];
        centers = new Vector3[3] { P(41f, 66f), P(-41f, 66f), P(0f, 82f) };

        for (int i = 0; i < BirdCount; i++)
        {
            var bird = new GameObject("Extra_Pigeon").transform;
            bird.SetParent(detailRoot, false);
            MakePart("Body", bodyMesh, material, bird);
            wingsL[i] = MakePart("WingL", wingMesh, material, bird);
            wingsR[i] = MakePart("WingR", wingMesh, material, bird);
            wingsR[i].localScale = new Vector3(-1f, 1f, 1f);
            birds[i] = bird;
            phases[i] = i * 0.9f;
            speeds[i] = 0.35f + (i % 5) * 0.06f;
            radii[i] = 12f + (i % 4) * 5f;
            heights[i] = -3f + (i % 5) * 3.5f;
        }
        AnimateFlock();
    }

    private void AnimateFlock()
    {
        if (birds == null) return;
        for (int i = 0; i < birds.Length; i++)
        {
            if (birds[i] == null) continue;
            Vector3 center = centers[i % centers.Length];
            float a = phases[i] + flockTime * speeds[i];
            Vector3 pos = center
                + tangent * (Mathf.Cos(a) * radii[i])
                + inward * (Mathf.Sin(a) * radii[i] * 0.55f)
                + Vector3.up * (heights[i] + Mathf.Sin(a * 2f) * 2.5f);
            Vector3 velocity = tangent * (-Mathf.Sin(a) * radii[i]) + inward * (Mathf.Cos(a) * radii[i] * 0.55f);
            birds[i].localPosition = pos;
            if (velocity.sqrMagnitude > 0.001f)
            {
                birds[i].localRotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);
            }
            float flap = 22f + Mathf.Sin(flockTime * (9f + i % 3) + phases[i]) * 38f;
            wingsL[i].localRotation = Quaternion.Euler(0f, 0f, -flap);
            wingsR[i].localRotation = Quaternion.Euler(0f, 0f, flap);
        }
    }

    private static Mesh BuildBirdBody()
    {
        var m = new MeshBuilder();
        Color tail = new Color(0.85f, 0.82f, 0.78f, 1f);
        m.Tri(new Vector3(-0.5f, 0f, -1.3f), new Vector3(0.5f, 0f, -1.3f), new Vector3(0f, 0f, 1.5f), Cream, Cream, Cream);
        m.Tri(new Vector3(-0.6f, 0f, -1.3f), new Vector3(0.6f, 0f, -1.3f), new Vector3(0f, 0f, -2.4f), tail, tail, tail);
        m.Quad(new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0.55f, 0.3f), new Vector3(0f, 0.35f, -1.4f), new Vector3(0f, -0.45f, -0.6f), Cream, Cream, tail, tail);
        return m.ToMesh("MR_Shrine_Bird_Body");
    }

    private static Mesh BuildBirdWing()
    {
        var m = new MeshBuilder();
        Color edge = new Color(0.88f, 0.82f, 0.74f, 1f);
        m.Quad(new Vector3(0f, 0f, 0.9f), new Vector3(-3.2f, 0f, 0.5f), new Vector3(-3f, 0f, -0.6f), new Vector3(0f, 0f, -1f), Cream, edge, edge, Cream);
        return m.ToMesh("MR_Shrine_Bird_Wing");
    }

    private void OnDestroy()
    {
        for (int i = 0; i < meshes.Count; i++)
        {
            if (meshes[i] != null) Destroy(meshes[i]);
        }
        for (int i = 0; i < materials.Count; i++)
        {
            if (materials[i] != null) Destroy(materials[i]);
        }
        meshes.Clear();
        materials.Clear();
        birds = null;
    }
}
