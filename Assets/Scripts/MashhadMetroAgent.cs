using UnityEngine;

/// <summary>
/// Lets the pursuing agent follow the runner over the metro trains. The agent's position belongs to
/// MashhadAgentChase; this only lifts the agent's visible body: it hops up in front of a train in its lane, runs
/// along the roof and drops off the end, so the agent no longer walks through the carriages. Visual only.
/// </summary>
[DefaultExecutionOrder(1250)]
public sealed class MashhadMetroAgent : MonoBehaviour
{
    private const float LaneWidth = 2.2f;
    private const float HopLength = 2.4f;
    private const float DropLength = 1.6f;
    private const float BodyShift = 2f;

    private Transform agent;
    private Transform body;
    private float lift;
    private float nextFind;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadMetroAgent>() != null) return;
        var host = new GameObject("MR_Metro_Agent");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadMetroAgent>();
    }

    private static void Seg(int chunkStart, int k, out float z0, out float z1, out int lane)
    {
        int ci = chunkStart / RouteMap.ChunkLength;
        z0 = chunkStart + 22f + k * 48f + Rand(ci * 7 + k) * 8f;
        z1 = z0 + 17f + Rand(ci * 13 + k * 5) * 6f;
        lane = Mathf.FloorToInt(Rand(ci * 3 + k * 11) * 3f) - 1;
    }

    private static float Rand(int seed)
    {
        float v = Mathf.Sin(seed * 12.9898f) * 43758.5453f;
        return v - Mathf.Floor(v);
    }

    /// <summary>Roof height under a body at (x, z): 0 on the ground, up to the roof height with a hop before and a drop after the train.</summary>
    public static float LiftAt(float z, float x)
    {
        int lane = Mathf.Clamp(Mathf.RoundToInt(x / LaneWidth), -1, 1);
        if (Mathf.Abs(x - lane * LaneWidth) > 1.1f) return 0f;

        float roof = MashhadMetroRoofs.RoofHeight;
        float best = 0f;
        int center = Mathf.Max(0, Mathf.FloorToInt(z / RouteMap.ChunkLength));
        for (int ci = Mathf.Max(0, center - 1); ci <= center + 1; ci++)
        {
            int s = ci * RouteMap.ChunkLength;
            if (RouteMap.ZoneAt(s) != RouteZone.Metro) continue;
            for (int k = 0; k < 3; k++)
            {
                float z0, z1;
                int segLane;
                Seg(s, k, out z0, out z1, out segLane);
                if (segLane != lane) continue;

                if (z >= z0 && z <= z1)
                {
                    best = Mathf.Max(best, roof);
                }
                else if (z >= z0 - HopLength && z < z0)
                {
                    float t = (z - (z0 - HopLength)) / HopLength;
                    best = Mathf.Max(best, roof * t + Mathf.Sin(t * Mathf.PI) * 0.7f);
                }
                else if (z > z1 && z <= z1 + DropLength)
                {
                    float t = (z - z1) / DropLength;
                    best = Mathf.Max(best, roof * (1f - t * t));
                }
            }
        }
        return best;
    }

    private void FindAgent()
    {
        if (body != null || Time.unscaledTime < nextFind) return;
        nextFind = Time.unscaledTime + 1f;
        MashhadHeroCharacter[] heroes = FindObjectsOfType<MashhadHeroCharacter>(true);
        for (int i = 0; i < heroes.Length; i++)
        {
            if (!heroes[i].isAgent || heroes[i].introMode) continue;
            Transform b = heroes[i].transform.Find("MR_Hero_A");
            if (b == null) continue;
            agent = heroes[i].transform;
            body = b;
            return;
        }
    }

    private void LateUpdate()
    {
        if (MashhadIntro.Active) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        FindAgent();
        if (body == null || agent == null)
        {
            lift = 0f;
            return;
        }

        float shift = MashhadAgentChase.Stunned ? 0f : BodyShift;
        float target = LiftAt(agent.position.z + shift, agent.position.x);
        lift = Mathf.MoveTowards(lift, target, 14f * dt);
        body.position += Vector3.up * lift;
    }
}
