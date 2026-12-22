using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Two guard railings along both edges of the BRT lane (yellow posts, two white rails). They are built in 96 m chunks
/// ahead of the player and removed behind it. Visual only.
/// </summary>
public sealed class MashhadRailings : MonoBehaviour
{
    private const float ChunkLength = 96f;
    private const float EdgeX = 4.35f;
    private const float Ahead = 260f;
    private const float Behind = 70f;

    private readonly Dictionary<int, GameObject> chunks = new Dictionary<int, GameObject>();
    private readonly List<int> removal = new List<int>();
    private RunnerGame game;
    private Transform player;
    private float nextCheck;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadRailings>() != null) return;
        var host = new GameObject("MR_Railings");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadRailings>();
    }

    private void ClearAll()
    {
        foreach (var pair in chunks)
        {
            if (pair.Value != null) Destroy(pair.Value);
        }
        chunks.Clear();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.25f;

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

        for (int index = Mathf.Max(first, -1); index <= last; index++)
        {
            if (chunks.ContainsKey(index)) continue;
            chunks[index] = BuildChunk(index);
            break;
        }
    }

    private static Material Mat(string name, float r, float g, float b)
    {
        return MashhadMaterials.Get(name, new Color(r, g, b), 0.1f, 0.45f, 0f);
    }

    private GameObject BuildChunk(int index)
    {
        Material post = Mat("MR_Rail_Post", 0.98f, 0.78f, 0.15f);
        Material bar = Mat("MR_Rail_Bar", 0.95f, 0.96f, 0.98f);
        Material cap = Mat("MR_Rail_Cap", 0.16f, 0.22f, 0.36f);

        var b = new MashhadMeshBatch();
        float z0 = index * ChunkLength;
        float center = z0 + ChunkLength * 0.5f;
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * EdgeX;
            b.Box(bar, new Vector3(x, 0.95f, center), new Vector3(0.1f, 0.1f, ChunkLength));
            b.Box(bar, new Vector3(x, 0.55f, center), new Vector3(0.08f, 0.08f, ChunkLength));
            for (float dz = 0f; dz < ChunkLength; dz += 4f)
            {
                float z = z0 + dz + 0.5f;
                b.Box(post, new Vector3(x, 0.55f, z), new Vector3(0.14f, 1.1f, 0.14f));
                b.Box(cap, new Vector3(x, 1.12f, z), new Vector3(0.2f, 0.06f, 0.2f));
            }
        }
        return b.Build("MR_Railing_" + index, transform, false);
    }
}
