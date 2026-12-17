using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Greener, warmer BRT street: grass verges, two rows of broadleaf trees, lawns and flower dots on every BRT chunk,
/// plus a gentle warm tint on ambient, fog and sun light. Trees and flowers keep clear of the stations and their
/// buses. Visual only.
/// </summary>
[DefaultExecutionOrder(1150)]
public sealed class MashhadGreenery : MonoBehaviour
{
    private const float Ahead = 240f;
    private const float Behind = 40f;
    private const float StationSpacing = 96f;
    private const float StationClearance = 8.5f;
    private static readonly Color Trunk = new Color(0.36f, 0.25f, 0.16f);

    private readonly List<GameObject> chunks = new List<GameObject>();
    private Transform player;
    private Light sun;
    private int nextZ;
    private float lastZ;
    private float nextFind;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadGreenery>() != null) return;
        var host = new GameObject("MR_Greenery");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadGreenery>();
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

    /// <summary>True near a kept BRT station (every 96 m), where a bus waits at the kerb.</summary>
    private static bool NearStation(float z)
    {
        float station = Mathf.Round(z / StationSpacing) * StationSpacing;
        return Mathf.Abs(z - station) < StationClearance;
    }

    private void ResetRoute(float z)
    {
        for (int i = 0; i < chunks.Count; i++)
        {
            if (chunks[i] != null) Destroy(chunks[i]);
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
            int e = s + RouteMap.ChunkLength;
            if (RouteMap.ZoneAt(s) == RouteZone.Brt) chunks.Add(BuildChunk(s, e));
            nextZ = e;
        }

        for (int i = chunks.Count - 1; i >= 0; i--)
        {
            GameObject chunk = chunks[i];
            if (chunk == null)
            {
                chunks.RemoveAt(i);
            }
            else if (chunk.transform.position.z < pz - Behind)
            {
                Destroy(chunk);
                chunks.RemoveAt(i);
            }
        }

        Warm();
    }

    private static GameObject BuildChunk(int s, int e)
    {
        var b = new MeshBatcher(V(0f, 0f, e), false);
        float c = (s + e) * 0.5f;
        float len = e - s;
        var grass = new Color(0.30f, 0.60f, 0.24f);
        var lawn = new Color(0.26f, 0.54f, 0.22f);
        var pink = new Color(0.95f, 0.40f, 0.60f);
        var yellow = new Color(1f, 0.85f, 0.2f);
        var white = new Color(0.97f, 0.97f, 0.93f);

        for (int side = -1; side <= 1; side += 2)
        {
            b.Box(V(side * 5.7f, 0.02f, c), V(2.6f, 0.05f, len), grass, 0.05f);
            b.Box(V(side * 12.4f, 0.03f, c), V(4.8f, 0.06f, len), lawn, 0.05f);
        }

        for (int z = s; z < e; z += 9)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float zz = z + (side > 0 ? 0f : 4.5f);
                if (side < 0 && NearStation(zz)) continue;
                Tree(b, side * 4.9f, zz, z * 3 + side, 0.85f);
            }
        }

        for (int z = s; z < e; z += 12)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Tree(b, side * 10.8f, z + (side > 0 ? 2f : 8f), z * 5 + side + 77, 1.2f);
            }
        }

        for (int z = s; z < e; z += 5)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (side < 0 && NearStation(z + 1.5f)) continue;
                int seed = z * 11 + side;
                float r = Rand(seed);
                Color col = r < 0.33f ? pink : (r < 0.66f ? yellow : white);
                b.Sphere(V(side * (5.2f + Rand(seed + 1) * 1f), 0.14f, z + Rand(seed + 2) * 3f), V(0.3f, 0.26f, 0.3f), col, 0.2f);
            }
        }

        return b.Build("BRT Greenery " + s);
    }

    private static void Tree(MeshBatcher b, float x, float z, int seed, float scale)
    {
        float h = (3.4f + Rand(seed) * 1.6f) * scale;
        Color leafA = Color.Lerp(new Color(0.16f, 0.50f, 0.20f), new Color(0.38f, 0.66f, 0.22f), Rand(seed + 1));
        Color leafB = Color.Lerp(leafA, new Color(0.10f, 0.40f, 0.20f), 0.4f);
        b.Cylinder(V(x, h * 0.3f, z), 0.16f * scale, h * 0.6f, Trunk, 0.05f);
        b.Sphere(V(x, h * 0.75f, z), V(2.2f, 2f, 2.2f) * scale, leafA, 0.05f);
        b.Sphere(V(x + 0.5f * scale, h * 0.95f, z + 0.3f * scale), V(1.6f, 1.5f, 1.6f) * scale, leafB, 0.05f);
        b.Sphere(V(x - 0.5f * scale, h * 0.85f, z - 0.3f * scale), V(1.5f, 1.4f, 1.5f) * scale, leafA, 0.05f);
    }

    private void Warm()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        float k = Mathf.Clamp01(dt * 1.5f);
        Color tint = new Color(1.08f, 0.97f, 0.84f);
        RenderSettings.ambientSkyColor = Tint(RenderSettings.ambientSkyColor, tint, k);
        RenderSettings.ambientEquatorColor = Tint(RenderSettings.ambientEquatorColor, tint, k);
        RenderSettings.ambientGroundColor = Tint(RenderSettings.ambientGroundColor, tint, k);
        RenderSettings.fogColor = Tint(RenderSettings.fogColor, tint, k);
        if (sun == null)
        {
            GameObject go = GameObject.Find("Sun");
            if (go != null) sun = go.GetComponent<Light>();
        }
        if (sun != null) sun.color = Tint(sun.color, tint, k);
        Camera cam = Camera.main;
        if (cam != null) cam.backgroundColor = RenderSettings.fogColor;
    }

    private static Color Tint(Color c, Color t, float k)
    {
        return new Color(Mathf.Lerp(c.r, c.r * t.r, k), Mathf.Lerp(c.g, c.g * t.g, k), Mathf.Lerp(c.b, c.b * t.b, k), c.a);
    }
}
