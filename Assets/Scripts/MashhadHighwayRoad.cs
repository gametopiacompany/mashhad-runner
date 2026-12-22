using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Marks the ring road as a four-lane highway: a fresh strip of asphalt over the old three-lane markings, solid edge
/// lines and dashed lines between the lanes (lanes are 2 m wide at x = -3, -1, 1 and 3). Visual only.
/// </summary>
[DefaultExecutionOrder(1150)]
public sealed class MashhadHighwayRoad : MonoBehaviour
{
    private const float Ahead = 260f;
    private const float Behind = 40f;

    private sealed class Chunk
    {
        public GameObject root;
        public float z;
    }

    private readonly List<Chunk> chunks = new List<Chunk>();
    private Transform player;
    private int nextZ;
    private float lastZ;
    private float nextFind;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadHighwayRoad>() != null) return;
        var host = new GameObject("MR_Highway_Road");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadHighwayRoad>();
    }

    private static Vector3 V(float x, float y, float z)
    {
        return new Vector3(x, y, z);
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
            if (RouteMap.ZoneAt(s) == RouteZone.RingRoad) chunks.Add(Build(s));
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

    private static Chunk Build(int s)
    {
        int e = s + RouteMap.ChunkLength;
        float c = (s + e) * 0.5f;
        float len = e - s;
        var b = new MeshBatcher(V(0f, 0f, e), false);
        var white = new Color(0.95f, 0.95f, 0.92f);

        b.Box(V(0f, 0.045f, c), V(8f, 0.04f, len), new Color(0.2f, 0.2f, 0.22f), 0.35f);
        b.Box(V(-3.92f, 0.075f, c), V(0.12f, 0.02f, len), white);
        b.Box(V(3.92f, 0.075f, c), V(0.12f, 0.02f, len), white);
        for (int z = s; z < e; z += 8)
        {
            for (int k = -1; k <= 1; k++)
            {
                b.Box(V(k * 2f, 0.075f, z + 2f), V(0.1f, 0.02f, 4f), white);
            }
        }
        return new Chunk { root = b.Build("Highway Road " + s), z = e };
    }
}
