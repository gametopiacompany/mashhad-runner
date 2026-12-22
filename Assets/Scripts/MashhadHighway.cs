using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Gameplay of the highway (ring road) zone, added without editing RunnerGame:
///  - Four lanes (x = -3, -1, 1, 3, each 2 m wide) instead of three. The runner's lane is driven here (keys, swipes
///    and the on-screen buttons); RunnerGame's own lane value is set to the nearest of its three lanes so the rest of
///    the game keeps working, and the final x position is written after the hero's own lateral spring.
///  - RunnerGame's own obstacles, coins and letters are removed inside the zone (they sit on three lanes).
///  - Cars, buses and trucks drive toward the runner in the lanes in waves. Every wave leaves a free lane, which also
///    carries a few coins. Cars can be jumped over, buses and trucks cannot. A horn sounds when a vehicle is about a
///    second from hitting the runner. A hit costs a life and throws the vehicle aside.
///  - The chasing agent drops far behind in this zone and returns from the BRT street on.
///  - Anything shrine or pigeon shaped in the sky is switched off here.
/// </summary>
[DefaultExecutionOrder(50)]
public sealed class MashhadHighway : MonoBehaviour
{
    public static bool Active { get; private set; }

    private static readonly float[] LaneX = { -3f, -1f, 1f, 3f };
    private const float NarrowLane = 2.2f;
    private const float SpawnDistance = 150f;
    private const float AgentFar = 80f;

    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo LaneField = typeof(RunnerGame).GetField("lane", Flags);
    private static readonly FieldInfo AgentDistanceField = typeof(RunnerGame).GetField("agentDistance", Flags);
    private static readonly FieldInfo GameOverField = typeof(RunnerGame).GetField("gameOver", Flags);
    private static readonly FieldInfo InvulnerableField = typeof(RunnerGame).GetField("invulnerableTimer", Flags);
    private static readonly FieldInfo CoinsField = typeof(RunnerGame).GetField("coins", Flags);
    private static readonly FieldInfo SpeedField = typeof(RunnerGame).GetField("currentSpeed", Flags);
    private static readonly FieldInfo SwipeLeftField = typeof(RunnerGame).GetField("swipeLeft", Flags);
    private static readonly FieldInfo SwipeRightField = typeof(RunnerGame).GetField("swipeRight", Flags);
    private static readonly FieldInfo WorldObjectsField = typeof(RunnerGame).GetField("worldObjects", Flags);
    private static readonly MethodInfo HitMethod = typeof(RunnerGame).GetMethod("HitObstacle", Flags);
    private static readonly FieldInfo LateralXField = typeof(MashhadHeroCharacter).GetField("lateralX", Flags);
    private static readonly FieldInfo LateralVelocityField = typeof(MashhadHeroCharacter).GetField("lateralVelocity", Flags);
    private static readonly FieldInfo ChaseGapInitField = typeof(MashhadAgentChase).GetField("gapInit", Flags);
    private static FieldInfo itemGameObject;
    private static FieldInfo itemKind;
    private static FieldInfo itemCollected;

    private static readonly Color[] CarColors =
    {
        new Color(0.85f, 0.2f, 0.18f), new Color(0.2f, 0.45f, 0.85f), new Color(0.95f, 0.8f, 0.2f),
        new Color(0.9f, 0.9f, 0.88f), new Color(0.25f, 0.6f, 0.4f), new Color(0.15f, 0.15f, 0.18f)
    };

    private static readonly Color[] BusColors =
    {
        new Color(0.15f, 0.5f, 0.85f), new Color(0.95f, 0.5f, 0.12f), new Color(0.2f, 0.65f, 0.4f), new Color(0.9f, 0.9f, 0.9f)
    };

    private static readonly Color[] TruckColors =
    {
        new Color(0.9f, 0.9f, 0.92f), new Color(0.2f, 0.35f, 0.7f), new Color(0.85f, 0.45f, 0.12f), new Color(0.3f, 0.55f, 0.35f)
    };

    private sealed class Vehicle
    {
        public GameObject go;
        public int kind;
        public float x;
        public float z;
        public float speed;
        public float halfLength;
        public float height;
        public bool crashed;
        public bool horned;
        public float crashTime;
        public Vector3 velocity;
        public Vector3 spin;
    }

    private sealed class Coin
    {
        public GameObject go;
        public float x;
        public float z;
    }

    private readonly List<Vehicle> vehicles = new List<Vehicle>();
    private readonly List<Coin> coins = new List<Coin>();
    private readonly AudioSource[] sources = new AudioSource[3];
    private AudioClip carHorn;
    private AudioClip truckHorn;
    private RunnerGame game;
    private Transform player;
    private MashhadHeroCharacter hero;
    private Material coinMaterial;
    private int hLane = 1;
    private int pathLane = 1;
    private int sourceIndex;
    private int seedCounter;
    private float laneX;
    private float laneVelocity;
    private float nextWave;
    private float nextClear;
    private float nextSky;
    private float nextFindHero;
    private float agentTarget;
    private float zoneStartZ;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadHighway>() != null) return;
        var host = new GameObject("MR_Highway");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadHighway>();
    }

    private static Vector3 V(float x, float y, float z)
    {
        return new Vector3(x, y, z);
    }

    private void Awake()
    {
        for (int i = 0; i < sources.Length; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            sources[i] = source;
        }
        carHorn = MakeHorn("MR_Car_Horn", 420f, 500f, 0.55f);
        truckHorn = MakeHorn("MR_Truck_Horn", 190f, 240f, 0.9f);
    }

    private static AudioClip MakeHorn(string clipName, float f1, float f2, float seconds)
    {
        const int rate = 22050;
        int n = Mathf.RoundToInt(rate * seconds);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Min(1f, t / 0.015f) * Mathf.Min(1f, (seconds - t) / 0.09f);
            float v = Mathf.Sin(2f * Mathf.PI * f1 * t) + Mathf.Sin(2f * Mathf.PI * f2 * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * f1 * 2f * t);
            data[i] = Mathf.Clamp(v * 0.9f, -1f, 1f) * 0.55f * env;
        }
        AudioClip clip = AudioClip.Create(clipName, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private bool Acquire()
    {
        if (game == null)
        {
            game = FindObjectOfType<RunnerGame>();
            player = null;
            hero = null;
            if (Active) Active = false;
            ClearTraffic();
        }
        if (game == null) return false;
        if (player == null)
        {
            GameObject go = GameObject.Find("Player");
            if (go == null) return false;
            player = go.transform;
        }
        return true;
    }

    private bool GameOver()
    {
        return GameOverField != null && (bool)GameOverField.GetValue(game);
    }

    private void FindHero()
    {
        if (hero != null || Time.unscaledTime < nextFindHero) return;
        nextFindHero = Time.unscaledTime + 0.5f;
        MashhadHeroCharacter[] heroes = FindObjectsOfType<MashhadHeroCharacter>();
        for (int i = 0; i < heroes.Length; i++)
        {
            if (heroes[i].isAgent || heroes[i].introMode) continue;
            hero = heroes[i];
            return;
        }
    }

    private void Enter()
    {
        Active = true;
        zoneStartZ = player.position.z;
        laneX = player.position.x;
        laneVelocity = 0f;
        hLane = NearestLane(laneX);
        pathLane = hLane;
        nextWave = Time.time + 1.2f;
        nextClear = 0f;
        agentTarget = AgentDistanceField != null ? (float)AgentDistanceField.GetValue(game) : 8f;
    }

    private void Exit()
    {
        Active = false;
        ClearTraffic();

        if (LaneField != null) LaneField.SetValue(game, Mathf.Clamp(Mathf.RoundToInt(laneX / NarrowLane), -1, 1));
        FindHero();
        if (hero != null && LateralXField != null)
        {
            LateralXField.SetValue(hero, laneX);
            if (LateralVelocityField != null) LateralVelocityField.SetValue(hero, 0f);
        }

        if (AgentDistanceField != null) AgentDistanceField.SetValue(game, 8f);
        MashhadAgentChase chase = FindObjectOfType<MashhadAgentChase>();
        if (chase != null && ChaseGapInitField != null) ChaseGapInitField.SetValue(chase, false);
    }

    private static int NearestLane(float x)
    {
        int best = 0;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < LaneX.Length; i++)
        {
            float d = Mathf.Abs(LaneX[i] - x);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }
        return best;
    }

    private int MappedLane()
    {
        return Mathf.Clamp(Mathf.RoundToInt(LaneX[hLane] / NarrowLane), -1, 1);
    }

    private static bool ReadFlag(FieldInfo field, object target)
    {
        return field != null && (bool)field.GetValue(target);
    }

    private void ClearTraffic()
    {
        for (int i = 0; i < vehicles.Count; i++)
        {
            if (vehicles[i].go != null) Destroy(vehicles[i].go);
        }
        vehicles.Clear();
        for (int i = 0; i < coins.Count; i++)
        {
            if (coins[i].go != null) Destroy(coins[i].go);
        }
        coins.Clear();
    }

    private void Update()
    {
        if (!Acquire()) return;

        bool opening = MashhadIntro.Active || MashhadMenu.Active;
        float pz = player.position.z;
        bool ring = !opening && RouteMap.ZoneAt(pz) == RouteZone.RingRoad;
        if (ring && !Active) Enter();
        else if (!ring && Active) Exit();

        bool nearRing = RouteMap.ZoneAt(pz + 150f) == RouteZone.RingRoad;
        if ((Active || nearRing) && Time.unscaledTime >= nextClear)
        {
            nextClear = Time.unscaledTime + 0.2f;
            ClearGameContent(pz);
        }

        if (!Active) return;
        float dt = Time.deltaTime;
        if (dt <= 0f || GameOver()) return;

        if (Time.unscaledTime >= nextSky)
        {
            nextSky = Time.unscaledTime + 0.5f;
            HideSkyShrine();
        }

        ReadLaneInput();
        if (LaneField != null) LaneField.SetValue(game, MappedLane());

        UpdateTraffic(pz, dt);
        UpdateCoins(pz, dt);
    }

    private void LateUpdate()
    {
        if (!Active || player == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        agentTarget = Mathf.MoveTowards(agentTarget, AgentFar, 30f * dt);
        if (AgentDistanceField != null)
        {
            float current = (float)AgentDistanceField.GetValue(game);
            if (current < agentTarget) AgentDistanceField.SetValue(game, agentTarget);
        }

        if (GameOver()) return;
        laneX = Mathf.SmoothDamp(laneX, LaneX[hLane], ref laneVelocity, 0.08f, 40f, dt);
        Vector3 p = player.position;
        player.position = new Vector3(laneX, p.y, p.z);
    }

    private void ReadLaneInput()
    {
        bool left = MashhadHighwayInput.PendingLeft || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow) || ReadFlag(SwipeLeftField, game);
        bool right = MashhadHighwayInput.PendingRight || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow) || ReadFlag(SwipeRightField, game);
        if (left) hLane = Mathf.Max(0, hLane - 1);
        if (right) hLane = Mathf.Min(LaneX.Length - 1, hLane + 1);
    }

    private void ClearGameContent(float pz)
    {
        if (WorldObjectsField == null) return;
        IList list = WorldObjectsField.GetValue(game) as IList;
        if (list == null) return;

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
            GameObject go = itemGameObject.GetValue(item) as GameObject;
            if (go == null) continue;
            float z = go.transform.position.z;
            if (z < pz - 6f) continue;
            if (RouteMap.ZoneAt(z) != RouteZone.RingRoad) continue;
            itemCollected.SetValue(item, true);
        }
    }

    private void HideSkyShrine()
    {
        GameObject host = GameObject.Find("MR_Sky_Environment");
        if (host == null) return;
        Transform skyRoot = host.transform.Find("MR_Sky_Root");
        if (skyRoot == null) return;
        for (int i = 0; i < skyRoot.childCount; i++)
        {
            Transform child = skyRoot.GetChild(i);
            string n = child.name.ToLowerInvariant();
            if ((n.Contains("shrine") || n.Contains("pigeon")) && child.gameObject.activeSelf) child.gameObject.SetActive(false);
        }
    }

    // ------------------------------------------------------------------ traffic

    private float RunnerSpeed()
    {
        return SpeedField != null ? (float)SpeedField.GetValue(game) : 12f;
    }

    private void UpdateTraffic(float pz, float dt)
    {
        float px = player.position.x;
        float py = player.position.y;
        float runnerSpeed = RunnerSpeed();

        if (Time.time >= nextWave)
        {
            nextWave = Time.time + UnityEngine.Random.Range(1.5f, 2.3f);
            if (RouteMap.ZoneAt(pz + SpawnDistance) == RouteZone.RingRoad) SpawnWave(pz, runnerSpeed);
        }

        for (int i = vehicles.Count - 1; i >= 0; i--)
        {
            Vehicle v = vehicles[i];
            if (v.go == null)
            {
                vehicles.RemoveAt(i);
                continue;
            }

            if (v.crashed)
            {
                v.crashTime += dt;
                v.velocity.y -= 25f * dt;
                v.go.transform.position += v.velocity * dt;
                v.go.transform.Rotate(v.spin * dt, Space.World);
                if (v.crashTime > 1.4f)
                {
                    Destroy(v.go);
                    vehicles.RemoveAt(i);
                }
                continue;
            }

            v.z -= v.speed * dt;
            v.go.transform.position = new Vector3(v.x, 0f, v.z);
            if (v.z < pz - 25f)
            {
                Destroy(v.go);
                vehicles.RemoveAt(i);
                continue;
            }

            float dz = v.z - pz;
            if (!v.horned && dz > 2f && dz < 80f && Mathf.Abs(v.x - px) < 1.6f)
            {
                float timeToHit = dz / (v.speed + runnerSpeed);
                if (timeToHit < 1.15f)
                {
                    v.horned = true;
                    Horn(v, px);
                }
            }

            if (Mathf.Abs(dz) < v.halfLength + 0.45f && Mathf.Abs(v.x - px) < 1.3f && py < v.height - 0.3f)
            {
                Crash(v, px);
            }
        }
    }

    private void Horn(Vehicle v, float px)
    {
        AudioSource source = sources[sourceIndex];
        sourceIndex = (sourceIndex + 1) % sources.Length;
        source.panStereo = Mathf.Clamp((v.x - px) / 6f, -1f, 1f);
        source.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
        source.PlayOneShot(v.kind == 0 ? carHorn : truckHorn, 0.9f);
    }

    private void Crash(Vehicle v, float px)
    {
        float invulnerable = InvulnerableField != null ? (float)InvulnerableField.GetValue(game) : 0f;
        if (HitMethod != null && invulnerable <= 0f && !GameOver()) HitMethod.Invoke(game, null);
        if (AgentDistanceField != null) AgentDistanceField.SetValue(game, Mathf.Max(agentTarget, 8f));

        float side = v.x >= px ? 1f : -1f;
        if (Mathf.Abs(v.x - px) < 0.2f) side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        v.crashed = true;
        v.crashTime = 0f;
        v.velocity = new Vector3(side * 10f, 7f, -v.speed * 0.4f);
        v.spin = new Vector3(UnityEngine.Random.Range(-200f, 200f), UnityEngine.Random.Range(-120f, 120f), side * -260f);
    }

    private void SpawnWave(float pz, float runnerSpeed)
    {
        float progress = Mathf.Clamp01((pz - zoneStartZ) / 600f);
        float occupancy = Mathf.Lerp(0.55f, 0.8f, progress);
        pathLane = Mathf.Clamp(pathLane + UnityEngine.Random.Range(-1, 2), 0, LaneX.Length - 1);

        float spawnZ = pz + SpawnDistance;
        float totalSpeed = 0f;
        int count = 0;
        for (int lane = 0; lane < LaneX.Length; lane++)
        {
            if (lane == pathLane) continue;
            if (UnityEngine.Random.value > occupancy) continue;
            Vehicle v = SpawnVehicle(lane, spawnZ + UnityEngine.Random.Range(0f, 10f));
            totalSpeed += v.speed;
            count++;
        }

        float averageSpeed = count > 0 ? totalSpeed / count : 16f;
        float meetZ = pz + SpawnDistance * runnerSpeed / (averageSpeed + runnerSpeed);
        for (int k = 0; k < 3; k++) SpawnCoin(LaneX[pathLane], meetZ + k * 3f);
    }

    private Vehicle SpawnVehicle(int lane, float z)
    {
        seedCounter++;
        float roll = UnityEngine.Random.value;
        int kind = roll < 0.55f ? 0 : (roll < 0.8f ? 1 : 2);
        var v = new Vehicle();
        v.kind = kind;
        v.x = LaneX[lane];
        v.z = z;
        if (kind == 0)
        {
            v.speed = UnityEngine.Random.Range(17f, 21f);
            v.halfLength = 2.1f;
            v.height = 1.45f;
        }
        else if (kind == 1)
        {
            v.speed = UnityEngine.Random.Range(13f, 16f);
            v.halfLength = 5.5f;
            v.height = 3.2f;
        }
        else
        {
            v.speed = UnityEngine.Random.Range(13f, 17f);
            v.halfLength = 4.6f;
            v.height = 3.5f;
        }
        v.go = BuildVehicle(kind, seedCounter);
        v.go.transform.position = new Vector3(v.x, 0f, v.z);
        vehicles.Add(v);
        return v;
    }

    private static GameObject BuildVehicle(int kind, int seed)
    {
        var b = new MeshBatcher(Vector3.zero, false);
        Quaternion axle = Quaternion.Euler(0f, 0f, 90f);
        var black = new Color(0.08f, 0.08f, 0.09f);
        var glass = new Color(0.1f, 0.16f, 0.24f);
        var head = new Color(1f, 0.95f, 0.8f);
        var tail = new Color(0.9f, 0.1f, 0.1f);

        if (kind == 0)
        {
            Color body = CarColors[seed % CarColors.Length];
            b.Box(V(0f, 0.6f, 0f), V(1.8f, 0.7f, 4.2f), body, 0.4f);
            b.Box(V(0f, 1.15f, 0.3f), V(1.6f, 0.55f, 2.2f), body * 0.95f, 0.4f);
            b.Box(V(0f, 1.17f, 0.3f), V(1.64f, 0.35f, 2f), glass, 0.7f, 0.1f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    b.CylinderRot(V(sx * 0.9f, 0.33f, sz * 1.35f), 0.33f, 0.25f, axle, black, 0.1f);
                }
                b.Box(V(sx * 0.6f, 0.65f, -2.12f), V(0.4f, 0.18f, 0.05f), head, 0.3f, 1.8f);
                b.Box(V(sx * 0.6f, 0.65f, 2.12f), V(0.4f, 0.18f, 0.05f), tail, 0.3f, 0.8f);
            }
        }
        else if (kind == 1)
        {
            Color body = BusColors[seed % BusColors.Length];
            b.Box(V(0f, 1.7f, 0f), V(2f, 2.6f, 11f), body, 0.3f);
            b.Box(V(0f, 0.95f, 0f), V(2.02f, 0.35f, 11f), new Color(0.95f, 0.95f, 0.95f), 0.3f);
            b.Box(V(0f, 2.2f, 0f), V(2.03f, 0.9f, 10f), glass, 0.7f, 0.15f);
            b.Box(V(0f, 2f, -5.52f), V(1.8f, 1.1f, 0.05f), glass, 0.8f, 0.2f);
            b.Box(V(0f, 3.05f, -5.52f), V(1.2f, 0.25f, 0.05f), new Color(1f, 0.65f, 0.2f), 0.3f, 1.5f);
            b.Box(V(0f, 3.15f, 0.5f), V(1.5f, 0.2f, 6f), new Color(0.75f, 0.75f, 0.78f), 0.3f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    b.CylinderRot(V(sx * 1f, 0.5f, sz * 3.6f), 0.5f, 0.3f, axle, black, 0.1f);
                }
                b.Box(V(sx * 0.7f, 0.9f, -5.52f), V(0.4f, 0.25f, 0.05f), head, 0.3f, 1.8f);
                b.Box(V(sx * 0.7f, 0.9f, 5.52f), V(0.4f, 0.25f, 0.05f), tail, 0.3f, 0.8f);
            }
        }
        else
        {
            Color cab = BusColors[seed % BusColors.Length];
            Color box = TruckColors[(seed / 2) % TruckColors.Length];
            b.Box(V(0f, 0.6f, 0f), V(1.6f, 0.3f, 9.2f), black, 0.2f);
            b.Box(V(0f, 1.7f, -3.2f), V(2f, 2.4f, 2.6f), cab, 0.35f);
            b.Box(V(0f, 2.15f, -4.52f), V(1.7f, 0.9f, 0.05f), glass, 0.8f, 0.2f);
            b.Box(V(0f, 2.3f, 1.4f), V(2f, 2.4f, 6.6f), box, 0.3f);
            b.Box(V(0f, 3.55f, 1.4f), V(1.9f, 0.1f, 6.4f), new Color(0.75f, 0.75f, 0.78f), 0.3f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int k = 0; k < 3; k++)
                {
                    b.CylinderRot(V(sx * 0.95f, 0.5f, -3.2f + k * 3.6f), 0.5f, 0.3f, axle, black, 0.1f);
                }
                b.Box(V(sx * 0.7f, 0.9f, -4.52f), V(0.4f, 0.25f, 0.05f), head, 0.3f, 1.8f);
                b.Box(V(sx * 0.7f, 0.9f, 4.6f), V(0.4f, 0.25f, 0.05f), tail, 0.3f, 0.8f);
            }
        }

        return b.Build(kind == 0 ? "Oncoming Car" : (kind == 1 ? "Oncoming Bus" : "Oncoming Truck"));
    }

    // ------------------------------------------------------------------ coins

    private void SpawnCoin(float x, float z)
    {
        if (coinMaterial == null) coinMaterial = ProcKit.GetMaterial(new Color(1f, 0.8f, 0.15f), 0.6f, 0.4f, 0.6f);
        GameObject go = ProcKit.Primitive(PrimitiveType.Cylinder, "Highway Coin", null, V(x, 1f, z), new Vector3(0.55f, 0.05f, 0.55f), coinMaterial);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        coins.Add(new Coin { go = go, x = x, z = z });
    }

    private void UpdateCoins(float pz, float dt)
    {
        float px = player.position.x;
        float py = player.position.y;
        for (int i = coins.Count - 1; i >= 0; i--)
        {
            Coin c = coins[i];
            if (c.go == null)
            {
                coins.RemoveAt(i);
                continue;
            }
            if (c.z < pz - 15f)
            {
                Destroy(c.go);
                coins.RemoveAt(i);
                continue;
            }

            c.go.transform.Rotate(Vector3.up, 180f * dt, Space.World);
            Vector3 p = c.go.transform.position;
            p.y = 1f + Mathf.Sin(Time.time * 4f + c.z) * 0.1f;
            c.go.transform.position = p;

            if (Mathf.Abs(c.z - pz) < 1.2f && Mathf.Abs(c.x - px) < 0.9f && py < 2.2f)
            {
                if (CoinsField != null) CoinsField.SetValue(game, (int)CoinsField.GetValue(game) + 1);
                Destroy(c.go);
                coins.RemoveAt(i);
            }
        }
    }

    private void OnDestroy()
    {
        Active = false;
        ClearTraffic();
    }
}
