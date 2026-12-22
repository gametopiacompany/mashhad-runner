using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Makes the metro zone look like an underground station and tunnel instead of a road: the three running lanes get a
/// ballast bed with sleepers and steel rails (laid just above the old asphalt), the side tracks get sleepers and a
/// third rail, the ceiling gets concrete ribs with diagonal braces and LED strips, ventilation ducts and cable trays
/// run along the vault, wall lights glow in dashes, signals show red or green beside the tracks and emergency doors
/// line the wall. Visual only.
/// </summary>
[DefaultExecutionOrder(1150)]
public sealed class MashhadMetroTunnel : MonoBehaviour
{
    private const float Ahead = 240f;
    private const float Behind = 40f;
    private const float LaneWidth = 2.2f;

    private sealed class Chunk
    {
        public GameObject root;
        public float z;
    }

    private static readonly Color Ballast = new Color(0.2f, 0.19f, 0.18f);
    private static readonly Color Sleeper = new Color(0.46f, 0.44f, 0.4f);
    private static readonly Color Steel = new Color(0.62f, 0.64f, 0.68f);
    private static readonly Color RailTop = new Color(0.85f, 0.87f, 0.9f);
    private static readonly Color Rib = new Color(0.5f, 0.5f, 0.52f);
    private static readonly Color Duct = new Color(0.55f, 0.6f, 0.65f);
    private static readonly Color Dark = new Color(0.12f, 0.12f, 0.14f);
    private static readonly Color CoolWhite = new Color(0.85f, 0.95f, 1f);
    private static readonly Color Cyan = new Color(0.35f, 0.9f, 1f);
    private static readonly Color Red = new Color(0.9f, 0.12f, 0.1f);
    private static readonly Color SignalGreen = new Color(0.15f, 0.9f, 0.35f);
    private static readonly Color ThirdRail = new Color(0.55f, 0.4f, 0.2f);

    private readonly List<Chunk> chunks = new List<Chunk>();
    private Transform player;
    private int nextZ;
    private float lastZ;
    private float nextFind;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadMetroTunnel>() != null) return;
        var host = new GameObject("MR_Metro_Tunnel");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadMetroTunnel>();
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
        var b = new MeshBatcher(V(0f, 0f, e), false);
        Track(b, s, e);
        Vault(b, s, e);
        Walls(b, s, e);
        return new Chunk { root = b.Build("Metro Tunnel " + s), z = e };
    }

    private static void Track(MeshBatcher b, int s, int e)
    {
        float c = (s + e) * 0.5f;
        float len = e - s;

        b.Box(V(0f, 0.04f, c), V(8f, 0.04f, len), Ballast, 0.1f);
        for (float z = s + 0.2f; z < e; z += 0.75f)
        {
            b.Box(V(0f, 0.075f, z), V(7.6f, 0.03f, 0.26f), Sleeper, 0.2f);
        }
        for (int lane = -1; lane <= 1; lane++)
        {
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float x = lane * LaneWidth + sd * 0.72f;
                b.Box(V(x, 0.11f, c), V(0.09f, 0.06f, len), Steel, 0.8f);
                b.Box(V(x, 0.145f, c), V(0.04f, 0.01f, len), RailTop, 0.9f);
            }
        }

        for (int side = -1; side <= 1; side += 2)
        {
            for (float z = s + 0.2f; z < e; z += 0.8f)
            {
                b.Box(V(side * 10.8f, -0.37f, z), V(3.6f, 0.04f, 0.26f), Sleeper, 0.2f);
            }
            b.Box(V(side * 9.5f, -0.3f, c), V(0.1f, 0.08f, len), ThirdRail, 0.5f);
        }
    }

    private static void Vault(MeshBatcher b, int s, int e)
    {
        float c = (s + e) * 0.5f;
        float len = e - s;

        for (float z = s; z < e; z += 16f)
        {
            float rz = z + 0.4f;
            b.Box(V(0f, 7.3f, rz), V(26.4f, 0.4f, 0.7f), Rib, 0.2f);
            b.Box(V(0f, 7.08f, rz), V(24f, 0.04f, 0.12f), Cyan, 0.3f, 1.2f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                b.BoxRot(V(sd * 11.6f, 6.6f, rz), V(3.6f, 0.4f, 0.7f), Quaternion.Euler(0f, 0f, -sd * 28f), Rib, 0.2f);
            }
        }

        for (int sd = -1; sd <= 1; sd += 2)
        {
            b.CylinderRot(V(sd * 9.8f, 6.9f, c), 0.42f, len, Quaternion.Euler(90f, 0f, 0f), Duct, 0.5f, 0.5f);
            for (float z = s + 4f; z < e; z += 8f)
            {
                b.Box(V(sd * 9.8f, 7.3f, z), V(0.1f, 0.6f, 0.2f), Dark, 0.3f);
            }

            b.Box(V(sd * 12.4f, 6.2f, c), V(0.8f, 0.08f, len), Dark, 0.3f);
            b.Box(V(sd * 12.65f, 6.28f, c), V(0.06f, 0.05f, len), Red, 0.3f);
            b.Box(V(sd * 12.4f, 6.28f, c), V(0.06f, 0.05f, len), new Color(0.95f, 0.8f, 0.15f), 0.3f);
            b.Box(V(sd * 12.15f, 6.28f, c), V(0.06f, 0.05f, len), Steel, 0.3f);

            for (float z = s + 2f; z < e; z += 4f)
            {
                b.Box(V(sd * 12.93f, 6f, z), V(0.06f, 0.12f, 2.4f), CoolWhite, 0.2f, 1.8f);
            }
        }
    }

    private static void Walls(MeshBatcher b, int s, int e)
    {
        for (int sd = -1; sd <= 1; sd += 2)
        {
            for (float z = s + 20f; z < e; z += 40f)
            {
                bool green = ((int)(z / 40f) + (sd > 0 ? 1 : 0)) % 2 == 0;
                b.Box(V(sd * 9.2f, 0.8f, z), V(0.1f, 2.4f, 0.1f), Dark, 0.3f);
                b.Box(V(sd * 9.2f, 2.15f, z), V(0.32f, 0.75f, 0.2f), Dark, 0.3f);
                b.Box(V(sd * 9.2f, 2.35f, z - 0.11f), V(0.18f, 0.18f, 0.04f), Red, 0.3f, green ? 0f : 2.6f);
                b.Box(V(sd * 9.2f, 1.95f, z - 0.11f), V(0.18f, 0.18f, 0.04f), SignalGreen, 0.3f, green ? 2.6f : 0f);
            }

            for (float z = s + 24f; z < e; z += 48f)
            {
                b.Box(V(sd * 13.02f, 1.3f, z), V(0.08f, 2.1f, 1.1f), new Color(0.7f, 0.12f, 0.1f), 0.3f);
                b.Box(V(sd * 13f, 2.6f, z), V(0.08f, 0.25f, 0.9f), SignalGreen, 0.3f, 2f);
                b.Box(V(sd * 13f, 1.0f, z + 1.2f), V(0.1f, 0.6f, 0.35f), Red, 0.3f);
            }
        }
    }
}
