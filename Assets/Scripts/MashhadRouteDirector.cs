using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adds the multi-zone route (BRT street, shrine portal and tunnel, metro hall, ring road) to the game without
/// editing RunnerGame:
///  - builds the environment chunks of every non-BRT zone ahead of the runner and the shrine on each portal;
///  - removes the old BRT props that RunnerGame still builds outside BRT zones;
///  - tells the corridor director to skip street segments outside BRT, and hides roadside life and railings there;
///  - blends fog, ambient and sun toward the zone ahead and announces a zone when it is entered;
///  - tilts the camera up toward the shrine while it rises over the end of the BRT street;
///  - removes obstacles close to a zone boundary so the change of scenery is never a trap.
/// Visual only; the lanes are never changed.
/// </summary>
[DefaultExecutionOrder(1100)]
public sealed class MashhadRouteDirector : MonoBehaviour
{
    public static float ShrineLook;

    private const float Ahead = 260f;
    private const float Behind = 32f;

    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo WorldObjectsField = typeof(RunnerGame).GetField("worldObjects", Flags);
    private static readonly FieldInfo BuiltField = typeof(MashhadCorridorDirector).GetField("built", Flags);
    private static FieldInfo itemGameObject;
    private static FieldInfo itemKind;
    private static FieldInfo itemCollected;

    private static readonly HashSet<string> OldScenery = new HashSet<string>
    {
        "Ground", "BRT Road", "Lane Mark", "BRT Right Pole", "MR_Original_BRT_Station", "MR_Original_BRT_Bus",
        "MR_Original_Street_Light", "MR_Original_BRT_Wayfinding_Sign", "MR_Original_Cypress_Street_Tree",
        "MR_Original_Mashhad_City_Building", "MR_Distant_Shrine_Skyline_Landmark"
    };

    private readonly List<GameObject> chunks = new List<GameObject>();
    private RunnerGame game;
    private Transform player;
    private MashhadCorridorDirector corridor;
    private Light sun;
    private int nextZ;
    private float lastZ;
    private float nextScan;
    private float nextGate;
    private RouteZone currentZone = RouteZone.Brt;
    private string toast = string.Empty;
    private float toastTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadRouteDirector>() != null) return;
        var host = new GameObject("MR_Route_Director");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadRouteDirector>();
    }

    private bool Acquire()
    {
        if (game == null)
        {
            game = FindObjectOfType<RunnerGame>();
            player = null;
            sun = null;
            corridor = null;
            ResetRoute(0f);
            ShrineLook = 0f;
        }
        if (game == null) return false;
        if (player == null)
        {
            GameObject go = GameObject.Find("Player");
            if (go == null) return false;
            player = go.transform;
            ResetRoute(player.position.z);
        }
        return true;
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
        currentZone = RouteMap.ZoneAt(z);
    }

    private void Update()
    {
        if (!Acquire()) return;
        if (Time.timeScale <= 0f) return;

        float pz = player.position.z;
        if (pz < lastZ - 150f) ResetRoute(pz);
        lastZ = pz;

        SkipCorridorSegments(pz);
        BuildChunks(pz);
        UpdateAtmosphere(pz);
        UpdateLook(pz);
        UpdateToast(pz);

        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.2f;
            TidyScenery();
            ThinObstacles(pz);
        }
        if (Time.unscaledTime >= nextGate)
        {
            nextGate = Time.unscaledTime + 0.5f;
            GateChunks("MR_Roadside_Life", "MR_Roadside_", true);
            GateChunks("MR_Railings", "MR_Railing_", false);
        }
    }

    private void LateUpdate()
    {
        if (player == null || ShrineLook < 0.001f) return;
        if (MashhadIntro.Active) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        float py = Mathf.Clamp(player.position.y, 0f, 3f);
        Vector3 rigLook = new Vector3(player.position.x, 0.9f + py * 0.4f, player.position.z + 4.5f);
        Vector3 shrineLook = new Vector3(player.position.x, 22f, player.position.z + 60f);
        cam.transform.LookAt(Vector3.Lerp(rigLook, shrineLook, ShrineLook));
    }

    private void BuildChunks(float pz)
    {
        while (pz + Ahead >= nextZ)
        {
            int s = nextZ;
            int e = s + RouteMap.ChunkLength;
            RouteZone zone = RouteMap.ZoneAt(s);
            if (zone != RouteZone.Brt)
            {
                chunks.Add(EnvironmentFactory.Build(zone, s, e));
                if (RouteMap.HasShrine(s)) chunks.Add(ShrineComplex.Build(s));
            }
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
    }

    private void SkipCorridorSegments(float pz)
    {
        if (BuiltField == null) return;
        if (corridor == null) corridor = FindObjectOfType<MashhadCorridorDirector>();
        if (corridor == null) return;
        var built = BuiltField.GetValue(corridor) as Dictionary<int, GameObject>;
        if (built == null) return;

        int len = MashhadCityBuilder.SegmentLength;
        int first = Mathf.FloorToInt((pz - 90f) / len) - 1;
        int last = Mathf.FloorToInt((pz + 270f) / len) + 1;
        for (int s = Mathf.Max(first, -1); s <= last; s++)
        {
            if (built.ContainsKey(s)) continue;
            if (RouteMap.ZoneAt(s * len + len * 0.5f) != RouteZone.Brt) built[s] = null;
        }
    }

    private void UpdateAtmosphere(float pz)
    {
        if (sun == null)
        {
            GameObject go = GameObject.Find("Sun");
            if (go != null) sun = go.GetComponent<Light>();
        }

        Atmosphere target = RouteMap.Profile(RouteMap.ZoneAt(pz + 30f));
        var current = new Atmosphere
        {
            fog = RenderSettings.fogColor,
            ambientSky = RenderSettings.ambientSkyColor,
            ambientEquator = RenderSettings.ambientEquatorColor,
            ambientGround = RenderSettings.ambientGroundColor,
            sunColor = sun != null ? sun.color : target.sunColor,
            fogStart = RenderSettings.fogStartDistance,
            fogEnd = RenderSettings.fogEndDistance,
            sunIntensity = sun != null ? sun.intensity : target.sunIntensity
        };
        Atmosphere blended = Atmosphere.Lerp(current, target, Mathf.Clamp01(Time.deltaTime * 2.5f));

        RenderSettings.ambientSkyColor = blended.ambientSky;
        RenderSettings.ambientEquatorColor = blended.ambientEquator;
        RenderSettings.ambientGroundColor = blended.ambientGround;
        RenderSettings.fogColor = blended.fog;
        RenderSettings.fogStartDistance = blended.fogStart;
        RenderSettings.fogEndDistance = blended.fogEnd;
        if (sun != null)
        {
            sun.color = blended.sunColor;
            sun.intensity = blended.sunIntensity;
        }
        Camera cam = Camera.main;
        if (cam != null) cam.backgroundColor = blended.fog;
    }

    private void UpdateLook(float pz)
    {
        int portal = RouteMap.NextPortalZ(pz);
        float wanted = 0f;
        if (portal > 0)
        {
            float distanceToPortal = portal - pz;
            wanted = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(230f, 120f, distanceToPortal)) * Mathf.InverseLerp(10f, 40f, distanceToPortal);
        }
        ShrineLook = Mathf.MoveTowards(ShrineLook, wanted, Time.deltaTime * 0.8f);
    }

    private void UpdateToast(float pz)
    {
        RouteZone here = RouteMap.ZoneAt(pz);
        if (here != currentZone)
        {
            currentZone = here;
            toast = RouteMap.Name(here);
            toastTimer = 3f;
        }
        if (toastTimer > 0f) toastTimer -= Time.deltaTime;
    }

    private void TidyScenery()
    {
        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject root = roots[i];
            if (!OldScenery.Contains(root.name)) continue;
            if (RouteMap.ZoneAt(root.transform.position.z) != RouteZone.Brt) Destroy(root);
        }
    }

    private void ThinObstacles(float pz)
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
            if (z < pz) continue;
            if (Convert.ToInt32(itemKind.GetValue(item)) < 2) continue;
            if (RouteMap.IsTransitionSafe(z)) itemCollected.SetValue(item, true);
        }
    }

    private static void GateChunks(string hostName, string prefix, bool avoidGate)
    {
        GameObject host = GameObject.Find(hostName);
        if (host == null) return;
        Transform t = host.transform;
        for (int i = 0; i < t.childCount; i++)
        {
            Transform c = t.GetChild(i);
            if (!c.name.StartsWith(prefix)) continue;
            int index;
            if (!int.TryParse(c.name.Substring(prefix.Length), out index)) continue;
            float center = index * 96f + 48f;
            bool on = RouteMap.ZoneAt(center) == RouteZone.Brt;
            if (on && avoidGate && MashhadCityBuilder.InGateZone(center, 12f)) on = false;
            if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
        }
    }

    private void OnGUI()
    {
        if (toastTimer <= 0f || game == null) return;
        if (MashhadIntro.Active) return;
        float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1080f, Screen.height / 1920f), 0.75f, 1.35f);
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
        var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 44, fontStyle = FontStyle.Bold };
        style.normal.textColor = new Color(1f, 1f, 1f, Mathf.Clamp01(toastTimer));
        GUI.Label(new Rect(0f, 300f, Screen.width / scale, 80f), toast, style);
        GUI.matrix = old;
    }
}
