using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Pursuing agent without editing RunnerGame. This component owns the agent's distance behind the player:
///  - Recover: after every hit (or at the start) the agent runs back into view (to 4.4 m).
///  - Chase: it then closes in slowly to the catch distance. While further than 3.75 m it looks ahead and steps around
///    obstacles; closer than that it has tunnel vision. If the player dodges (lane change, jump or slide) and an
///    obstacle is in the agent's way, it crashes into it.
///  - Stunned: it lies on the road for 2.5 s while the player runs on.
///  - Away: it gets up and sprints back until it is in view again, then the next chase loop starts.
/// The agent reacts late (0.35 s) and moves sideways at a limited speed, so a sudden change of path fools it. It cannot
/// catch the player from another lane. The visible body is shifted 1.5 m towards the player so it is seen from the
/// close camera. Uses reflection on RunnerGame's private fields; if they are missing the original behaviour stays.
/// </summary>
public sealed class MashhadAgentChase : MonoBehaviour
{
    /// <summary>True while the agent lies on the road after a crash. Read by MashhadHeroCharacter for the fall pose.</summary>
    public static bool Stunned { get; private set; }

    /// <summary>How far the agent's visible body is moved towards the player. Read by MashhadHeroCharacter.</summary>
    public static float VisualOffset { get; private set; }

    private enum Mode
    {
        Recover,
        Chase,
        Stunned,
        Away
    }

    private const float LaneWidth = 2.2f;
    private const float VisibleGap = 4.4f;
    private const float AwareGap = 3.75f;
    private const float CatchGap = 3.1f;
    private const float HoldGap = 3.45f;
    private const float CloseRate = 0.13f;
    private const float RecoverSpeed = 2.4f;
    private const float AwaySpeed = 3.4f;
    private const float StunSeconds = 2.5f;
    private const float VisualShift = 1.5f;
    private const float ReactionDelay = 0.35f;
    private const float AgentLateralSpeed = 5f;
    private const float ScanInterval = 0.05f;

    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo AgentDistanceField = typeof(RunnerGame).GetField("agentDistance", Flags);
    private static readonly FieldInfo WorldObjectsField = typeof(RunnerGame).GetField("worldObjects", Flags);
    private static readonly FieldInfo GameOverField = typeof(RunnerGame).GetField("gameOver", Flags);

    private static FieldInfo itemGameObject;
    private static FieldInfo itemKind;

    private readonly List<Vector2> history = new List<Vector2>();
    private readonly List<Vector3> obstacles = new List<Vector3>();
    private RunnerGame game;
    private Transform player;
    private Transform agent;
    private Mode mode = Mode.Recover;
    private bool gapInit;
    private float gap = 8f;
    private float agentX;
    private float stunTimer;
    private float stunZ;
    private float nextScan;
    private float nextAcquire;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadAgentChase>() != null) return;
        var host = new GameObject("MR_Agent_Chase");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadAgentChase>();
    }

    private void ResetState()
    {
        Stunned = false;
        VisualOffset = 0f;
        gapInit = false;
        mode = Mode.Recover;
        history.Clear();
        obstacles.Clear();
    }

    private bool Acquire()
    {
        if (AgentDistanceField == null) return false;
        if (game == null)
        {
            game = FindObjectOfType<RunnerGame>();
            player = null;
            agent = null;
            ResetState();
        }
        if (game == null) return false;
        if (Time.unscaledTime < nextAcquire && (player == null || agent == null)) return false;
        if (player == null)
        {
            GameObject go = GameObject.Find("Player");
            if (go == null)
            {
                nextAcquire = Time.unscaledTime + 0.5f;
                return false;
            }
            player = go.transform;
        }
        if (agent == null)
        {
            MashhadHeroCharacter[] heroes = FindObjectsOfType<MashhadHeroCharacter>();
            for (int i = 0; i < heroes.Length; i++)
            {
                if (!heroes[i].isAgent || heroes[i].introMode) continue;
                agent = heroes[i].transform;
                agentX = agent.position.x;
                break;
            }
            if (agent == null)
            {
                nextAcquire = Time.unscaledTime + 0.5f;
                return false;
            }
        }
        return true;
    }

    private void ApplyAgent(float z)
    {
        agent.position = new Vector3(agentX, agent.position.y, z);
        AgentDistanceField.SetValue(game, gap);
    }

    private bool GameOver()
    {
        if (GameOverField == null) return false;
        object value = GameOverField.GetValue(game);
        return value is bool && (bool)value;
    }

    private float DelayedPlayerX(float time)
    {
        for (int i = history.Count - 1; i >= 0; i--)
        {
            if (history[i].x <= time) return history[i].y;
        }
        return history.Count > 0 ? history[0].y : player.position.x;
    }

    private void ScanObstacles()
    {
        obstacles.Clear();
        if (WorldObjectsField == null) return;
        IList list = WorldObjectsField.GetValue(game) as IList;
        if (list == null) return;

        float az = agent.position.z;
        for (int i = 0; i < list.Count; i++)
        {
            object item = list[i];
            if (item == null) continue;
            if (itemGameObject == null || itemKind == null)
            {
                Type t = item.GetType();
                itemGameObject = t.GetField("gameObject");
                itemKind = t.GetField("kind");
                if (itemGameObject == null || itemKind == null) return;
            }

            GameObject go = itemGameObject.GetValue(item) as GameObject;
            if (go == null || !go.activeSelf) continue;
            Vector3 p = go.transform.position;
            if (p.z < az - 3f || p.z > az + 12f) continue;
            int kind = Convert.ToInt32(itemKind.GetValue(item));
            if (kind < 2) continue;
            obstacles.Add(new Vector3(p.x, kind, p.z));
        }
    }

    private bool Blocked(int lane, float agentZ)
    {
        float x = lane * LaneWidth;
        for (int i = 0; i < obstacles.Count; i++)
        {
            Vector3 o = obstacles[i];
            float ahead = o.z - agentZ;
            if (Mathf.Abs(o.x - x) < 1.1f && ahead > -1f && ahead < 9f) return true;
        }
        return false;
    }

    private int AvoidBlocked(int lane, float agentZ)
    {
        if (!Blocked(lane, agentZ)) return lane;
        int best = lane;
        float bestDistance = float.MaxValue;
        for (int candidate = -1; candidate <= 1; candidate++)
        {
            if (candidate == lane || Blocked(candidate, agentZ)) continue;
            float d = Mathf.Abs(candidate * LaneWidth - agentX);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = candidate;
            }
        }
        return best;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        if (!Acquire())
        {
            Stunned = false;
            return;
        }
        if (GameOver())
        {
            Stunned = false;
            return;
        }

        float fieldGap = (float)AgentDistanceField.GetValue(game);
        if (!gapInit)
        {
            gapInit = true;
            gap = fieldGap;
            mode = Mode.Recover;
        }
        else if (mode == Mode.Chase && fieldGap > gap + 1.5f)
        {
            mode = Mode.Recover;
            gap = fieldGap;
        }

        float now = Time.time;
        history.Add(new Vector2(now, player.position.x));
        while (history.Count > 2 && history[0].x < now - 1.5f) history.RemoveAt(0);

        if (mode == Mode.Stunned)
        {
            VisualOffset = 0f;
            stunTimer -= dt;
            gap = player.position.z - stunZ;
            ApplyAgent(stunZ);
            if (stunTimer <= 0f)
            {
                Stunned = false;
                mode = Mode.Away;
                history.Clear();
                agentX = player.position.x;
            }
            return;
        }

        VisualOffset = VisualShift;
        bool aligned = Mathf.Abs(agentX - player.position.x) < 1.35f;
        if (mode == Mode.Recover)
        {
            gap = Mathf.Max(VisibleGap, gap - RecoverSpeed * dt);
            if (gap <= VisibleGap + 0.001f) mode = Mode.Chase;
        }
        else if (mode == Mode.Away)
        {
            gap = Mathf.Max(VisibleGap, gap - AwaySpeed * dt);
            if (gap <= VisibleGap + 0.001f) mode = Mode.Chase;
        }
        else
        {
            gap = Mathf.Max(aligned ? CatchGap : HoldGap, gap - CloseRate * dt);
        }

        if (now >= nextScan)
        {
            nextScan = now + ScanInterval;
            ScanObstacles();
        }

        float agentZ = player.position.z - gap;
        int lane = Mathf.Clamp(Mathf.RoundToInt(DelayedPlayerX(now - ReactionDelay) / LaneWidth), -1, 1);
        if (gap > AwareGap) lane = AvoidBlocked(lane, agentZ);
        agentX = Mathf.MoveTowards(agentX, lane * LaneWidth, AgentLateralSpeed * dt);

        if (!aligned && gap < HoldGap)
        {
            gap = HoldGap + 0.05f;
            agentZ = player.position.z - gap;
        }
        ApplyAgent(agentZ);

        if (mode != Mode.Chase || gap > AwareGap) return;
        for (int i = 0; i < obstacles.Count; i++)
        {
            Vector3 o = obstacles[i];
            if (Mathf.Abs(o.z - agentZ) < 1.3f && Mathf.Abs(o.x - agentX) < 1f)
            {
                mode = Mode.Stunned;
                Stunned = true;
                stunTimer = StunSeconds;
                stunZ = o.z - 1.45f;
                return;
            }
        }
    }
}
