using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Decorative moving traffic that never touches the three gameplay lanes:
///  - BRT street: buses and cars drive toward the runner in a lane on the right side.
///  - Ring road: one extra lane on each side (asphalt strips with edge lines), with a busy stream of cars and buses,
///    slow ones driving with the runner on the right and fast ones coming against the runner on the left.
/// Vehicles are small merged meshes that recycle ahead of the runner. Visual only.
/// </summary>
[DefaultExecutionOrder(1150)]
public sealed class MashhadTraffic : MonoBehaviour
{
    private sealed class Vehicle
    {
        public GameObject go;
        public float z;
    }

    private sealed class Lane
    {
        public float x;
        public float speed;
        public RouteZone zone;
        public int count;
        public float spacing;
        public bool oncoming;
        public List<Vehicle> vehicles = new List<Vehicle>();
    }

    private static readonly Color[] CarColors =
    {
        new Color(0.85f, 0.2f, 0.18f), new Color(0.2f, 0.45f, 0.85f), new Color(0.95f, 0.8f, 0.2f),
        new Color(0.9f, 0.9f, 0.88f), new Color(0.25f, 0.6f, 0.4f), new Color(0.15f, 0.15f, 0.18f)
    };

    private static readonly Color[] BusColors =
    {
        new Color(0.15f, 0.5f, 0.85f), new Color(0.95f, 0.5f, 0.12f), new Color(0.2f, 0.65f, 0.4f), new Color(0.9f, 0.9f, 0.9f)
    };

    private readonly List<Lane> lanes = new List<Lane>();
    private readonly List<GameObject> strips = new List<GameObject>();
    private Transform player;
    private int nextZ;
    private int seedCounter;
    private float lastZ;
    private float nextFind;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadTraffic>() != null) return;
        var host = new GameObject("MR_Traffic");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadTraffic>();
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

    private void Awake()
    {
        lanes.Add(new Lane { x = 8.6f, speed = -13f, zone = RouteZone.Brt, count = 5, spacing = 34f, oncoming = true });
        lanes.Add(new Lane { x = 7.0f, speed = 9f, zone = RouteZone.RingRoad, count = 8, spacing = 30f, oncoming = false });
        lanes.Add(new Lane { x = -7.0f, speed = -15f, zone = RouteZone.RingRoad, count = 8, spacing = 30f, oncoming = true });
    }

    private static GameObject BuildVehicle(bool bus, int seed, bool oncoming, Transform parent)
    {
        var b = new MeshBatcher(Vector3.zero, false);
        var dark = new Color(0.1f, 0.16f, 0.24f);
        var black = new Color(0.08f, 0.08f, 0.09f);
        var head = new Color(1f, 0.95f, 0.8f);
        var tail = new Color(0.9f, 0.1f, 0.1f);
        Quaternion axle = Quaternion.Euler(0f, 0f, 90f);

        if (bus)
        {
            Color body = BusColors[seed % BusColors.Length];
            b.Box(V(0f, 1.75f, 0f), V(2.4f, 2.7f, 10.5f), body, 0.3f);
            b.Box(V(0f, 0.95f, 0f), V(2.42f, 0.35f, 10.5f), new Color(0.95f, 0.95f, 0.95f), 0.3f);
            b.Box(V(0f, 2.3f, 0f), V(2.43f, 0.9f, 9.6f), dark, 0.7f, 0f, 0.15f);
            b.Box(V(0f, 3.15f, 0f), V(1.9f, 0.2f, 6f), new Color(0.75f, 0.75f, 0.78f), 0.3f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    b.CylinderRot(V(sx * 1.2f, 0.5f, sz * 3.4f), 0.5f, 0.3f, axle, black, 0.1f);
                }
                b.Box(V(sx * 0.8f, 0.9f, 5.27f), V(0.4f, 0.25f, 0.05f), head, 0.3f, 0f, 1.5f);
                b.Box(V(sx * 0.8f, 0.9f, -5.27f), V(0.4f, 0.25f, 0.05f), tail, 0.3f, 0f, 0.8f);
            }
        }
        else
        {
            Color body = CarColors[seed % CarColors.Length];
            b.Box(V(0f, 0.65f, 0f), V(2f, 0.7f, 4.3f), body, 0.4f);
            b.Box(V(0f, 1.2f, -0.2f), V(1.75f, 0.6f, 2.3f), body * 0.95f, 0.4f);
            b.Box(V(0f, 1.25f, -0.2f), V(1.78f, 0.35f, 2f), dark, 0.7f, 0f, 0.1f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    b.CylinderRot(V(sx * 1f, 0.35f, sz * 1.35f), 0.35f, 0.25f, axle, black, 0.1f);
                }
                b.Box(V(sx * 0.7f, 0.65f, 2.17f), V(0.4f, 0.2f, 0.05f), head, 0.3f, 0f, 1.5f);
                b.Box(V(sx * 0.7f, 0.65f, -2.17f), V(0.4f, 0.2f, 0.05f), tail, 0.3f, 0f, 0.8f);
            }
        }

        GameObject go = b.Build(bus ? "Traffic Bus" : "Traffic Car");
        go.transform.SetParent(parent, true);
        go.transform.rotation = Quaternion.Euler(0f, oncoming ? 180f : 0f, 0f);
        return go;
    }

    private void ResetRoute(float pz)
    {
        for (int i = 0; i < strips.Count; i++)
        {
            if (strips[i] != null) Destroy(strips[i]);
        }
        strips.Clear();
        nextZ = Mathf.Max(0, Mathf.FloorToInt(pz / RouteMap.ChunkLength)) * RouteMap.ChunkLength;
        lastZ = pz;

        for (int l = 0; l < lanes.Count; l++)
        {
            Lane lane = lanes[l];
            for (int i = 0; i < lane.vehicles.Count; i++)
            {
                if (lane.vehicles[i].go != null) Destroy(lane.vehicles[i].go);
            }
            lane.vehicles.Clear();
            for (int i = 0; i < lane.count; i++)
            {
                seedCounter++;
                bool bus = lane.zone == RouteZone.Brt ? i % 2 == 0 : i % 3 == 0;
                var v = new Vehicle();
                v.go = BuildVehicle(bus, seedCounter, lane.oncoming, transform);
                v.z = pz - 20f + i * lane.spacing + Rand(seedCounter) * 6f;
                lane.vehicles.Add(v);
            }
        }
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

        BuildStrips(pz);

        float dt = Time.deltaTime;
        for (int l = 0; l < lanes.Count; l++)
        {
            Lane lane = lanes[l];
            float length = lane.count * lane.spacing;
            for (int i = 0; i < lane.vehicles.Count; i++)
            {
                Vehicle v = lane.vehicles[i];
                v.z += lane.speed * dt;
                while (v.z < pz - 35f) v.z += length;
                while (v.z > pz + length - 35f) v.z -= length;
                bool on = RouteMap.ZoneAt(v.z) == lane.zone;
                if (v.go.activeSelf != on) v.go.SetActive(on);
                if (on) v.go.transform.position = new Vector3(lane.x, 0f, v.z);
            }
        }
    }

    private void BuildStrips(float pz)
    {
        while (pz + 240f >= nextZ)
        {
            int s = nextZ;
            int e = s + RouteMap.ChunkLength;
            if (RouteMap.ZoneAt(s) == RouteZone.RingRoad) strips.Add(BuildStrip(s, e));
            nextZ = e;
        }

        for (int i = strips.Count - 1; i >= 0; i--)
        {
            GameObject strip = strips[i];
            if (strip == null)
            {
                strips.RemoveAt(i);
            }
            else if (strip.transform.position.z < pz - 40f)
            {
                Destroy(strip);
                strips.RemoveAt(i);
            }
        }
    }

    private static GameObject BuildStrip(int s, int e)
    {
        var b = new MeshBatcher(V(0f, 0f, e), false);
        float c = (s + e) * 0.5f;
        float len = e - s;
        var asphalt = new Color(0.16f, 0.16f, 0.18f);
        var paint = new Color(0.95f, 0.93f, 0.85f);
        for (int side = -1; side <= 1; side += 2)
        {
            b.Box(V(side * 7f, 0f, c), V(3.6f, 0.06f, len), asphalt, 0.3f);
            b.Box(V(side * 5.25f, 0.035f, c), V(0.08f, 0.02f, len), paint);
            b.Box(V(side * 8.75f, 0.035f, c), V(0.08f, 0.02f, len), paint);
        }
        return b.Build("Ring Lanes " + s);
    }
}
