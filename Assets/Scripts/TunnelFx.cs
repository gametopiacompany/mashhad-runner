using UnityEngine;

/// <summary>
/// Live effects for the underpass (tunnel) zone, installed automatically:
///  - hazard lamps of the roadworks blink in two alternating phases (shared animated materials);
///  - the welding spark flickers;
///  - a small pool of real point lights follows the runner along the ceiling lamps while the tunnel is ahead, so
///    the road and walls are actually lit; two more lights pulse amber and white at the roadworks bay.
/// Everything fades in when the tunnel comes into view and off when it ends. Visual only.
/// </summary>
public sealed class TunnelFx : MonoBehaviour
{
    private const int LampCount = 4;
    private static readonly Color Amber = new Color(1f, 0.62f, 0.1f);

    private static Material hazardA;
    private static Material hazardB;
    private static Material weld;

    public static Material HazardA
    {
        get
        {
            if (hazardA == null) hazardA = ProcKit.CreateMaterial(Amber, 0.2f, 0f, 1f);
            return hazardA;
        }
    }

    public static Material HazardB
    {
        get
        {
            if (hazardB == null) hazardB = ProcKit.CreateMaterial(Amber, 0.2f, 0f, 1f);
            return hazardB;
        }
    }

    public static Material Weld
    {
        get
        {
            if (weld == null) weld = ProcKit.CreateMaterial(new Color(0.7f, 0.85f, 1f), 0.2f, 0f, 1f);
            return weld;
        }
    }

    private readonly Light[] lamps = new Light[LampCount];
    private Light hazardLight;
    private Light workLight;
    private Transform player;
    private float level;
    private float nextFind;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<TunnelFx>() != null) return;
        var host = new GameObject("MR_Tunnel_Fx");
        DontDestroyOnLoad(host);
        host.AddComponent<TunnelFx>();
    }

    private void Awake()
    {
        for (int i = 0; i < LampCount; i++)
        {
            lamps[i] = MakeLight("Tunnel Lamp " + i, new Color(1f, 0.9f, 0.7f), 20f);
        }
        hazardLight = MakeLight("Roadworks Hazard", Amber, 16f);
        workLight = MakeLight("Roadworks Floodlight", new Color(0.85f, 0.92f, 1f), 14f);
    }

    private Light MakeLight(string lightName, Color color, float range)
    {
        var go = new GameObject(lightName);
        go.transform.SetParent(transform, false);
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = 0f;
        l.shadows = LightShadows.None;
        l.enabled = false;
        return l;
    }

    private static void SetEmission(Material m, Color c)
    {
        m.SetColor("_EmissionColor", c);
    }

    /// <summary>First ceiling lamp at or after z. Lamps sit at chunkStart + 4 + 12 k for 12 k below the chunk length.</summary>
    private static float NextLamp(float z)
    {
        int chunk = Mathf.Max(0, Mathf.FloorToInt(z / RouteMap.ChunkLength));
        for (int guard = 0; guard < 4; guard++)
        {
            float start = chunk * RouteMap.ChunkLength;
            int k = Mathf.Max(0, Mathf.CeilToInt((z - start - 4f) / 12f));
            if (12 * k < RouteMap.ChunkLength) return start + 4f + 12f * k;
            chunk++;
        }
        return z;
    }

    private void Update()
    {
        float t = Time.time;
        bool phase = Mathf.Repeat(t * 2.4f, 1f) < 0.5f;
        if (hazardA != null) SetEmission(hazardA, Amber * (phase ? 2.4f : 0.12f));
        if (hazardB != null) SetEmission(hazardB, Amber * (phase ? 0.12f : 2.4f));
        if (weld != null) SetEmission(weld, new Color(0.7f, 0.85f, 1f) * (Mathf.PerlinNoise(t * 14f, 0.3f) > 0.55f ? 3.5f : 0.1f));

        if (player == null)
        {
            if (Time.unscaledTime < nextFind) return;
            nextFind = Time.unscaledTime + 1f;
            GameObject go = GameObject.Find("Player");
            if (go == null) return;
            player = go.transform;
        }

        float pz = player.position.z;
        bool inTunnel = RouteMap.ZoneAt(pz + 30f) == RouteZone.Underpass;
        level = Mathf.MoveTowards(level, inTunnel ? 1f : 0f, Time.deltaTime * 1.5f);
        bool on = level > 0.01f;

        float lamp = pz - 6f;
        for (int i = 0; i < LampCount; i++)
        {
            lamp = NextLamp(lamp);
            lamps[i].enabled = on;
            lamps[i].intensity = 1.6f * level;
            lamps[i].transform.position = new Vector3(0f, 6.6f, lamp);
            lamp += 1f;
        }

        bool near = false;
        float bay = 0f;
        int chunk = Mathf.FloorToInt(pz / RouteMap.ChunkLength);
        for (int c = Mathf.Max(0, chunk - 1); c <= chunk + 1; c++)
        {
            int s = c * RouteMap.ChunkLength;
            if (!TunnelDetails.IsWorksChunk(s)) continue;
            float z = s + (TunnelDetails.BayStart + TunnelDetails.BayEnd) * 0.5f;
            if (Mathf.Abs(z - pz) < 120f)
            {
                near = true;
                bay = z;
            }
        }

        hazardLight.enabled = near && on;
        workLight.enabled = near && on;
        if (near)
        {
            float pulse = Mathf.Lerp(0.6f, 3f, Mathf.Sin(t * 7.5f) * 0.5f + 0.5f);
            hazardLight.intensity = pulse * level;
            hazardLight.transform.position = new Vector3(-8f, 3.2f, bay - 10f);
            workLight.intensity = 2.2f * level;
            workLight.transform.position = new Vector3(-12f, 2f, bay + 4f);
        }
    }
}
