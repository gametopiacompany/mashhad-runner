using UnityEngine;

/// <summary>
/// Real lights for the metro hall. The hall is built from emissive boxes, which glow but light nothing, so the scene
/// looked dark. A row of warm point lights hangs under the ceiling and is leapfrogged along with the runner: each light
/// keeps a fixed slot every 20 m and is only on inside the metro zone. Visual only.
/// </summary>
[DefaultExecutionOrder(1200)]
public sealed class MashhadMetroLights : MonoBehaviour
{
    private const int Count = 8;
    private const float Spacing = 20f;
    private const float Height = 6.3f;
    private const float Range = 26f;
    private const float Intensity = 1.5f;

    private readonly Light[] lights = new Light[Count];
    private Transform player;
    private float nextFind;
    private float blend;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadMetroLights>() != null) return;
        var host = new GameObject("MR_Metro_Lights");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadMetroLights>();
    }

    private void Build()
    {
        for (int i = 0; i < Count; i++)
        {
            var go = new GameObject("Metro Light " + i);
            go.transform.SetParent(transform, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.range = Range;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            lights[i] = light;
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
        }
        if (lights[0] == null) Build();

        float pz = player.position.z;
        bool inMetro = RouteMap.ZoneAt(pz + 30f) == RouteZone.Metro || RouteMap.ZoneAt(pz) == RouteZone.Metro;
        blend = Mathf.MoveTowards(blend, inMetro ? 1f : 0f, Time.unscaledDeltaTime * 2.5f);

        int baseSlot = Mathf.FloorToInt((pz - Spacing) / Spacing);
        for (int i = 0; i < Count; i++)
        {
            int slot = baseSlot + i;
            int index = ((slot % Count) + Count) % Count;
            float z = slot * Spacing + Spacing * 0.5f;
            Light light = lights[index];
            light.transform.position = new Vector3((slot % 2 == 0) ? -3f : 3f, Height, z);
            bool metroHere = RouteMap.ZoneAt(z) == RouteZone.Metro;
            light.intensity = metroHere ? Intensity * blend : 0f;
            if (light.enabled != (light.intensity > 0.01f)) light.enabled = light.intensity > 0.01f;
        }
    }
}
