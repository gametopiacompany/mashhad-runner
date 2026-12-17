using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Roadside life on both sides of the BRT corridor, built in 96 m chunks ahead of the player: cotton-candy stalls
/// with kids queueing in front, balloon carts with a swaying bunch of balloons, small ferris wheels that turn with
/// kids in the cabins, kids playing catch, plus benches, bins and flower planters. Static parts are merged into one
/// mesh per chunk; kids, balloons, wheels and balls are small animated objects. Visual only.
/// </summary>
public sealed class MashhadRoadsideLife : MonoBehaviour
{
    private sealed class Anim
    {
        public Transform t;
        public int kind;
        public float phase;
        public Vector3 basePos;
        public Vector3 pa;
        public Vector3 pb;
    }

    private const float ChunkLength = 96f;
    private const float Ahead = 230f;
    private const float Behind = 40f;
    private const float GroundY = 0.12f;
    private const float PropX = 7f;
    private const float WheelRadius = 2f;
    private const float WheelHeight = 2.8f;

    private readonly Dictionary<int, GameObject> chunks = new Dictionary<int, GameObject>();
    private readonly List<int> removal = new List<int>();
    private readonly List<Anim> anims = new List<Anim>();
    private RunnerGame game;
    private Transform player;
    private float nextCheck;
    private int side;
    private float bx;
    private float zc;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadRoadsideLife>() != null) return;
        var host = new GameObject("MR_Roadside_Life");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadRoadsideLife>();
    }

    private void ClearAll()
    {
        foreach (var pair in chunks)
        {
            if (pair.Value != null) Destroy(pair.Value);
        }
        chunks.Clear();
        anims.Clear();
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + 0.25f;
            ManageChunks();
        }
        Animate();
    }

    private void ManageChunks()
    {
        if (game == null)
        {
            game = FindObjectOfType<RunnerGame>();
            player = null;
            ClearAll();
        }
        if (game == null) return;
        if (player == null)
        {
            GameObject go = GameObject.Find("Player");
            if (go == null) return;
            player = go.transform;
        }

        float z = player.position.z;
        int first = Mathf.FloorToInt((z - Behind) / ChunkLength);
        int last = Mathf.FloorToInt((z + Ahead) / ChunkLength);

        removal.Clear();
        foreach (var pair in chunks)
        {
            if (pair.Key < first || pair.Key > last + 1) removal.Add(pair.Key);
        }
        for (int i = 0; i < removal.Count; i++)
        {
            GameObject old = chunks[removal[i]];
            if (old != null) Destroy(old);
            chunks.Remove(removal[i]);
        }

        for (int index = Mathf.Max(first, 0); index <= last; index++)
        {
            if (chunks.ContainsKey(index)) continue;
            chunks[index] = BuildChunk(index);
            break;
        }
    }

    private void Animate()
    {
        if (Time.timeScale <= 0f) return;
        float now = Time.time;
        for (int i = anims.Count - 1; i >= 0; i--)
        {
            Anim a = anims[i];
            if (a.t == null)
            {
                anims.RemoveAt(i);
                continue;
            }
            switch (a.kind)
            {
                case 0:
                {
                    Vector3 p = a.basePos;
                    p.y += Mathf.Abs(Mathf.Sin(now * 5f + a.phase)) * 0.14f;
                    a.t.position = p;
                    a.t.rotation = Quaternion.Euler(0f, Mathf.Sin(now * 2f + a.phase) * 18f, 0f);
                    break;
                }
                case 1:
                    a.t.localRotation = Quaternion.Euler(Mathf.Sin(now * 1.3f + a.phase) * 5f, 0f, Mathf.Sin(now * 1.7f + a.phase) * 6f);
                    break;
                case 2:
                    a.t.rotation = Quaternion.Euler(0f, 0f, now * 16f);
                    break;
                case 3:
                    a.t.rotation = Quaternion.identity;
                    break;
                case 4:
                {
                    float k = Mathf.PingPong(now * 0.9f + a.phase, 1f);
                    Vector3 p = Vector3.Lerp(a.pa, a.pb, k);
                    p.y += 0.3f + 0.6f * Mathf.Sin(k * Mathf.PI);
                    a.t.position = p;
                    break;
                }
            }
        }
    }

    private void Add(Transform t, int kind, float phase, Vector3 pa, Vector3 pb)
    {
        var a = new Anim();
        a.t = t;
        a.kind = kind;
        a.phase = phase;
        a.basePos = t.position;
        a.pa = pa;
        a.pb = pb;
        anims.Add(a);
    }

    private Vector3 W(float lx, float ly, float lz)
    {
        return new Vector3(bx - side * lx, GroundY + ly, zc - side * lz);
    }

    private static Material M(string name, float r, float g, float b)
    {
        return MashhadMaterials.Get(name, new Color(r, g, b), 0.03f, 0.35f, 0f);
    }

    private static Material Shirt(int i)
    {
        switch (Mathf.Abs(i) % 6)
        {
            case 0: return M("MR_Det_ShirtRed", 0.9f, 0.25f, 0.22f);
            case 1: return M("MR_Det_ShirtBlue", 0.2f, 0.45f, 0.9f);
            case 2: return M("MR_Det_ShirtYellow", 1f, 0.8f, 0.2f);
            case 3: return M("MR_Det_ShirtGreen", 0.25f, 0.7f, 0.35f);
            case 4: return M("MR_Det_ShirtPurple", 0.6f, 0.4f, 0.85f);
            default: return M("MR_Det_ShirtOrange", 1f, 0.55f, 0.15f);
        }
    }

    private static Material Pants(int i)
    {
        switch (Mathf.Abs(i) % 3)
        {
            case 0: return M("MR_Det_PantsNavy", 0.2f, 0.28f, 0.5f);
            case 1: return M("MR_Det_PantsGrey", 0.45f, 0.48f, 0.52f);
            default: return M("MR_Det_PantsKhaki", 0.72f, 0.62f, 0.42f);
        }
    }

    private static Material Hair(int i)
    {
        switch (Mathf.Abs(i) % 3)
        {
            case 0: return M("MR_Det_HairBlack", 0.1f, 0.08f, 0.08f);
            case 1: return M("MR_Det_HairBrown", 0.42f, 0.26f, 0.14f);
            default: return M("MR_Det_HairBlond", 0.88f, 0.7f, 0.3f);
        }
    }

    private static Material Balloon(int i)
    {
        switch (Mathf.Abs(i) % 7)
        {
            case 0: return M("MR_Det_BalloonRed", 0.95f, 0.2f, 0.25f);
            case 1: return M("MR_Det_BalloonBlue", 0.2f, 0.5f, 0.95f);
            case 2: return M("MR_Det_BalloonYellow", 1f, 0.85f, 0.2f);
            case 3: return M("MR_Det_BalloonGreen", 0.25f, 0.8f, 0.4f);
            case 4: return M("MR_Det_BalloonPink", 1f, 0.5f, 0.75f);
            case 5: return M("MR_Det_BalloonOrange", 1f, 0.55f, 0.12f);
            default: return M("MR_Det_BalloonPurple", 0.65f, 0.4f, 0.9f);
        }
    }

    private static void AddFigure(MashhadMeshBatch b, Vector3 o, float s, Material shirt, Material pants, Material hair)
    {
        Material skin = M("MR_Det_Skin", 0.96f, 0.74f, 0.58f);
        b.Ellipsoid(pants, o + new Vector3(-0.09f, 0.23f, 0f) * s, new Vector3(0.08f, 0.23f, 0.08f) * s, 3, 6, false);
        b.Ellipsoid(pants, o + new Vector3(0.09f, 0.23f, 0f) * s, new Vector3(0.08f, 0.23f, 0.08f) * s, 3, 6, false);
        b.Ellipsoid(shirt, o + new Vector3(0f, 0.66f, 0f) * s, new Vector3(0.2f, 0.26f, 0.13f) * s, 4, 8, false);
        b.Ellipsoid(shirt, o + new Vector3(-0.25f, 0.66f, 0f) * s, new Vector3(0.06f, 0.2f, 0.06f) * s, 3, 6, false);
        b.Ellipsoid(shirt, o + new Vector3(0.25f, 0.66f, 0f) * s, new Vector3(0.06f, 0.2f, 0.06f) * s, 3, 6, false);
        b.Ellipsoid(skin, o + new Vector3(0f, 1.02f, 0f) * s, new Vector3(0.14f, 0.15f, 0.13f) * s, 4, 8, false);
        b.Ellipsoid(hair, o + new Vector3(0f, 1.1f, -0.01f) * s, new Vector3(0.15f, 0.1f, 0.14f) * s, 3, 8, false);
    }

    private void Kid(Transform root, Vector3 world, int style, bool hop, bool candy)
    {
        var b = new MashhadMeshBatch();
        AddFigure(b, Vector3.zero, 0.9f, Shirt(style), Pants(style), Hair(style));
        if (candy)
        {
            b.Cylinder(M("MR_Det_White", 0.98f, 0.96f, 0.94f), new Vector3(0.28f, 0.7f, 0.1f), new Vector3(0.3f, 1.1f, 0.12f), 0.015f, 0.015f, 4, false);
            b.Ellipsoid(M("MR_Det_Cotton", 1f, 0.72f, 0.84f), new Vector3(0.3f, 1.2f, 0.12f), new Vector3(0.14f, 0.12f, 0.14f), 3, 8, false);
        }
        GameObject go = b.Build("Kid", root, false);
        go.transform.position = world;
        if (hop) Add(go.transform, 0, style * 1.3f, Vector3.zero, Vector3.zero);
    }

    private GameObject BuildChunk(int index)
    {
        var root = new GameObject("MR_Roadside_" + index);
        root.transform.SetParent(transform, false);
        var batch = new MashhadMeshBatch();
        float z0 = index * ChunkLength;
        for (int s = -1; s <= 1; s += 2)
        {
            for (int slot = 0; slot < 2; slot++)
            {
                side = s;
                bx = s * PropX;
                zc = z0 + (slot == 0 ? 24f : 72f);
                int type = (index * 5 + slot * 2 + (s > 0 ? 3 : 0)) % 6;
                BuildProp(type, batch, root.transform, index * 31 + slot * 7 + (s > 0 ? 3 : 0));
            }
            side = s;
            bx = s * PropX;
            zc = z0 + 48f;
            if ((index + (s > 0 ? 1 : 0)) % 2 == 0) Planters(batch);
            else BenchAndBin(batch);
        }
        batch.Build("Static", root.transform, false);
        return root;
    }

    private void BuildProp(int type, MashhadMeshBatch batch, Transform root, int seed)
    {
        switch (type)
        {
            case 0: CottonCandy(batch, root, seed); break;
            case 1: BalloonStall(batch, root, seed); break;
            case 2: FerrisWheel(batch, root, seed); break;
            case 3: BallKids(batch, root, seed); break;
            case 4: Planters(batch); break;
            default: BenchAndBin(batch); break;
        }
    }

    private void CottonCandy(MashhadMeshBatch batch, Transform root, int seed)
    {
        Material wood = M("MR_Det_Wood", 0.62f, 0.40f, 0.24f);
        Material pink = M("MR_Det_Pink", 1f, 0.45f, 0.68f);
        Material white = M("MR_Det_White", 0.98f, 0.96f, 0.94f);
        Material cotton = M("MR_Det_Cotton", 1f, 0.72f, 0.84f);
        Material metal = M("MR_Det_Metal", 0.75f, 0.78f, 0.82f);

        batch.Box(wood, W(0f, 0.05f, 0f), new Vector3(1.7f, 0.1f, 2.5f));
        for (int i = 0; i < 6; i++)
        {
            batch.Box(i % 2 == 0 ? pink : white, W(0.55f, 0.55f, -1f + i * 0.4f), new Vector3(0.5f, 1f, 0.4f));
        }
        for (int sx = 0; sx < 2; sx++)
        {
            for (int sz = -1; sz <= 1; sz += 2)
            {
                batch.Box(metal, W(sx == 0 ? -0.6f : 0.85f, 1.2f, sz * 1.2f), new Vector3(0.09f, 2.4f, 0.09f));
            }
        }
        for (int i = 0; i < 8; i++)
        {
            Material stripe = i % 2 == 0 ? pink : white;
            batch.Box(stripe, W(0.1f, 2.42f, -1.4f + i * 0.4f), new Vector3(1.8f, 0.07f, 0.4f));
            batch.Box(stripe, W(1.02f, 2.28f, -1.4f + i * 0.4f), new Vector3(0.06f, 0.26f, 0.4f));
        }
        batch.Box(pink, W(0.2f, 3f, 0f), new Vector3(0.1f, 0.7f, 1.8f));
        batch.Ellipsoid(cotton, W(0.3f, 3f, -0.35f), new Vector3(0.05f, 0.28f, 0.35f), 4, 8, false);
        batch.Ellipsoid(cotton, W(0.3f, 3f, 0.3f), new Vector3(0.05f, 0.2f, 0.28f), 4, 8, false);
        batch.Cylinder(metal, W(0.55f, 1f, -0.4f), W(0.55f, 1.25f, -0.4f), 0.42f, 0.46f, 10, true);
        batch.Ellipsoid(cotton, W(0.55f, 1.55f, -0.4f), new Vector3(0.4f, 0.3f, 0.4f), 4, 8, false);
        batch.Box(wood, W(-0.3f, 1.3f, 0f), new Vector3(0.35f, 0.06f, 2.2f));
        for (int i = 0; i < 5; i++)
        {
            batch.Ellipsoid(cotton, W(-0.3f, 1.55f, -0.9f + i * 0.45f), new Vector3(0.16f, 0.2f, 0.16f), 3, 6, false);
        }
        AddFigure(batch, W(-0.05f, 0f, 0.7f), 1.45f, Shirt(seed), Pants(seed), Hair(seed));

        Kid(root, W(1.5f, 0f, -0.7f), seed + 1, true, true);
        Kid(root, W(1.8f, 0f, 0.2f), seed + 2, false, true);
        Kid(root, W(1.4f, 0f, 0.9f), seed + 3, true, false);
    }

    private void BalloonStall(MashhadMeshBatch batch, Transform root, int seed)
    {
        Material wood = M("MR_Det_Wood", 0.62f, 0.40f, 0.24f);
        Material top = M("MR_Det_CartTop", 0.2f, 0.65f, 0.8f);
        Material metal = M("MR_Det_Metal", 0.75f, 0.78f, 0.82f);

        batch.Box(wood, W(0f, 0.55f, 0f), new Vector3(0.9f, 0.9f, 1.8f));
        batch.Box(top, W(0f, 1.05f, 0f), new Vector3(1f, 0.08f, 1.9f));
        batch.Cylinder(metal, W(-0.15f, 0.2f, 0.86f), W(-0.15f, 0.2f, 1f), 0.2f, 0.2f, 8, true);
        batch.Cylinder(metal, W(-0.15f, 0.2f, -0.86f), W(-0.15f, 0.2f, -1f), 0.2f, 0.2f, 8, true);
        AddFigure(batch, W(-0.75f, 0f, 0f), 1.45f, Shirt(seed + 1), Pants(seed), Hair(seed + 2));

        var cluster = new GameObject("Balloons");
        cluster.transform.SetParent(root, false);
        cluster.transform.position = W(0.2f, 1.1f, 0f);
        var b = new MashhadMeshBatch();
        var rng = new System.Random(seed);
        Material cord = M("MR_Det_White", 0.98f, 0.96f, 0.94f);
        for (int i = 0; i < 14; i++)
        {
            float px = (float)(rng.NextDouble() * 1.1 - 0.55);
            float py = 1f + (float)rng.NextDouble() * 1.3f;
            float pz = (float)(rng.NextDouble() * 1.5 - 0.75);
            b.Cylinder(cord, Vector3.zero, new Vector3(px, py - 0.28f, pz), 0.008f, 0.008f, 4, false);
            b.Ellipsoid(Balloon(i + seed), new Vector3(px, py, pz), new Vector3(0.2f, 0.27f, 0.2f), 4, 8, false);
        }
        b.Build("BalloonMesh", cluster.transform, false);
        Add(cluster.transform, 1, seed * 0.37f, Vector3.zero, Vector3.zero);

        Kid(root, W(1.5f, 0f, -0.4f), seed + 4, true, false);
        Kid(root, W(1.7f, 0f, 0.5f), seed + 5, true, false);
    }

    private void FerrisWheel(MashhadMeshBatch batch, Transform root, int seed)
    {
        Material wood = M("MR_Det_Wood", 0.62f, 0.40f, 0.24f);
        Material frame = M("MR_Det_WheelFrame", 0.85f, 0.3f, 0.3f);
        Material rim = M("MR_Det_WheelRim", 0.2f, 0.55f, 0.9f);
        Material light = M("MR_Det_WheelLight", 1f, 0.9f, 0.4f);
        Material skin = M("MR_Det_Skin", 0.96f, 0.74f, 0.58f);

        Vector3 hub = W(0f, WheelHeight, 0f);
        batch.Box(wood, W(0f, 0.05f, 0f), new Vector3(3f, 0.1f, 1.6f));
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2)
            {
                batch.Cylinder(frame, new Vector3(hub.x + sx * 1.1f, GroundY + 0.1f, hub.z + sz * 0.4f), new Vector3(hub.x, hub.y, hub.z + sz * 0.15f), 0.07f, 0.07f, 6, false);
            }
        }

        var wheel = new GameObject("FerrisWheel");
        wheel.transform.SetParent(root, false);
        wheel.transform.position = hub;
        var wb = new MashhadMeshBatch();
        const int segments = 16;
        for (int i = 0; i < segments; i++)
        {
            float a0 = i * Mathf.PI * 2f / segments;
            float a1 = (i + 1) * Mathf.PI * 2f / segments;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * WheelRadius, Mathf.Sin(a0) * WheelRadius, 0f);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * WheelRadius, Mathf.Sin(a1) * WheelRadius, 0f);
            wb.Cylinder(rim, p0, p1, 0.05f, 0.05f, 5, false);
            if (i % 2 == 0) wb.Cylinder(rim, Vector3.zero, p0, 0.03f, 0.03f, 4, false);
            wb.Ellipsoid(light, p0, new Vector3(0.06f, 0.06f, 0.06f), 3, 5, false);
        }
        wb.Ellipsoid(frame, Vector3.zero, new Vector3(0.18f, 0.18f, 0.22f), 4, 8, false);
        wb.Build("WheelMesh", wheel.transform, false);
        Add(wheel.transform, 2, 0f, Vector3.zero, Vector3.zero);

        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI * 2f / 8f;
            var gondola = new GameObject("Gondola");
            gondola.transform.SetParent(wheel.transform, false);
            gondola.transform.localPosition = new Vector3(Mathf.Cos(a) * WheelRadius, Mathf.Sin(a) * WheelRadius, 0f);
            var gb = new MashhadMeshBatch();
            Material cabin = Balloon(k + seed);
            gb.Cylinder(frame, new Vector3(0f, 0f, 0f), new Vector3(-0.22f, -0.35f, 0f), 0.025f, 0.025f, 4, false);
            gb.Cylinder(frame, new Vector3(0f, 0f, 0f), new Vector3(0.22f, -0.35f, 0f), 0.025f, 0.025f, 4, false);
            gb.Box(cabin, new Vector3(0f, -0.5f, 0f), new Vector3(0.6f, 0.3f, 0.5f));
            gb.Ellipsoid(Shirt(k + seed), new Vector3(0f, -0.36f, 0f), new Vector3(0.15f, 0.15f, 0.12f), 3, 6, false);
            gb.Ellipsoid(skin, new Vector3(0f, -0.18f, 0f), new Vector3(0.1f, 0.1f, 0.1f), 3, 6, false);
            gb.Ellipsoid(Hair(k + seed), new Vector3(0f, -0.12f, 0f), new Vector3(0.105f, 0.06f, 0.105f), 3, 6, false);
            gb.Build("GondolaMesh", gondola.transform, false);
            Add(gondola.transform, 3, 0f, Vector3.zero, Vector3.zero);
        }

        Kid(root, W(2.3f, 0f, -0.6f), seed + 6, true, false);
        Kid(root, W(2.6f, 0f, 0.4f), seed + 7, true, true);
        Kid(root, W(2.2f, 0f, 1f), seed + 8, false, false);
    }

    private void BallKids(MashhadMeshBatch batch, Transform root, int seed)
    {
        BenchAt(batch, -0.8f, 0f);
        Vector3 a = W(1.9f, 0f, -1.3f);
        Vector3 b = W(1.9f, 0f, 1.3f);
        Kid(root, a, seed + 9, true, false);
        Kid(root, b, seed + 10, true, false);
        var ball = new MashhadMeshBatch();
        ball.Ellipsoid(M("MR_Det_Ball", 0.95f, 0.25f, 0.25f), Vector3.zero, new Vector3(0.13f, 0.13f, 0.13f), 4, 8, false);
        GameObject go = ball.Build("Ball", root, false);
        go.transform.position = a;
        Add(go.transform, 4, seed * 0.11f, a + Vector3.up * 0.7f, b + Vector3.up * 0.7f);
    }

    private void BenchAt(MashhadMeshBatch batch, float lx, float lz)
    {
        Material wood = M("MR_Det_Wood", 0.62f, 0.40f, 0.24f);
        Material metal = M("MR_Det_Metal", 0.75f, 0.78f, 0.82f);
        batch.Box(wood, W(lx, 0.45f, lz), new Vector3(0.5f, 0.08f, 1.5f));
        batch.Box(wood, W(lx - 0.25f, 0.8f, lz), new Vector3(0.06f, 0.45f, 1.5f));
        batch.Box(metal, W(lx, 0.22f, lz - 0.65f), new Vector3(0.4f, 0.44f, 0.06f));
        batch.Box(metal, W(lx, 0.22f, lz + 0.65f), new Vector3(0.4f, 0.44f, 0.06f));
    }

    private void BinAt(MashhadMeshBatch batch, float lx, float lz)
    {
        Material green = M("MR_Det_Bin", 0.2f, 0.55f, 0.3f);
        batch.Cylinder(green, W(lx, 0f, lz), W(lx, 0.85f, lz), 0.22f, 0.25f, 8, true);
    }

    private void BenchAndBin(MashhadMeshBatch batch)
    {
        BenchAt(batch, 0.3f, 0f);
        BinAt(batch, 0.3f, 1.3f);
    }

    private void Planters(MashhadMeshBatch batch)
    {
        Material clay = M("MR_Det_Clay", 0.78f, 0.42f, 0.28f);
        Material leaf = M("MR_Det_Shrub", 0.22f, 0.62f, 0.25f);
        for (int k = 0; k < 2; k++)
        {
            float lz = -0.8f + k * 1.6f;
            batch.Box(clay, W(0.6f, 0.25f, lz), new Vector3(0.7f, 0.5f, 0.7f));
            batch.Ellipsoid(leaf, W(0.6f, 0.75f, lz), new Vector3(0.4f, 0.35f, 0.4f), 4, 8, false);
            for (int f = 0; f < 5; f++)
            {
                float ang = f * Mathf.PI * 2f / 5f;
                batch.Ellipsoid(Balloon(f + k), W(0.6f + Mathf.Cos(ang) * 0.3f, 0.95f, lz + Mathf.Sin(ang) * 0.3f), new Vector3(0.07f, 0.07f, 0.07f), 3, 5, false);
            }
        }
    }
}
