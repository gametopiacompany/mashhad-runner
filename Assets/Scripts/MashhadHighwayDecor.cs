using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Roadside of the highway (ring road) zone, built per 160 m chunk. Six chunks per zone, each with a fixed plan for the
/// left and right side: WONDERLAND fun fair (gate, turning Ferris wheel, carousel, circus tent, string lights), fun fair
/// part two (roller coaster with a moving train, drop tower) with the PLAY PARK playground, the big IRAN MALL, MEGA MART
/// and HYPER STAR stores, a PETROL station and a heavy-vehicle TRUCK GARAGE with a crane and parked trucks. Big pylon
/// signs face the approaching runner. Visual only.
/// </summary>
[DefaultExecutionOrder(1150)]
public sealed class MashhadHighwayDecor : MonoBehaviour
{
    private const float Ahead = 260f;
    private const float Behind = 40f;

    private sealed class Chunk
    {
        public GameObject root;
        public float z;
    }

    private static readonly int[,] Plan = { { 0, 4 }, { 1, 3 }, { 2, 5 }, { 3, 0 }, { 4, 2 }, { 1, 5 } };

    private static readonly Color Steel = new Color(0.62f, 0.64f, 0.68f);
    private static readonly Color Dark = new Color(0.12f, 0.12f, 0.14f);
    private static readonly Color Asphalt = new Color(0.17f, 0.17f, 0.19f);
    private static readonly Color White = new Color(0.97f, 0.97f, 0.95f);
    private static readonly Color WarmGlow = new Color(1f, 0.88f, 0.62f);
    private static readonly Color GlassBlue = new Color(0.35f, 0.62f, 0.85f);
    private static readonly Color Glass = new Color(0.1f, 0.18f, 0.26f);
    private static readonly Color Cream = new Color(0.9f, 0.86f, 0.75f);
    private static readonly Color Orange = new Color(0.95f, 0.5f, 0.15f);
    private static readonly Color Red = new Color(0.85f, 0.15f, 0.12f);
    private static readonly Color Yellow = new Color(0.98f, 0.8f, 0.1f);
    private static readonly Color Green = new Color(0.12f, 0.55f, 0.32f);
    private static readonly Color Blue = new Color(0.12f, 0.3f, 0.6f);
    private static readonly Color Pink = new Color(0.95f, 0.4f, 0.65f);
    private static readonly Color Purple = new Color(0.55f, 0.3f, 0.75f);
    private static readonly Color Teal = new Color(0.1f, 0.65f, 0.65f);
    private static readonly Color MallWhite = new Color(0.93f, 0.93f, 0.95f);
    private static readonly Color MallBlue = new Color(0.18f, 0.35f, 0.62f);
    private static readonly Color Plaza = new Color(0.78f, 0.74f, 0.66f);
    private static readonly Color[] Bright = { Red, Yellow, Blue, Green, Pink, Orange, Purple, Teal };
    private static readonly Color[] CarColors =
    {
        new Color(0.85f, 0.2f, 0.18f), new Color(0.2f, 0.45f, 0.85f), new Color(0.95f, 0.8f, 0.2f),
        new Color(0.9f, 0.9f, 0.88f), new Color(0.25f, 0.6f, 0.4f), new Color(0.15f, 0.15f, 0.18f)
    };

    private readonly List<Chunk> chunks = new List<Chunk>();
    private Transform player;
    private int nextZ;
    private float lastZ;
    private float nextFind;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadHighwayDecor>() != null) return;
        var host = new GameObject("MR_Highway_Decor");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadHighwayDecor>();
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

    /// <summary>Height of the roller coaster track at a distance along it.</summary>
    public static float CoasterY(float zl)
    {
        return Mathf.Max(2.5f, 9f + 6f * Mathf.Sin(zl * 0.10f) + 3f * Mathf.Sin(zl * 0.27f + 0.7f));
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
            if (RouteMap.ZoneAt(s) == RouteZone.RingRoad) chunks.Add(BuildChunk(s));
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

    private static int RingIndex(int s)
    {
        int k = 0;
        int z = s - RouteMap.ChunkLength;
        while (z >= 0 && RouteMap.ZoneAt(z) == RouteZone.RingRoad)
        {
            k++;
            z -= RouteMap.ChunkLength;
        }
        return k;
    }

    private static Chunk BuildChunk(int s)
    {
        int e = s + RouteMap.ChunkLength;
        int k = RingIndex(s) % Plan.GetLength(0);
        var container = new GameObject("Highway Decor " + s);
        var b = new MeshBatcher(V(0f, 0f, e), false);

        Place(b, container.transform, -1, Plan[k, 0], s);
        Place(b, container.transform, 1, Plan[k, 1], s);

        b.Build("Highway Decor Mesh " + s).transform.SetParent(container.transform, true);
        return new Chunk { root = container, z = e };
    }

    private static void Place(MeshBatcher b, Transform parent, int side, int code, int s)
    {
        switch (code)
        {
            case 0:
                FunFairA(b, parent, side, s);
                break;
            case 1:
                FunFairB(b, parent, side, s);
                break;
            case 2:
                TruckGarage(b, side, s);
                break;
            case 3:
                Mall(b, side, s);
                break;
            case 4:
                GasStation(b, side, s);
                Store(b, side, s, 62f, 92f, "MEGA MART", Orange, Cream);
                break;
            default:
                Store(b, side, s, 12f, 140f, "HYPER STAR", Blue, Cream);
                break;
        }
    }

    private static void Pylon(MeshBatcher b, string text, float x, float z, float h, Color board, float cell)
    {
        float w = DotFont.Width(text, cell) + 2.4f;
        float bh = DotFont.Height(cell) + 1.6f;
        b.Box(V(x - w * 0.35f, h * 0.5f, z), V(0.7f, h, 0.7f), Steel, 0.5f);
        b.Box(V(x + w * 0.35f, h * 0.5f, z), V(0.7f, h, 0.7f), Steel, 0.5f);
        b.Box(V(x, h, z), V(w, bh, 0.5f), board, 0.35f, 0.2f);
        b.Box(V(x, h, z - 0.27f), V(w - 0.5f, bh - 0.5f, 0.05f), Dark, 0.3f);
        DotFont.Draw(b, text, V(x, h, z - 0.32f), cell, 0.06f, White, 1.6f);
    }

    private static void LightPole(MeshBatcher b, float x, float z, float h)
    {
        b.Cylinder(V(x, h * 0.5f, z), 0.12f, h, Steel, 0.5f, 0.3f);
        b.Box(V(x, h, z), V(1.2f, 0.15f, 0.5f), WarmGlow, 0.2f, 2f);
    }

    private static void Tree(MeshBatcher b, float x, float z, int seed)
    {
        float h = 3.4f + Rand(seed) * 1.6f;
        Color leaf = Color.Lerp(new Color(0.12f, 0.36f, 0.18f), new Color(0.2f, 0.45f, 0.2f), Rand(seed + 1));
        b.Cylinder(V(x, 1.2f, z), 0.17f, 2.4f, new Color(0.35f, 0.24f, 0.15f), 0.05f);
        b.Sphere(V(x, 2.4f + h * 0.5f, z), V(2.2f, h, 2.2f), leaf, 0.05f);
    }

    private static void ParkedCar(MeshBatcher b, float x, float z, Color body)
    {
        b.Box(V(x, 0.25f, z), V(3.9f, 0.64f, 1.65f), Dark, 0.2f);
        b.Box(V(x, 0.6f, z), V(4.2f, 0.7f, 1.8f), body, 0.4f);
        b.Box(V(x, 1.15f, z), V(2.2f, 0.55f, 1.6f), body * 0.95f, 0.4f);
        b.Box(V(x, 1.17f, z), V(2.25f, 0.35f, 1.64f), Glass, 0.7f, 0.1f);
    }

    private static void Truck(MeshBatcher b, float x, float z, Color cab, Color box)
    {
        Quaternion axle = Quaternion.Euler(0f, 0f, 90f);
        b.Box(V(x, 0.6f, z), V(1.7f, 0.3f, 10f), Dark, 0.2f);
        b.Box(V(x, 1.8f, z - 4f), V(2.4f, 2.6f, 2.6f), cab, 0.35f);
        b.Box(V(x, 2.3f, z - 5.32f), V(2f, 1f, 0.05f), Glass, 0.8f, 0.2f);
        b.Box(V(x, 2.5f, z + 1.6f), V(2.5f, 3.4f, 7.2f), box, 0.3f);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int k = 0; k < 4; k++)
            {
                b.CylinderRot(V(x + sx * 1.1f, 0.55f, z - 4f + k * 3.1f), 0.55f, 0.35f, axle, Dark, 0.1f);
            }
            b.Box(V(x + sx * 0.8f, 1f, z - 5.32f), V(0.45f, 0.25f, 0.05f), WarmGlow, 0.3f, 1.8f);
        }
    }

    private static void Mall(MeshBatcher b, int side, int s)
    {
        float zc = s + 80f;
        float cx = side * 50f;
        Color[] fins = { Orange, Teal, Pink, Yellow };

        b.Box(V(cx, 10f, zc), V(56f, 20f, 140f), MallWhite, 0.3f);
        b.Box(V(cx - side * 4f, 25f, zc), V(44f, 10f, 120f), MallBlue, 0.4f);
        b.Box(V(side * 21.85f, 7.5f, zc), V(0.3f, 13f, 124f), GlassBlue, 0.8f, 0.7f);
        for (int i = 0; i <= 31; i++)
        {
            b.Box(V(side * 21.7f, 7.5f, s + 18f + i * 3.9f), V(0.4f, 13f, 0.3f), Steel, 0.5f);
        }
        for (int i = 0; i < 9; i++)
        {
            b.Box(V(side * 21.4f, 12f, s + 14f + i * 16.5f), V(1.2f, 24f, 0.9f), fins[i % 4], 0.4f, 0.35f);
        }

        b.Box(V(side * 19f, 5.6f, zc), V(6f, 0.6f, 32f), Orange, 0.4f, 0.2f);
        for (int j = -1; j <= 1; j += 2)
        {
            b.Box(V(side * 17f, 2.8f, zc + j * 15f), V(0.7f, 5.6f, 0.7f), Steel, 0.5f);
        }
        b.Box(V(side * 21.8f, 2.4f, zc), V(0.2f, 4.8f, 20f), WarmGlow, 0.4f, 1.1f);
        b.Box(V(side * 21.3f, 27f, zc - 32f), V(0.5f, 8f, 24f), new Color(0.2f, 0.85f, 0.95f), 0.3f, 1.8f);
        b.Box(V(side * 21.3f, 27f, zc + 32f), V(0.5f, 8f, 24f), new Color(0.95f, 0.35f, 0.6f), 0.3f, 1.8f);

        for (int k = -1; k <= 1; k++)
        {
            b.Cylinder(V(cx - side * 4f, 30.5f, zc + k * 38f), 9.5f, 1f, MallWhite, 0.4f);
            b.Sphere(V(cx - side * 4f, 31f, zc + k * 38f), V(19f, 11f, 19f), new Color(0.3f, 0.55f, 0.8f), 0.7f, 0.2f);
        }

        b.Box(V(side * 16f, 0.04f, zc), V(10f, 0.06f, 150f), Asphalt, 0.2f);
        for (int i = 0; i < 15; i++)
        {
            float z = s + 10f + i * 9.6f;
            ParkedCar(b, side * 13.5f, z, CarColors[i % CarColors.Length]);
            if (i % 3 != 1) ParkedCar(b, side * 18.5f, z + 3f, CarColors[(i + 2) % CarColors.Length]);
        }
        for (int z = s + 8; z < s + 160; z += 24)
        {
            LightPole(b, side * 11f, z, 9f);
        }
        Pylon(b, "IRAN MALL", side * 18f, s + 6f, 17f, new Color(0.75f, 0.12f, 0.15f), 0.45f);
    }

    private static void Store(MeshBatcher b, int side, int s, float z0, float length, string text, Color accent, Color body)
    {
        float zc = s + z0 + length * 0.5f;
        b.Box(V(side * 46f, 6f, zc), V(36f, 12f, length), body, 0.3f);
        b.Box(V(side * 27.85f, 9.6f, zc), V(0.3f, 3.2f, length - 4f), accent, 0.4f, 0.5f);
        b.Box(V(side * 27.85f, 3f, zc), V(0.3f, 5f, Mathf.Min(18f, length - 8f)), GlassBlue, 0.8f, 0.6f);
        b.Box(V(side * 46f, 12.4f, zc), V(37f, 0.8f, length + 1f), new Color(0.4f, 0.42f, 0.46f), 0.3f);
        for (float z = z0 + 8f; z < z0 + length - 8f; z += 14f)
        {
            b.Box(V(side * 40f, 13.2f, s + z), V(3f, 1.2f, 3f), Steel, 0.4f);
        }

        b.Box(V(side * 17f, 0.04f, zc), V(12f, 0.06f, length), Asphalt, 0.2f);
        int count = Mathf.FloorToInt(length / 9f);
        for (int i = 0; i < count; i++)
        {
            float z = s + z0 + 5f + i * 9f;
            ParkedCar(b, side * 14f, z, CarColors[i % CarColors.Length]);
            if (i % 2 == 0) ParkedCar(b, side * 20f, z + 2f, CarColors[(i + 3) % CarColors.Length]);
        }
        for (float z = z0 + 4f; z < z0 + length; z += 24f)
        {
            LightPole(b, side * 11.5f, s + z, 9f);
        }
        Pylon(b, text, side * 22f, s + z0 + 4f, 14f, accent, 0.4f);
    }

    private static void GasStation(MeshBatcher b, int side, int s)
    {
        float zc = s + 28f;
        b.Box(V(side * 21f, 0.04f, zc), V(16f, 0.06f, 44f), new Color(0.35f, 0.35f, 0.37f), 0.2f);
        b.Box(V(side * 21f, 6f, zc), V(12f, 0.7f, 28f), White, 0.4f, 0.1f);
        b.Box(V(side * 21f, 5.6f, zc), V(11f, 0.1f, 27f), WarmGlow, 0.2f, 1.2f);
        b.Box(V(side * 21f, 6.5f, zc), V(12.2f, 0.4f, 28.2f), Green, 0.4f, 0.3f);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2)
            {
                b.Box(V(side * 21f + sx * 4.5f, 3f, zc + sz * 11f), V(0.6f, 6f, 0.6f), Steel, 0.5f);
            }
        }
        for (int i = 0; i < 6; i++)
        {
            float px = side * (i % 2 == 0 ? 19f : 23f);
            float pz = zc - 9f + (i / 2) * 9f;
            b.Box(V(px, 0.9f, pz), V(0.8f, 1.8f, 0.6f), Red, 0.4f);
            b.Box(V(px, 1.4f, pz - 0.31f), V(0.5f, 0.4f, 0.04f), new Color(0.3f, 0.95f, 0.5f), 0.3f, 1.5f);
        }
        b.Box(V(side * 33f, 2.6f, zc), V(10f, 5.2f, 22f), White, 0.3f);
        b.Box(V(side * 27.9f, 2.4f, zc), V(0.2f, 3f, 16f), WarmGlow, 0.4f, 1.1f);
        Pylon(b, "PETROL", side * 14f, s + 8f, 10f, Green, 0.3f);
    }

    private static void TruckGarage(MeshBatcher b, int side, int s)
    {
        float zc = s + 80f;
        b.Box(V(side * 45f, 0.03f, zc), V(62f, 0.05f, 150f), new Color(0.45f, 0.45f, 0.46f), 0.2f);
        b.Box(V(side * 58f, 8f, zc + 5f), V(30f, 16f, 90f), new Color(0.55f, 0.58f, 0.62f), 0.35f);
        b.Box(V(side * 58f, 16.4f, zc + 5f), V(31f, 0.8f, 91f), new Color(0.35f, 0.38f, 0.42f), 0.3f);
        for (int i = 0; i < 24; i++)
        {
            b.Box(V(side * 42.9f, 8f, zc - 38f + i * 3.8f), V(0.3f, 16f, 0.35f), Steel, 0.4f);
        }
        for (int i = -1; i <= 1; i++)
        {
            float z = zc + 5f + i * 26f;
            b.Box(V(side * 42.8f, 4.5f, z), V(0.4f, 9f, 10f), Yellow, 0.3f, 0.2f);
            for (int j = 0; j < 8; j++)
            {
                b.Box(V(side * 42.55f, 1f + j * 1.1f, z), V(0.1f, 0.12f, 9.6f), Dark, 0.3f);
            }
            b.Box(V(side * 42.6f, 9.5f, z), V(0.5f, 0.4f, 11f), Red, 0.3f, 0.6f);
        }
        b.Box(V(side * 42.7f, 13f, zc + 5f), V(0.2f, 1.6f, 80f), GlassBlue, 0.7f, 0.5f);

        Color[] cabs = { Red, Blue, Orange, Green };
        Color[] boxes = { White, new Color(0.8f, 0.82f, 0.86f), Yellow, Cream };
        for (int i = 0; i < 4; i++)
        {
            Truck(b, side * 17f, s + 20f + i * 17f, cabs[i % cabs.Length], boxes[i % boxes.Length]);
        }
        for (int i = 0; i < 3; i++)
        {
            Truck(b, side * 27f, s + 28f + i * 19f, cabs[(i + 1) % cabs.Length], boxes[(i + 2) % boxes.Length]);
        }

        float cz = s + 140f;
        for (int j = -1; j <= 1; j += 2)
        {
            b.Box(V(side * 28f + j * 7f, 7f, cz), V(0.9f, 14f, 0.9f), Yellow, 0.4f);
        }
        b.Box(V(side * 28f, 14.4f, cz), V(15f, 1f, 1.4f), Yellow, 0.4f);
        b.Box(V(side * 27f, 13.4f, cz), V(1.6f, 0.8f, 1.6f), Dark, 0.3f);
        b.Box(V(side * 27f, 9f, cz), V(0.06f, 8f, 0.06f), Dark, 0.3f);
        b.Box(V(side * 27f, 4.6f, cz), V(0.8f, 0.3f, 0.4f), Steel, 0.5f);
        b.CylinderRot(V(side * 27f, 3.6f, cz), 0.9f, 0.7f, Quaternion.Euler(0f, 0f, 90f), Dark, 0.1f);

        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 6; j++)
            {
                b.Cylinder(V(side * 38f, 0.2f + j * 0.38f, s + 108f + i * 3f), 0.55f, 0.36f, Dark, 0.1f);
            }
        }
        for (int i = 0; i < 8; i++)
        {
            b.Cylinder(V(side * 36f + (i % 2) * 1.1f, 0.45f, s + 126f + (i / 2) * 1.1f), 0.3f, 0.9f, Bright[i % Bright.Length], 0.3f);
        }
        for (int z = s + 14; z < s + 160; z += 36)
        {
            LightPole(b, side * 13f, z, 12f);
        }
        Pylon(b, "TRUCK GARAGE", side * 20f, s + 6f, 15f, Orange, 0.38f);
    }

    private static void FunFairA(MeshBatcher b, Transform parent, int side, int s)
    {
        float zc = s + 80f;
        b.Box(V(side * 56f, 0.03f, zc), V(76f, 0.05f, 156f), Plaza, 0.25f);

        for (int j = -1; j <= 1; j += 2)
        {
            b.Cylinder(V(side * 20f, 7f, s + 19f + j * 9f), 1.4f, 14f, j < 0 ? Pink : Teal, 0.5f, 0.1f, 0.2f);
            b.Sphere(V(side * 20f, 15.4f, s + 19f + j * 9f), V(3.4f, 3.4f, 3.4f), Yellow, 0.6f, 0.2f, 0.4f);
        }
        b.Box(V(side * 20f, 13f, s + 19f), V(2f, 2.5f, 18f), Purple, 0.4f, 0.3f);
        for (int i = 0; i < 9; i++)
        {
            b.Sphere(V(side * 20f, 11.3f, s + 11f + i * 2f), V(0.8f, 0.8f, 0.8f), Bright[i % Bright.Length], 0.4f, 0f, 1.4f);
        }
        Pylon(b, "WONDERLAND", side * 22f, s + 4f, 17f, Purple, 0.4f);

        for (int i = 0; i < 16; i++)
        {
            b.Sphere(V(side * 26f, 5f + Mathf.Sin(i * 0.9f) * 0.4f, s + 30f + i * 7f), V(0.5f, 0.5f, 0.5f), Bright[i % Bright.Length], 0.4f, 0f, 1.8f);
            if (i % 4 == 0) b.Cylinder(V(side * 26f, 3f, s + 30f + i * 7f), 0.12f, 6f, Steel, 0.5f);
        }

        float tz = s + 130f;
        b.Cylinder(V(side * 40f, 3f, tz), 9f, 6f, White, 0.3f);
        b.Cylinder(V(side * 40f, 3.4f, tz), 9.05f, 1.2f, Red, 0.3f);
        b.Cylinder(V(side * 40f, 5.2f, tz), 9.05f, 1.2f, Red, 0.3f);
        b.Sphere(V(side * 40f, 7.2f, tz), V(19f, 9f, 19f), Red, 0.4f, 0.1f, 0.15f);
        b.Cylinder(V(side * 40f, 13f, tz), 0.1f, 4f, Steel, 0.5f);
        b.Box(V(side * 40f, 14.4f, tz - 0.9f), V(0.1f, 1f, 1.8f), Yellow, 0.3f, 0.4f);
        b.Box(V(side * 31f, 1.2f, tz), V(0.4f, 2.4f, 3f), WarmGlow, 0.4f, 1.2f);

        for (int j = -1; j <= 1; j += 2)
        {
            b.BoxRot(V(side * 52f, 10.5f, s + 95f + j * 4.15f), V(0.9f, 21.8f, 0.9f), Quaternion.Euler(-j * 15.2f, 0f, 0f), Steel, 0.5f, 0.2f);
        }
        for (int z = s + 14; z < s + 156; z += 20)
        {
            Tree(b, side * 20f, z + 8f, z);
        }

        BuildFerris(parent, side * 52f, s + 95f);
        BuildCarousel(parent, side * 32f, s + 58f);
    }

    private static void BuildFerris(Transform parent, float x, float z)
    {
        const float R = 17f;
        const float Hub = 21f;
        const int Segments = 28;
        var wb = new MeshBatcher(Vector3.zero, false);
        float seg = 2f * Mathf.PI * R / Segments + 0.15f;
        for (int i = 0; i < Segments; i++)
        {
            float a = i * 2f * Mathf.PI / Segments;
            float ad = a * Mathf.Rad2Deg;
            for (int zz = -1; zz <= 1; zz += 2)
            {
                wb.BoxRot(V(Mathf.Cos(a) * R, Mathf.Sin(a) * R, zz * 1.3f), V(seg, 0.45f, 0.45f), Quaternion.Euler(0f, 0f, ad + 90f), Steel, 0.5f, 0.2f);
            }
        }
        for (int i = 0; i < 14; i++)
        {
            float a = i * 2f * Mathf.PI / 14f;
            float ad = a * Mathf.Rad2Deg;
            for (int zz = -1; zz <= 1; zz += 2)
            {
                wb.BoxRot(V(Mathf.Cos(a) * R * 0.5f, Mathf.Sin(a) * R * 0.5f, zz * 1.3f), V(R, 0.2f, 0.2f), Quaternion.Euler(0f, 0f, ad), Steel, 0.5f);
            }
            wb.Box(V(Mathf.Cos(a) * R, Mathf.Sin(a) * R, 0f), V(0.25f, 0.25f, 2.6f), Steel, 0.5f);
        }
        wb.CylinderRot(V(0f, 0f, 0f), 1.6f, 3.4f, Quaternion.Euler(90f, 0f, 0f), Red, 0.5f, 0.2f);

        GameObject wheel = wb.Build("Ferris Wheel");
        wheel.transform.position = V(x, Hub, z);
        wheel.transform.SetParent(parent, true);

        const int CabinCount = 14;
        var cabins = new Transform[CabinCount];
        for (int i = 0; i < CabinCount; i++)
        {
            float a = i * 2f * Mathf.PI / CabinCount;
            var c = new GameObject("Cabin").transform;
            c.SetParent(wheel.transform, false);
            c.localPosition = V(Mathf.Cos(a) * R, Mathf.Sin(a) * R, 0f);
            Material m = ProcKit.GetMaterial(Bright[i % Bright.Length], 0.5f, 0f, 0.3f);
            ProcKit.Primitive(PrimitiveType.Sphere, "Cab", c.transform, c.localPosition + V(0f, -1.5f, 0f), V(2.3f, 2f, 2.3f), m);
            ProcKit.Primitive(PrimitiveType.Cube, "Hanger", c.transform, c.localPosition + V(0f, -0.5f, 0f), V(0.1f, 1f, 0.1f), ProcKit.GetMaterial(Steel, 0.5f));
            cabins[i] = c;
        }
        var ferris = wheel.AddComponent<MashhadFerris>();
        ferris.cabins = cabins;
        ferris.degreesPerSecond = 9f;
    }

    private static void BuildCarousel(Transform parent, float x, float z)
    {
        var cb = new MeshBatcher(Vector3.zero, false);
        cb.Cylinder(V(0f, 0.4f, 0f), 6.5f, 0.6f, Yellow, 0.5f, 0.3f);
        cb.Cylinder(V(0f, 3.5f, 0f), 0.5f, 6.5f, Steel, 0.5f, 0.3f);
        cb.Cylinder(V(0f, 6f, 0f), 6.8f, 0.5f, White, 0.4f);
        cb.Sphere(V(0f, 7.2f, 0f), V(14f, 3.5f, 14f), Pink, 0.5f, 0.1f, 0.2f);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f;
            float px = Mathf.Cos(a) * 4.4f;
            float pz = Mathf.Sin(a) * 4.4f;
            cb.Cylinder(V(px, 3.2f, pz), 0.08f, 5.4f, Yellow, 0.8f, 0.6f);
            Quaternion tangent = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            cb.BoxRot(V(px, 1.7f + (i % 2) * 0.5f, pz), V(0.7f, 0.9f, 1.5f), tangent, i % 2 == 0 ? White : new Color(0.55f, 0.35f, 0.2f), 0.4f);
            cb.Box(V(px, 2.4f + (i % 2) * 0.5f, pz), V(0.4f, 0.6f, 0.4f), White, 0.4f);
        }
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI * 2f / 16f;
            cb.Sphere(V(Mathf.Cos(a) * 6.9f, 6.3f, Mathf.Sin(a) * 6.9f), V(0.45f, 0.45f, 0.45f), Bright[i % Bright.Length], 0.4f, 0f, 1.8f);
        }
        GameObject go = cb.Build("Carousel");
        go.transform.position = V(x, 0f, z);
        go.transform.SetParent(parent, true);
        var spin = go.AddComponent<MashhadSpin>();
        spin.axis = Vector3.up;
        spin.degreesPerSecond = 22f;
    }

    private static void FunFairB(MeshBatcher b, Transform parent, int side, int s)
    {
        float zc = s + 80f;
        float cx = side * 46f;
        b.Box(V(side * 56f, 0.03f, zc), V(76f, 0.05f, 156f), Plaza, 0.25f);

        for (int i = 0; i < 56; i++)
        {
            float z0 = 10f + i * 2.5f;
            float z1 = z0 + 2.5f;
            float y0 = CoasterY(z0);
            float y1 = CoasterY(z1);
            float len = Mathf.Sqrt(2.5f * 2.5f + (y1 - y0) * (y1 - y0));
            Quaternion rot = Quaternion.Euler(-Mathf.Atan2(y1 - y0, 2.5f) * Mathf.Rad2Deg, 0f, 0f);
            Vector3 mid = V(cx, (y0 + y1) * 0.5f, s + (z0 + z1) * 0.5f);
            b.BoxRot(mid, V(1.6f, 0.2f, len + 0.1f), rot, Steel, 0.5f);
            b.BoxRot(mid + V(-0.7f, 0.2f, 0f), V(0.12f, 0.2f, len + 0.1f), rot, Red, 0.4f, 0.3f);
            b.BoxRot(mid + V(0.7f, 0.2f, 0f), V(0.12f, 0.2f, len + 0.1f), rot, Red, 0.4f, 0.3f);
            if (i % 3 == 0) b.Box(V(cx, y0 * 0.5f, s + z0), V(0.5f, y0, 0.5f), i % 6 == 0 ? Red : Yellow, 0.4f);
        }
        b.Box(V(cx, 0.6f, s + 8f), V(6f, 1.2f, 5f), Blue, 0.4f);
        b.Box(V(cx, 3.2f, s + 8f), V(6.4f, 0.5f, 5.4f), Yellow, 0.4f, 0.3f);

        for (int i = 0; i < 2; i++)
        {
            b.Cylinder(V(side * 28f, 18f, s + 30f), 1f, 36f, Steel, 0.5f, 0.3f);
        }
        b.Box(V(side * 28f, 30f, s + 30f), V(4f, 1.4f, 4f), Red, 0.4f, 0.3f);
        b.Box(V(side * 28f, 36.4f, s + 30f), V(2f, 1f, 2f), Yellow, 0.4f, 0.8f);
        for (int i = 0; i < 6; i++)
        {
            b.Sphere(V(side * 28f, 4f + i * 5.5f, s + 30f - 1.1f), V(0.5f, 0.5f, 0.5f), Bright[i % Bright.Length], 0.4f, 0f, 1.8f);
        }

        PlayPark(b, side, s);
        for (int z = s + 14; z < s + 156; z += 20)
        {
            Tree(b, side * 20f, z + 8f, z + 77);
        }
        BuildCoasterTrain(parent, cx, s);
    }

    private static void PlayPark(MeshBatcher b, int side, int s)
    {
        float x = side * 30f;
        float z0 = s + 108f;
        b.Box(V(x + side * 6f, 0.06f, z0 + 18f), V(28f, 0.1f, 42f), new Color(0.85f, 0.4f, 0.35f), 0.2f);
        for (int i = 0; i < 18; i++)
        {
            float t = i / 17f;
            b.Box(V(x + side * 6f - 14f * side, 0.5f, z0 - 3f + t * 42f), V(0.15f, 1f, 0.15f), Bright[i % Bright.Length], 0.3f);
        }

        float sx = x + side * 2f;
        float sz = z0 + 6f;
        b.Box(V(sx, 3.2f, sz), V(4.2f, 0.15f, 0.15f), Steel, 0.5f);
        for (int j = -1; j <= 1; j += 2)
        {
            b.Box(V(sx + j * 2f, 1.6f, sz - 0.6f), V(0.15f, 3.2f, 0.15f), Steel, 0.5f);
            b.Box(V(sx + j * 2f, 1.6f, sz + 0.6f), V(0.15f, 3.2f, 0.15f), Steel, 0.5f);
            b.Box(V(sx + j * 1f, 0.6f, sz), V(0.6f, 0.08f, 0.3f), j < 0 ? Red : Blue, 0.3f);
            b.Box(V(sx + j * 1f - 0.25f, 1.9f, sz), V(0.03f, 2.6f, 0.03f), Dark, 0.3f);
            b.Box(V(sx + j * 1f + 0.25f, 1.9f, sz), V(0.03f, 2.6f, 0.03f), Dark, 0.3f);
        }

        float lx = x + side * 10f;
        float lz = z0 + 6f;
        b.Box(V(lx, 1.6f, lz), V(1.4f, 0.15f, 1.4f), Yellow, 0.3f);
        for (int sxx = -1; sxx <= 1; sxx += 2)
        {
            for (int szz = -1; szz <= 1; szz += 2)
            {
                b.Box(V(lx + sxx * 0.6f, 0.8f, lz + szz * 0.6f), V(0.12f, 1.6f, 0.12f), Steel, 0.5f);
            }
        }
        b.BoxRot(V(lx, 0.95f, lz + 1.95f), V(1f, 0.1f, 3.3f), Quaternion.Euler(27.5f, 0f, 0f), Red, 0.5f, 0.2f);
        b.Box(V(lx, 1.2f, lz - 1.1f), V(1f, 0.1f, 0.6f), Blue, 0.3f);

        float ssz = z0 + 18f;
        b.BoxRot(V(x + side * 4f, 0.7f, ssz), V(0.4f, 0.1f, 3.4f), Quaternion.Euler(12f, 0f, 0f), Orange, 0.4f);
        b.Box(V(x + side * 4f, 0.3f, ssz), V(0.3f, 0.6f, 0.3f), Steel, 0.5f);
        b.Sphere(V(x + side * 12f, 1.9f, z0 + 20f), V(4f, 3.8f, 4f), new Color(0.9f, 0.3f, 0.3f), 0.5f, 0.1f, 0.1f);

        float bz = z0 + 30f;
        b.Box(V(x + side * 4f, 1.6f, bz), V(6f, 3.2f, 6f), Pink, 0.4f);
        for (int sxx = -1; sxx <= 1; sxx += 2)
        {
            for (int szz = -1; szz <= 1; szz += 2)
            {
                b.Sphere(V(x + side * 4f + sxx * 3f, 3.4f, bz + szz * 3f), V(1.4f, 1.4f, 1.4f), Yellow, 0.5f);
            }
        }
        b.Box(V(x + side * 12f, 0.25f, bz), V(5f, 0.5f, 5f), new Color(0.9f, 0.8f, 0.55f), 0.1f);
        Pylon(b, "PLAY PARK", side * 22f, s + 104f, 8f, Teal, 0.3f);
    }

    private static void BuildCoasterTrain(Transform parent, float x, int s)
    {
        var tb = new MeshBatcher(Vector3.zero, false);
        for (int i = 0; i < 3; i++)
        {
            float z = i * 2.8f;
            tb.Box(V(0f, 0.5f, z), V(1.5f, 0.8f, 2.4f), i == 0 ? Red : Yellow, 0.4f, 0.2f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                tb.Sphere(V(sx * 0.35f, 1.15f, z), V(0.42f, 0.42f, 0.42f), new Color(0.95f, 0.76f, 0.6f), 0.2f);
            }
        }
        GameObject train = tb.Build("Coaster Train");
        train.transform.SetParent(parent, true);
        var coaster = train.AddComponent<MashhadCoaster>();
        coaster.x = x;
        coaster.startZ = s + 10f;
        coaster.length = 140f;
        coaster.speed = 16f;
        coaster.offset = 10f;
    }
}

/// <summary>Spins an object around an axis at a constant speed.</summary>
public sealed class MashhadSpin : MonoBehaviour
{
    public Vector3 axis = Vector3.up;
    public float degreesPerSecond = 20f;

    private void Update()
    {
        transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}

/// <summary>Turns a Ferris wheel around its axle while the cabins keep hanging upright.</summary>
public sealed class MashhadFerris : MonoBehaviour
{
    public Transform[] cabins;
    public float degreesPerSecond = 9f;

    private void Update()
    {
        transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime, Space.Self);
        if (cabins == null) return;
        for (int i = 0; i < cabins.Length; i++)
        {
            if (cabins[i] != null) cabins[i].rotation = Quaternion.identity;
        }
    }
}

/// <summary>Runs a roller coaster train along the track of the fun fair, following its height curve.</summary>
public sealed class MashhadCoaster : MonoBehaviour
{
    public float x;
    public float startZ;
    public float length = 140f;
    public float speed = 16f;
    public float offset = 10f;

    private float u;

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        u += speed * dt;
        if (u > length) u = 0f;

        float y = MashhadHighwayDecor.CoasterY(offset + u) + 0.55f;
        float dy = MashhadHighwayDecor.CoasterY(offset + u + 0.6f) - MashhadHighwayDecor.CoasterY(offset + u - 0.6f);
        float pitch = -Mathf.Atan2(dy, 1.2f) * Mathf.Rad2Deg;
        transform.SetPositionAndRotation(new Vector3(x, y, startZ + u), Quaternion.Euler(pitch, 0f, 0f));
    }
}
