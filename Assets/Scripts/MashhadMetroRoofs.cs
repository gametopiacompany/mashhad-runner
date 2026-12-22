using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Metro trains you can run on. Every metro chunk holds three 17-23 m train cars standing in the gameplay lanes with a
/// 1.5 m roof. Jump onto a roof and the runner is lifted onto it (visual offset only; RunnerGame keeps its own physics);
/// run along it, jump over gaps and pick up the coins lying on the roof. The trains are solid: running into the front
/// of one costs a life and holds the runner in front of it (change lane or jump onto the roof), changing lane into the
/// side of one costs a life and cancels the lane change. The game's own ground obstacles inside a train's lane are
/// removed. RunnerGame is not edited.
/// </summary>
[DefaultExecutionOrder(1200)]
public sealed class MashhadMetroRoofs : MonoBehaviour
{
    /// <summary>Height in metres the runner is lifted above the ground; the camera rig follows it.</summary>
    public static float Offset;

    public const float RoofHeight = 1.5f;
    private const float LaneWidth = 2.2f;
    private const float Ahead = 230f;
    private const float Behind = 40f;
    private const float FrontMargin = 0.5f;

    private struct Seg
    {
        public float z0;
        public float z1;
        public int lane;
        public int id;
    }

    private sealed class Coin
    {
        public GameObject go;
        public float x;
        public float z;
        public bool taken;
    }

    private sealed class Chunk
    {
        public GameObject root;
        public float z;
        public List<Coin> coins = new List<Coin>();
    }

    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo CoinsField = typeof(RunnerGame).GetField("coins", Flags);
    private static readonly FieldInfo InvulnerableField = typeof(RunnerGame).GetField("invulnerableTimer", Flags);
    private static readonly FieldInfo GameOverField = typeof(RunnerGame).GetField("gameOver", Flags);
    private static readonly FieldInfo WorldObjectsField = typeof(RunnerGame).GetField("worldObjects", Flags);
    private static readonly FieldInfo DistanceField = typeof(RunnerGame).GetField("distance", Flags);
    private static readonly FieldInfo LaneField = typeof(RunnerGame).GetField("lane", Flags);
    private static readonly MethodInfo HitMethod = typeof(RunnerGame).GetMethod("HitObstacle", Flags);
    private static FieldInfo itemGameObject;
    private static FieldInfo itemKind;
    private static FieldInfo itemCollected;

    private readonly List<Chunk> chunks = new List<Chunk>();
    private RunnerGame game;
    private Transform player;
    private Transform heroBody;
    private int nextZ;
    private float lastZ;
    private float nextScan;
    private float nextFindBody;
    private bool onRoof;
    private int hitSeg = -1;
    private int safeLane;
    private float previousZ;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadMetroRoofs>() != null) return;
        var host = new GameObject("MR_Metro_Roofs");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadMetroRoofs>();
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

    private static Seg SegAt(int chunkStart, int k)
    {
        int ci = chunkStart / RouteMap.ChunkLength;
        float z0 = chunkStart + 22f + k * 48f + Rand(ci * 7 + k) * 8f;
        float len = 17f + Rand(ci * 13 + k * 5) * 6f;
        int lane = Mathf.FloorToInt(Rand(ci * 3 + k * 11) * 3f) - 1;
        return new Seg { z0 = z0, z1 = z0 + len, lane = lane, id = ci * 8 + k };
    }

    private static bool FindSeg(float pz, float px, out Seg found)
    {
        found = default(Seg);
        int center = Mathf.Max(0, Mathf.FloorToInt(pz / RouteMap.ChunkLength));
        for (int ci = Mathf.Max(0, center - 1); ci <= center + 1; ci++)
        {
            int s = ci * RouteMap.ChunkLength;
            if (RouteMap.ZoneAt(s) != RouteZone.Metro) continue;
            for (int k = 0; k < 3; k++)
            {
                Seg seg = SegAt(s, k);
                if (pz >= seg.z0 - FrontMargin && pz <= seg.z1 && Mathf.Abs(px - seg.lane * LaneWidth) < 1.1f)
                {
                    found = seg;
                    return true;
                }
            }
        }
        return false;
    }

    private bool Acquire()
    {
        if (game == null)
        {
            game = FindObjectOfType<RunnerGame>();
            player = null;
            heroBody = null;
            ResetRoute(0f);
            onRoof = false;
            hitSeg = -1;
            safeLane = 0;
        }
        if (game == null) return false;
        if (player == null)
        {
            GameObject go = GameObject.Find("Player");
            if (go == null) return false;
            player = go.transform;
            ResetRoute(player.position.z);
            previousZ = player.position.z;
        }
        return true;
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
        Offset = 0f;
    }

    private Chunk BuildChunk(int s)
    {
        var container = new GameObject("Metro Roofs " + s);
        var chunk = new Chunk { root = container, z = s + RouteMap.ChunkLength };
        var b = new MeshBatcher(V(0f, 0f, s + RouteMap.ChunkLength), false);
        var body = new Color(0.9f, 0.92f, 0.95f);
        var green = new Color(0.1f, 0.6f, 0.4f);
        var glass = new Color(0.12f, 0.2f, 0.3f);
        var roofColor = new Color(0.78f, 0.8f, 0.84f);
        var yellow = new Color(0.98f, 0.8f, 0.1f);
        Material gold = ProcKit.GetMaterial(new Color(1f, 0.8f, 0.15f), 0.6f, 0.4f, 0.6f);

        for (int k = 0; k < 3; k++)
        {
            Seg seg = SegAt(s, k);
            float x = seg.lane * LaneWidth;
            float zc = (seg.z0 + seg.z1) * 0.5f;
            float len = seg.z1 - seg.z0;
            b.Box(V(x, RoofHeight * 0.5f, zc), V(2f, RoofHeight, len), body, 0.5f);
            b.Box(V(x, RoofHeight * 0.65f, zc), V(2.02f, 0.45f, len - 1.4f), glass, 0.7f, 0f, 0.3f);
            b.Box(V(x, 0.3f, zc), V(2.02f, 0.3f, len), green, 0.4f);
            b.Box(V(x, RoofHeight + 0.04f, zc), V(2f, 0.08f, len), roofColor, 0.4f);
            b.Box(V(x, 0.4f, seg.z0 - 0.03f), V(2f, 0.35f, 0.06f), yellow, 0.3f, 0f, 0.4f);

            for (float z = seg.z0 + 2f; z < seg.z1 - 1f; z += 2.5f)
            {
                GameObject coinGo = ProcKit.Primitive(PrimitiveType.Cylinder, "Roof Coin", container.transform, V(x, RoofHeight + 0.9f, z), new Vector3(0.55f, 0.05f, 0.55f), gold);
                coinGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                chunk.coins.Add(new Coin { go = coinGo, x = x, z = z });
            }
        }

        b.Build("Metro Trains " + s).transform.SetParent(container.transform, true);
        return chunk;
    }

    private void BuildChunks(float pz)
    {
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

    private void ClearGroundObstacles(float pz)
    {
        if (WorldObjectsField == null) return;
        IList list = WorldObjectsField.GetValue(game) as IList;
        if (list == null) return;
        int center = Mathf.Max(0, Mathf.FloorToInt(pz / RouteMap.ChunkLength));

        for (int i = 0; i < list.Count; i++)
        {
            object item = list[i];
            if (item == null) continue;
            if (itemGameObject == null || itemKind == null || itemCollected == null)
            {
                Type t = item.GetType();
                itemGameObject = t.GetField("gameObject");
                itemKind = t.GetField("kind");
                itemCollected = t.GetField("collected");
                if (itemGameObject == null || itemKind == null || itemCollected == null) return;
            }
            if (Convert.ToInt32(itemKind.GetValue(item)) < 2) continue;
            GameObject go = itemGameObject.GetValue(item) as GameObject;
            if (go == null) continue;
            Vector3 p = go.transform.position;
            if (p.z < pz) continue;

            for (int ci = center; ci <= center + 2; ci++)
            {
                int s = ci * RouteMap.ChunkLength;
                if (RouteMap.ZoneAt(s) != RouteZone.Metro) continue;
                for (int k = 0; k < 3; k++)
                {
                    Seg seg = SegAt(s, k);
                    if (p.z >= seg.z0 - 0.5f && p.z <= seg.z1 + 2f && Mathf.Abs(p.x - seg.lane * LaneWidth) < 1.1f)
                    {
                        itemCollected.SetValue(item, true);
                    }
                }
            }
        }
    }

    private void FindBody()
    {
        if (heroBody != null || Time.unscaledTime < nextFindBody) return;
        nextFindBody = Time.unscaledTime + 1f;
        MashhadHeroCharacter[] heroes = FindObjectsOfType<MashhadHeroCharacter>(true);
        for (int i = 0; i < heroes.Length; i++)
        {
            if (heroes[i].isAgent || heroes[i].introMode) continue;
            Transform body = heroes[i].transform.Find("MR_Hero_P");
            if (body != null)
            {
                heroBody = body;
                return;
            }
        }
    }

    /// <summary>Keeps the runner out of a train body: holds it in front of the nose, or cancels a lane change into the side.</summary>
    private void BlockTrain(Seg seg, float pz, float px, float py)
    {
        bool fromFront = previousZ < seg.z0 - 0.2f;
        if (fromFront)
        {
            float stop = seg.z0 - FrontMargin;
            if (DistanceField != null)
            {
                float distance = (float)DistanceField.GetValue(game);
                if (distance > stop) DistanceField.SetValue(game, stop);
            }
            if (pz > stop) player.position = new Vector3(px, py, stop);
        }
        else if (LaneField != null)
        {
            LaneField.SetValue(game, safeLane);
        }
    }

    private void LateUpdate()
    {
        if (!Acquire())
        {
            Offset = 0f;
            return;
        }
        if (MashhadIntro.Active)
        {
            Offset = 0f;
            return;
        }
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        float pz = player.position.z;
        float px = player.position.x;
        float py = player.position.y;
        if (pz < lastZ - 150f)
        {
            ResetRoute(pz);
            previousZ = pz;
        }
        lastZ = pz;

        BuildChunks(pz);
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.2f;
            ClearGroundObstacles(pz);
        }

        float target = 0f;
        Seg seg;
        if (FindSeg(pz, px, out seg))
        {
            if (onRoof)
            {
                target = RoofHeight;
            }
            else if (py >= RoofHeight - 0.35f)
            {
                onRoof = true;
                target = RoofHeight;
            }
            else
            {
                if (hitSeg != seg.id)
                {
                    hitSeg = seg.id;
                    float invulnerable = InvulnerableField != null ? (float)InvulnerableField.GetValue(game) : 0f;
                    bool over = GameOverField != null && (bool)GameOverField.GetValue(game);
                    if (HitMethod != null && invulnerable <= 0f && !over) HitMethod.Invoke(game, null);
                }
                BlockTrain(seg, pz, px, py);
            }
        }
        else
        {
            onRoof = false;
            if (LaneField != null) safeLane = (int)LaneField.GetValue(game);
        }
        previousZ = player.position.z;

        Offset = Mathf.MoveTowards(Offset, target, (target > Offset ? 12f : 9f) * dt);

        FindBody();
        if (heroBody != null) heroBody.position += Vector3.up * Offset;

        for (int i = 0; i < chunks.Count; i++)
        {
            List<Coin> coins = chunks[i].coins;
            for (int j = 0; j < coins.Count; j++)
            {
                Coin c = coins[j];
                if (c.taken || c.go == null) continue;
                c.go.transform.Rotate(Vector3.up, 180f * dt, Space.World);
                Vector3 cp = c.go.transform.position;
                cp.y = RoofHeight + 0.9f + Mathf.Sin(Time.time * 4f + c.z) * 0.08f;
                c.go.transform.position = cp;

                if (Offset > RoofHeight - 0.5f && Mathf.Abs(c.z - pz) < 1.2f && Mathf.Abs(c.x - px) < 1f)
                {
                    c.taken = true;
                    c.go.SetActive(false);
                    if (CoinsField != null) CoinsField.SetValue(game, (int)CoinsField.GetValue(game) + 1);
                }
            }
        }
    }
}
