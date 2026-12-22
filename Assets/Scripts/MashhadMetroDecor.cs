using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dresses the metro hall: realistic-looking trains (windows, doors, cab fronts with headlights and a METRO display,
/// roof air-conditioners and a path of coloured roof lights with arrows), a second train on the empty track, tiled
/// platforms with ceiling lights, STATION signs, lit wall billboards, info screens on the pillars, newspaper,
/// piroshki and tea stalls with vendors, benches, bins and ticket machines, and commuters who walk the platforms.
/// The lane trains here are drawn over the ones built by MashhadMetroRoofs (same positions), so gameplay is unchanged.
/// Visual only.
/// </summary>
[DefaultExecutionOrder(1150)]
public sealed class MashhadMetroDecor : MonoBehaviour
{
    private const float Ahead = 240f;
    private const float Behind = 40f;
    private const float LaneWidth = 2.2f;
    private const float Y0 = 0.46f;

    private sealed class Chunk
    {
        public GameObject root;
        public float z;
    }

    private static readonly Color Silver = new Color(0.9f, 0.92f, 0.95f);
    private static readonly Color Teal = new Color(0.06f, 0.55f, 0.55f);
    private static readonly Color Glass = new Color(0.1f, 0.18f, 0.26f);
    private static readonly Color WarmGlow = new Color(1f, 0.88f, 0.62f);
    private static readonly Color Dark = new Color(0.12f, 0.12f, 0.14f);
    private static readonly Color Gray = new Color(0.62f, 0.64f, 0.68f);
    private static readonly Color Yellow = new Color(0.98f, 0.8f, 0.1f);
    private static readonly Color White = new Color(0.97f, 0.97f, 0.95f);
    private static readonly Color Red = new Color(0.85f, 0.15f, 0.12f);
    private static readonly Color Cyan = new Color(0.3f, 0.95f, 1f);
    private static readonly Color Amber = new Color(1f, 0.65f, 0.2f);
    private static readonly Color Wood = new Color(0.45f, 0.3f, 0.18f);
    private static readonly Color WoodLight = new Color(0.7f, 0.5f, 0.3f);
    private static readonly Color WallCream = new Color(0.9f, 0.85f, 0.72f);
    private static readonly Color Copper = new Color(0.8f, 0.45f, 0.2f);
    private static readonly Color Green = new Color(0.12f, 0.55f, 0.32f);
    private static readonly Color Blue = new Color(0.12f, 0.3f, 0.6f);
    private static readonly Color TileLine = new Color(0.55f, 0.56f, 0.58f);

    private static readonly Color[] RoofPalette =
    {
        new Color(0.3f, 0.95f, 1f), new Color(1f, 0.95f, 0.8f), new Color(1f, 0.65f, 0.2f), new Color(1f, 0.4f, 0.7f)
    };

    private static readonly Color[] Papers =
    {
        new Color(0.85f, 0.2f, 0.18f), new Color(0.95f, 0.8f, 0.2f), new Color(0.2f, 0.45f, 0.85f),
        new Color(0.95f, 0.95f, 0.92f), new Color(0.25f, 0.65f, 0.4f), new Color(0.95f, 0.55f, 0.15f)
    };

    private static readonly Color[] Shirts =
    {
        new Color(0.85f, 0.3f, 0.25f), new Color(0.2f, 0.45f, 0.8f), new Color(0.9f, 0.75f, 0.2f), new Color(0.3f, 0.6f, 0.4f),
        new Color(0.55f, 0.3f, 0.6f), new Color(0.9f, 0.9f, 0.88f), new Color(0.15f, 0.15f, 0.2f), new Color(0.8f, 0.5f, 0.25f)
    };

    private static readonly Color[] Pants =
    {
        new Color(0.15f, 0.17f, 0.25f), new Color(0.25f, 0.22f, 0.2f), new Color(0.3f, 0.3f, 0.35f), new Color(0.12f, 0.12f, 0.14f)
    };

    private static readonly Color[] Skins =
    {
        new Color(0.95f, 0.76f, 0.6f), new Color(0.8f, 0.6f, 0.45f), new Color(0.65f, 0.45f, 0.32f)
    };

    private static readonly Color[] Hairs =
    {
        new Color(0.1f, 0.08f, 0.07f), new Color(0.3f, 0.18f, 0.1f), new Color(0.5f, 0.35f, 0.2f), new Color(0.75f, 0.72f, 0.7f)
    };

    private readonly List<Chunk> chunks = new List<Chunk>();
    private Transform player;
    private int nextZ;
    private float lastZ;
    private float nextFind;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadMetroDecor>() != null) return;
        var host = new GameObject("MR_Metro_Decor");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadMetroDecor>();
    }

    private static Vector3 V(float x, float y, float z)
    {
        return new Vector3(x, y, z);
    }

    private static float Rand(int seed)
    {
        float v = Mathf.Sin(seed * 12.9898f) * 43758.5453f;
        return v - Mathf.Floor(v);
    }

    private void ResetRoute(float z)
    {
        for (int i = 0; i < chunks.Count; i++)
        {
            if (chunks[i].root != null) Destroy(chunks[i].root);
        }
        chunks.Clear();
        nextZ = Mathf.Max(0, Mathf.FloorToInt(z / RouteMap.ChunkLength)) * RouteMap.ChunkLength;
        lastZ = z;
    }

    private void Update()
    {
        if (player == null)
        {
            if (Time.unscaledTime < nextFind) return;
            nextFind = Time.unscaledTime + 0.5f;
            GameObject go = GameObject.Find("Player");
            if (go == null) return;
            player = go.transform;
            ResetRoute(player.position.z);
        }

        float pz = player.position.z;
        if (pz < lastZ - 150f) ResetRoute(pz);
        lastZ = pz;

        while (pz + Ahead >= nextZ)
        {
            int s = nextZ;
            if (RouteMap.ZoneAt(s) == RouteZone.Metro) chunks.Add(BuildChunk(s));
            nextZ = s + RouteMap.ChunkLength;
        }

        for (int i = chunks.Count - 1; i >= 0; i--)
        {
            if (chunks[i].root == null || chunks[i].z < pz - Behind)
            {
                if (chunks[i].root != null) Destroy(chunks[i].root);
                chunks.RemoveAt(i);
            }
        }
    }

    private Chunk BuildChunk(int s)
    {
        int e = s + RouteMap.ChunkLength;
        var container = new GameObject("Metro Decor " + s);
        var b = new MeshBatcher(V(0f, 0f, e), false);

        for (int k = 0; k < 3; k++)
        {
            float z0, z1;
            int lane;
            LaneSeg(s, k, out z0, out z1, out lane);
            LaneTrain(b, lane * LaneWidth, z0, z1);
        }

        int trainSide = (Mathf.Abs(s / RouteMap.ChunkLength) % 2 == 0) ? -1 : 1;
        SideTrain(b, trainSide * 11f, -trainSide, s + 3f, e - 3f, false);
        SideTrain(b, -trainSide * 11f, trainSide, s + 14f, e - 24f, true);

        Hall(b, s, e);
        Stalls(b, s, container.transform);
        Commuters(s, e, container.transform);

        b.Build("Metro Decor Mesh " + s).transform.SetParent(container.transform, true);
        return new Chunk { root = container, z = e };
    }

    // Same layout as MashhadMetroRoofs.SegAt.
    private static void LaneSeg(int chunkStart, int k, out float z0, out float z1, out int lane)
    {
        int ci = chunkStart / RouteMap.ChunkLength;
        z0 = chunkStart + 22f + k * 48f + Rand(ci * 7 + k) * 8f;
        z1 = z0 + 17f + Rand(ci * 13 + k * 5) * 6f;
        lane = Mathf.FloorToInt(Rand(ci * 3 + k * 11) * 3f) - 1;
    }

    // ------------------------------------------------------------------ trains

    private static void RoofLights(MeshBatcher b, float x, float halfWidth, float z0, float z1, float y)
    {
        int i = 0;
        for (float z = z0 + 0.6f; z < z1 - 0.3f; z += 0.9f, i++)
        {
            b.Box(V(x - halfWidth, y, z), V(0.12f, 0.07f, 0.12f), RoofPalette[i % RoofPalette.Length], 0.3f, 0f, 2.6f);
            b.Box(V(x + halfWidth, y, z + 0.45f), V(0.12f, 0.07f, 0.12f), RoofPalette[(i + 2) % RoofPalette.Length], 0.3f, 0f, 2.6f);
        }
        b.Box(V(x, y - 0.01f, (z0 + z1) * 0.5f), V(0.1f, 0.04f, z1 - z0 - 0.6f), Cyan, 0.3f, 0f, 1.8f);
        for (float z = z0 + 3f; z < z1 - 1.5f; z += 5f)
        {
            b.BoxRot(V(x - halfWidth * 0.3f, y, z), V(0.55f, 0.05f, 0.1f), Quaternion.Euler(0f, -35f, 0f), Amber, 0.3f, 2f);
            b.BoxRot(V(x + halfWidth * 0.3f, y, z), V(0.55f, 0.05f, 0.1f), Quaternion.Euler(0f, 35f, 0f), Amber, 0.3f, 2f);
        }
    }

    private static void LaneTrain(MeshBatcher b, float x, float z0, float z1)
    {
        float zc = (z0 + z1) * 0.5f;
        float len = z1 - z0;
        float roof = MashhadMetroRoofs.RoofHeight;

        for (int sd = -1; sd <= 1; sd += 2)
        {
            float fx = x + sd * 1.01f;
            b.Box(V(x + sd * 1.005f, 0.14f, zc), V(0.05f, 0.28f, len), Dark, 0.3f);
            b.Box(V(x + sd * 1.012f, 1.32f, zc), V(0.04f, 0.12f, len), Teal, 0.4f, 0f, 0.3f);
            int index = 0;
            for (float z = z0 + 1.6f; z < z1 - 1.6f; z += 1.7f, index++)
            {
                if (index % 4 == 2)
                {
                    b.Box(V(fx + sd * 0.01f, 0.7f, z), V(0.05f, 1f, 1.2f), Teal, 0.4f);
                    b.Box(V(fx + sd * 0.03f, 0.85f, z), V(0.03f, 0.55f, 0.7f), WarmGlow, 0.7f, 0f, 0.8f);
                    b.Box(V(fx + sd * 0.02f, 0.7f, z - 0.62f), V(0.03f, 1f, 0.04f), Yellow, 0.3f);
                    b.Box(V(fx + sd * 0.02f, 0.7f, z + 0.62f), V(0.03f, 1f, 0.04f), Yellow, 0.3f);
                }
                else
                {
                    b.Box(V(fx, 0.88f, z), V(0.03f, 0.52f, 1.15f), Dark, 0.3f);
                    b.Box(V(fx + sd * 0.012f, 0.88f, z), V(0.03f, 0.42f, 1f), WarmGlow, 0.7f, 0f, 0.9f);
                }
            }
        }

        b.Box(V(x, 0.85f, z0 - 0.03f), V(1.7f, 0.55f, 0.06f), Glass, 0.8f, 0f, 0.1f);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            b.Box(V(x + sx * 0.7f, 0.4f, z0 - 0.035f), V(0.28f, 0.16f, 0.06f), White, 0.3f, 0f, 2.2f);
            b.Box(V(x + sx * 0.7f, 0.4f, z1 + 0.035f), V(0.28f, 0.16f, 0.06f), Red, 0.3f, 0f, 1.5f);
        }
        for (int i = 0; i < 10; i++)
        {
            b.Box(V(x - 0.9f + i * 0.2f, 0.08f, z0 - 0.03f), V(0.2f, 0.14f, 0.05f), i % 2 == 0 ? Yellow : Dark, 0.3f);
        }
        DotFont.Draw(b, "METRO", V(x, 1.3f, z0 - 0.04f), 0.04f, 0.03f, Amber, 2f);

        for (float z = z0 + 3f; z < z1 - 2f; z += 6f)
        {
            b.Box(V(x - 0.55f, roof + 0.12f, z), V(0.45f, 0.1f, 1.3f), Gray, 0.4f);
            b.Box(V(x + 0.55f, roof + 0.12f, z + 2f), V(0.45f, 0.1f, 1.3f), Gray, 0.4f);
        }
        RoofLights(b, x, 0.85f, z0, z1, roof + 0.1f);
    }

    private static void SideTrain(MeshBatcher b, float trainX, int fs, float zlo, float zhi, bool body)
    {
        float len = zhi - zlo;
        float zc = (zlo + zhi) * 0.5f;
        float x0 = trainX + fs * 1.5f;

        if (body)
        {
            b.Box(V(trainX, 2f, zc), V(3f, 3.4f, len), Silver, 0.5f);
            b.Box(V(trainX, 3.78f, zc), V(2.9f, 0.1f, len), Gray, 0.4f);
        }

        b.Box(V(x0 + fs * 0.035f, 3.15f, zc), V(0.05f, 0.18f, len), Teal, 0.4f, 0f, 0.3f);
        b.Box(V(x0 + fs * 0.03f, 0.55f, zc), V(0.06f, 0.45f, len), Dark, 0.3f);

        int cars = Mathf.Max(1, Mathf.RoundToInt(len / 21f));
        float cl = len / cars;
        for (int i = 0; i < cars; i++)
        {
            float cs = zlo + i * cl;
            if (i > 0) b.Box(V(trainX, 2f, cs), V(3.04f, 3.3f, 0.5f), Dark, 0.3f);

            for (float o = 1.6f; o < cl - 1.2f; o += 1.9f)
            {
                bool door = Mathf.Abs(o - cl * 0.22f) < 1.4f || Mathf.Abs(o - cl * 0.78f) < 1.4f;
                if (door) continue;
                b.Box(V(x0 + fs * 0.03f, 2.5f, cs + o), V(0.06f, 1f, 1.58f), Dark, 0.3f);
                b.Box(V(x0 + fs * 0.05f, 2.5f, cs + o), V(0.05f, 0.9f, 1.46f), WarmGlow, 0.7f, 0f, 0.8f);
            }

            for (int d = 0; d < 2; d++)
            {
                float dz = cs + cl * (d == 0 ? 0.22f : 0.78f);
                b.Box(V(x0 + fs * 0.04f, 1.7f, dz), V(0.07f, 2.5f, 1.5f), Teal, 0.4f);
                b.Box(V(x0 + fs * 0.07f, 2.1f, dz), V(0.05f, 1.2f, 0.9f), WarmGlow, 0.7f, 0f, 0.9f);
                b.Box(V(x0 + fs * 0.06f, 1.7f, dz - 0.78f), V(0.05f, 2.5f, 0.05f), Yellow, 0.3f);
                b.Box(V(x0 + fs * 0.06f, 1.7f, dz + 0.78f), V(0.05f, 2.5f, 0.05f), Yellow, 0.3f);
            }

            b.Box(V(trainX - 0.7f, 3.92f, cs + cl * 0.3f), V(0.9f, 0.3f, 2.6f), Gray, 0.4f);
            b.Box(V(trainX + 0.7f, 3.92f, cs + cl * 0.7f), V(0.9f, 0.3f, 2.6f), Gray, 0.4f);
        }

        b.Box(V(trainX, 2.5f, zlo - 0.03f), V(2.6f, 1f, 0.06f), Glass, 0.8f, 0f, 0.1f);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            b.Box(V(trainX + sx * 1.1f, 1f, zlo - 0.035f), V(0.4f, 0.25f, 0.06f), White, 0.3f, 0f, 2.4f);
            b.Box(V(trainX + sx * 1.1f, 1f, zhi + 0.035f), V(0.4f, 0.25f, 0.06f), Red, 0.3f, 0f, 1.6f);
        }
        for (int i = 0; i < 12; i++)
        {
            b.Box(V(trainX - 1.3f + i * 0.24f, 0.55f, zlo - 0.03f), V(0.24f, 0.3f, 0.05f), i % 2 == 0 ? Yellow : Dark, 0.3f);
        }
        DotFont.Draw(b, "METRO", V(trainX, 3.35f, zlo - 0.05f), 0.07f, 0.04f, Amber, 2f);

        RoofLights(b, trainX, 1.3f, zlo, zhi, 3.85f);
    }

    // ------------------------------------------------------------------ hall

    private static void Hall(MeshBatcher b, int s, int e)
    {
        var adColors = new[] { new Color(0.95f, 0.5f, 0.15f), new Color(0.2f, 0.6f, 0.85f), new Color(0.85f, 0.25f, 0.4f), new Color(0.3f, 0.75f, 0.4f) };
        for (int side = -1; side <= 1; side += 2)
        {
            for (float z = s; z < e; z += 2f)
            {
                b.Box(V(side * 6.4f, Y0 + 0.002f, z), V(4.1f, 0.015f, 0.05f), TileLine, 0.3f);
            }
            for (float z = s + 4f; z < e; z += 8f)
            {
                b.Box(V(side * 6.4f, 7.33f, z), V(1.8f, 0.06f, 0.5f), WarmGlow, 0.2f, 0f, 2.2f);
            }

            int index = 0;
            for (float z = s + 8f; z < e; z += 16f, index++)
            {
                b.Box(V(side * 13.02f, 5.3f, z), V(0.1f, 2f, 4.2f), Dark, 0.3f);
                b.Box(V(side * 12.97f, 5.3f, z), V(0.06f, 1.8f, 4f), adColors[(index + (side > 0 ? 1 : 0)) % adColors.Length], 0.4f, 0f, 1.3f);

                b.Box(V(side * 7.52f, 2.5f, z), V(0.06f, 1.15f, 0.9f), Dark, 0.3f);
                b.Box(V(side * 7.49f, 2.5f, z), V(0.05f, 0.95f, 0.7f), Cyan, 0.4f, 0f, 1.2f);
                b.CylinderRot(V(side * 7.52f, 3.6f, z), 0.3f, 0.05f, Quaternion.Euler(0f, 0f, 90f), White, 0.5f);
            }

            for (int k = 0; k < 2; k++)
            {
                float z = s + 40f + k * 80f;
                b.Box(V(side * 6.4f, 6.0f, z), V(3.8f, 0.85f, 0.12f), Blue, 0.4f);
                b.Box(V(side * 5.2f, 6.9f, z), V(0.05f, 1.1f, 0.05f), Gray, 0.4f);
                b.Box(V(side * 7.6f, 6.9f, z), V(0.05f, 1.1f, 0.05f), Gray, 0.4f);
                DotFont.Draw(b, "STATION", V(side * 6.4f, 6.0f, z - 0.09f), 0.08f, 0.04f, White, 1.4f);
            }
        }
    }

    // ------------------------------------------------------------------ stalls and people

    private void Stalls(MeshBatcher b, int s, Transform parent)
    {
        int ci = s / RouteMap.ChunkLength;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int k = 1; k < 10; k++)
            {
                float z = s + k * 16f;
                int type = Mathf.FloorToInt(Rand(ci * 31 + k * 7 + (side > 0 ? 3 : 0)) * 7f);
                int seed = ci * 100 + k * 2 + (side > 0 ? 1 : 0);
                float vendorYaw = -side * 90f;
                float customerYaw = side * 90f;

                if (type == 0 || type == 5)
                {
                    NewsStall(b, side, z);
                    Person(parent, V(side * 7.95f, Y0, z), vendorYaw, seed, 0f, 0f, 0f);
                    if (k % 2 == 0) Person(parent, V(side * 6.35f, Y0, z + 0.4f), customerYaw, seed + 50, 0f, 0f, 0f);
                }
                else if (type == 1)
                {
                    PiroshkiCart(b, side, z);
                    Person(parent, V(side * 8.05f, Y0, z), vendorYaw, seed, 0f, 0f, 0f);
                    Person(parent, V(side * 6.3f, Y0, z - 0.3f), customerYaw, seed + 50, 0f, 0f, 0f);
                }
                else if (type == 2)
                {
                    TeaStall(b, side, z);
                    Person(parent, V(side * 7.95f, Y0, z), vendorYaw, seed, 0f, 0f, 0f);
                }
                else if (type == 3)
                {
                    BenchAndBin(b, side, z);
                    Person(parent, V(side * 7.4f, Y0 + 0.45f, z - 0.4f), customerYaw, seed, 0f, 0f, 0f, true);
                }
                else if (type == 4)
                {
                    TicketMachines(b, side, z);
                    Person(parent, V(side * 6.9f, Y0, z + 0.6f), customerYaw, seed + 50, 0f, 0f, 0f);
                }
                else
                {
                    AdStand(b, side, z, k);
                }
            }
        }
    }

    private static void NewsStall(MeshBatcher b, int side, float z)
    {
        float cx = side * 7.3f;
        b.Box(V(cx, Y0 + 0.5f, z), V(0.7f, 1f, 2.4f), Wood, 0.2f);
        b.Box(V(cx, Y0 + 1.03f, z), V(0.95f, 0.06f, 2.6f), WoodLight, 0.3f);
        b.Box(V(side * 8.25f, Y0 + 1.3f, z), V(0.1f, 2.6f, 2.6f), WallCream, 0.2f);
        for (int i = 0; i < 7; i++)
        {
            b.Box(V(side * 7.7f, Y0 + 2.5f, z - 1.2f + i * 0.4f), V(1.8f, 0.1f, 0.4f), i % 2 == 0 ? Red : White, 0.3f);
        }
        for (int i = 0; i < 5; i++)
        {
            b.Box(V(cx, Y0 + 1.12f, z - 1f + i * 0.5f), V(0.4f, 0.1f, 0.35f), Papers[i % Papers.Length], 0.2f);
        }
        for (int r = 0; r < 2; r++)
        {
            for (int c = 0; c < 6; c++)
            {
                b.Box(V(side * 8.17f, Y0 + 1.5f + r * 0.45f, z - 1f + c * 0.4f), V(0.03f, 0.32f, 0.26f), Papers[(r * 6 + c) % Papers.Length], 0.2f);
            }
        }
        b.Box(V(side * 6.9f, Y0 + 1.25f, z - 1.3f), V(0.08f, 2.5f, 0.08f), Dark, 0.3f);
        b.Box(V(side * 6.9f, Y0 + 1.25f, z + 1.3f), V(0.08f, 2.5f, 0.08f), Dark, 0.3f);
        b.Box(V(cx, Y0 + 3f, z - 1.45f), V(1.8f, 0.7f, 0.08f), Blue, 0.4f);
        DotFont.Draw(b, "NEWS", V(cx, Y0 + 3f, z - 1.5f), 0.07f, 0.04f, White, 1.2f);
    }

    private static void PiroshkiCart(MeshBatcher b, int side, float z)
    {
        float cx = side * 7.1f;
        b.Box(V(cx, Y0 + 0.6f, z), V(1.2f, 0.9f, 1.8f), WallCream, 0.3f);
        b.Box(V(cx, Y0 + 0.2f, z), V(1.25f, 0.2f, 1.85f), Wood, 0.2f);
        b.Box(V(cx - side * 0.1f, Y0 + 1.2f, z), V(0.9f, 0.5f, 1.5f), new Color(0.75f, 0.92f, 0.96f), 0.8f, 0f, 0.25f);
        for (int i = 0; i < 6; i++)
        {
            b.Sphere(V(cx - side * 0.1f, Y0 + 1.1f, z - 0.6f + i * 0.24f), V(0.2f, 0.1f, 0.14f), new Color(0.85f, 0.6f, 0.2f), 0.4f);
        }
        for (int i = -1; i <= 1; i += 2)
        {
            b.CylinderRot(V(cx, Y0 + 0.22f, z + i * 0.7f), 0.22f, 0.1f, Quaternion.Euler(0f, 0f, 90f), Dark, 0.2f);
        }
        b.Cylinder(V(cx, Y0 + 1.7f, z - 0.4f), 0.03f, 1.6f, Gray, 0.5f);
        b.Sphere(V(cx, Y0 + 2.5f, z - 0.4f), V(2.2f, 0.5f, 2.2f), new Color(0.95f, 0.5f, 0.15f), 0.3f);
        b.Sphere(V(cx, Y0 + 2.62f, z - 0.4f), V(1.1f, 0.3f, 1.1f), White, 0.3f);
        b.Box(V(cx, Y0 + 3.2f, z - 1.4f), V(2.7f, 0.5f, 0.08f), Red, 0.4f);
        DotFont.Draw(b, "PIROSHKI", V(cx, Y0 + 3.2f, z - 1.45f), 0.055f, 0.04f, White, 1.2f);
    }

    private static void TeaStall(MeshBatcher b, int side, float z)
    {
        float cx = side * 7.3f;
        b.Box(V(cx, Y0 + 0.45f, z), V(0.7f, 0.9f, 1.8f), Wood, 0.2f);
        b.Cylinder(V(cx, Y0 + 1.25f, z - 0.4f), 0.2f, 0.6f, Copper, 0.7f, 0.6f);
        b.Sphere(V(cx, Y0 + 1.62f, z - 0.4f), V(0.3f, 0.3f, 0.3f), Copper, 0.7f, 0.6f);
        b.Cylinder(V(cx - side * 0.2f, Y0 + 1.1f, z - 0.4f), 0.04f, 0.3f, Copper, 0.7f, 0.6f);
        b.Box(V(cx, Y0 + 0.95f, z + 0.4f), V(0.5f, 0.04f, 0.6f), Gray, 0.6f);
        for (int i = 0; i < 6; i++)
        {
            b.Cylinder(V(cx - side * 0.1f + (i % 2) * 0.12f, Y0 + 1f, z + 0.2f + (i / 2) * 0.15f), 0.04f, 0.08f, new Color(0.9f, 0.55f, 0.15f), 0.8f, 0f, 0.4f);
        }
        b.Box(V(side * 8.2f, Y0 + 1.4f, z), V(0.04f, 1.6f, 1.8f), new Color(0.65f, 0.1f, 0.15f), 0.3f);
        for (int i = 0; i < 4; i++)
        {
            b.Box(V(side * 8.17f, Y0 + 0.9f + i * 0.4f, z), V(0.03f, 0.06f, 1.6f), new Color(0.9f, 0.75f, 0.35f), 0.4f);
        }
        b.Box(V(side * 7.6f, Y0 + 2.4f, z), V(1.6f, 0.08f, 2.2f), Green, 0.3f);
        b.Box(V(cx, Y0 + 2.9f, z - 1.2f), V(2f, 0.8f, 0.08f), new Color(0.1f, 0.4f, 0.25f), 0.4f);
        DotFont.Draw(b, "TEA", V(cx, Y0 + 2.9f, z - 1.25f), 0.1f, 0.04f, White, 1.2f);
    }

    private static void BenchAndBin(MeshBatcher b, int side, float z)
    {
        b.Box(V(side * 7.4f, Y0 + 0.45f, z), V(0.5f, 0.08f, 2f), WoodLight, 0.3f);
        b.Box(V(side * 7.7f, Y0 + 0.8f, z), V(0.08f, 0.6f, 2f), Wood, 0.2f);
        b.Box(V(side * 7.4f, Y0 + 0.22f, z - 0.85f), V(0.4f, 0.44f, 0.08f), Dark, 0.3f);
        b.Box(V(side * 7.4f, Y0 + 0.22f, z + 0.85f), V(0.4f, 0.44f, 0.08f), Dark, 0.3f);
        b.Cylinder(V(side * 7.5f, Y0 + 0.45f, z + 1.5f), 0.22f, 0.9f, Green, 0.3f);
        b.Cylinder(V(side * 7.5f, Y0 + 0.4f, z - 1.5f), 0.25f, 0.8f, new Color(0.7f, 0.4f, 0.3f), 0.3f);
        b.Sphere(V(side * 7.5f, Y0 + 1f, z - 1.5f), V(0.8f, 0.7f, 0.8f), new Color(0.2f, 0.55f, 0.25f), 0.2f);
    }

    private static void TicketMachines(MeshBatcher b, int side, float z)
    {
        for (int i = -1; i <= 1; i += 2)
        {
            float zz = z + i * 0.7f;
            b.Box(V(side * 7.8f, Y0 + 0.9f, zz), V(0.5f, 1.8f, 0.6f), Blue, 0.5f);
            b.Box(V(side * 7.53f, Y0 + 1.3f, zz), V(0.04f, 0.5f, 0.4f), Cyan, 0.5f, 0f, 1.5f);
            b.Box(V(side * 7.53f, Y0 + 0.8f, zz), V(0.05f, 0.1f, 0.3f), Dark, 0.3f);
        }
        b.Box(V(side * 8.2f, Y0 + 1.4f, z), V(0.06f, 1.6f, 1.2f), Dark, 0.3f);
        b.Box(V(side * 8.16f, Y0 + 1.4f, z), V(0.05f, 1.4f, 1f), Papers[(int)(z / 16f) % Papers.Length], 0.4f, 0f, 0.6f);
    }

    private static void AdStand(MeshBatcher b, int side, float z, int k)
    {
        var colors = new[] { new Color(0.95f, 0.5f, 0.15f), new Color(0.2f, 0.6f, 0.85f), new Color(0.85f, 0.25f, 0.4f), new Color(0.3f, 0.75f, 0.4f) };
        b.Box(V(side * 7.9f, Y0 + 1.15f, z), V(0.2f, 2.3f, 1.4f), Dark, 0.3f);
        b.Box(V(side * 7.76f, Y0 + 1.15f, z), V(0.05f, 2f, 1.2f), colors[k % colors.Length], 0.4f, 0f, 1.4f);
    }

    private static void Person(Transform parent, Vector3 pos, float yaw, int seed, float z0, float z1, float speed, bool sitting = false)
    {
        Color shirt = Shirts[seed % Shirts.Length];
        Color pants = Pants[(seed / 3) % Pants.Length];
        Color skin = Skins[(seed / 2) % Skins.Length];
        Color hair = Hairs[(seed / 5) % Hairs.Length];
        bool walker = speed > 0f;

        var root = new GameObject("Metro Person").transform;
        root.SetParent(parent, false);
        root.position = pos;

        float hip = sitting ? 0.1f : 0.85f;
        var body = new MeshBatcher(pos, false);
        body.Sphere(pos + V(0f, hip + 0.3f, 0f), V(0.46f, 0.7f, 0.3f), shirt, 0.1f);
        body.Sphere(pos + V(0f, hip + 0.85f, 0f), V(0.27f, 0.3f, 0.27f), skin, 0.1f);
        body.Sphere(pos + V(0f, hip + 0.97f, -0.01f), V(0.29f, 0.2f, 0.29f), hair, 0.1f);
        for (int side = -1; side <= 1; side += 2)
        {
            body.Sphere(pos + V(side * 0.28f, hip + 0.25f, 0f), V(0.12f, 0.55f, 0.12f), shirt, 0.1f);
        }
        if (sitting)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                body.Sphere(pos + V(side * 0.1f, 0.12f, 0.22f), V(0.15f, 0.15f, 0.5f), pants, 0.1f);
                body.Sphere(pos + V(side * 0.1f, -0.2f, 0.46f), V(0.14f, 0.5f, 0.14f), pants, 0.1f);
            }
        }
        else if (!walker)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                body.Sphere(pos + V(side * 0.1f, 0.42f, 0f), V(0.15f, 0.85f, 0.16f), pants, 0.1f);
                body.Sphere(pos + V(side * 0.1f, 0.05f, 0.05f), V(0.16f, 0.1f, 0.3f), Dark, 0.1f);
            }
        }
        body.Build("Body").transform.SetParent(root, true);

        var person = root.gameObject.AddComponent<MashhadMetroPerson>();
        if (walker)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 hipPos = pos + V(side * 0.1f, 0.85f, 0f);
                var leg = new MeshBatcher(hipPos, false);
                leg.Sphere(hipPos + V(0f, -0.4f, 0f), V(0.15f, 0.85f, 0.16f), pants, 0.1f);
                leg.Sphere(hipPos + V(0f, -0.8f, 0.05f), V(0.16f, 0.1f, 0.3f), Dark, 0.1f);
                Transform legTransform = leg.Build("Leg").transform;
                legTransform.SetParent(root, true);
                if (side < 0) person.legL = legTransform;
                else person.legR = legTransform;
            }
            person.z0 = z0;
            person.z1 = z1;
            person.speed = speed;
            person.dir = yaw < 90f ? 1f : -1f;
        }
        root.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private void Commuters(int s, int e, Transform parent)
    {
        int ci = s / RouteMap.ChunkLength;
        for (int i = 0; i < 8; i++)
        {
            int side = i % 2 == 0 ? 1 : -1;
            float x = side * (5f + Rand(ci * 17 + i) * 1.5f);
            float z = s + 6f + Rand(ci * 19 + i) * (e - s - 12f);
            float speed = 0.9f + Rand(ci * 23 + i) * 0.6f;
            float yaw = Rand(ci * 29 + i) < 0.5f ? 0f : 180f;
            Person(parent, V(x, Y0, z), yaw, ci * 40 + i + 7, s + 4f, e - 4f, speed);
        }
        for (int i = 0; i < 4; i++)
        {
            int side = i % 2 == 0 ? 1 : -1;
            float z = s + 12f + Rand(ci * 37 + i) * (e - s - 24f);
            Person(parent, V(side * 5f, Y0, z), side * 90f, ci * 60 + i + 3, 0f, 0f, 0f);
        }
    }
}
