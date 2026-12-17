using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Smarter pursuing agent without editing RunnerGame:
///  - The agent reacts late (0.35 s) and changes lane at a limited speed, so a sudden change of path fools it.
///  - While it is further than 5.5 m behind it looks ahead and steps around obstacles in its lane.
///  - When it is closer than that it only watches the player (tunnel vision). If the player dodges (lane change, jump
///    or slide) and an obstacle is in the agent's way, the agent crashes into it, lies on the road for 3 s and then
///    resumes the chase from 16 m behind, until the next loop of the chase.
///  - An agent that is not in the player's lane can no longer catch the player.
/// Uses reflection on RunnerGame's private fields. If they cannot be found the original behaviour is left alone.
/// </summary>
public sealed class MashhadAgentChase : MonoBehaviour
{
    /// <summary>True while the agent lies on the road after a crash. Read by MashhadHeroCharacter for the fall pose.</summary>
    public static bool Stunned { get; private set; }

    private const float LaneWidth = 2.2f;
    private const float CloseGap = 5.5f;
    private const float HoldGap = 3.45f;
    private const float ReactionDelay = 0.35f;
    private const float AgentLateralSpeed = 5f;
    private const float StunSeconds = 3f;
    private const float RecoverGap = 16f;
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

    private bool Acquire()
    {
        if (AgentDistanceField == null) return false;
        if (game == null)
        {
            game = FindObjectOfType<RunnerGame>();
            player = null;
            agent = null;
            Stunned = false;
            history.Clear();
            obstacles.Clear();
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

    private void SetAgentDistance(float value)
    {
        AgentDistanceField.SetValue(game, value);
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

    private void BeginStun(float obstacleZ)
    {
        Stunned = true;
        stunTimer = StunSeconds;
        stunZ = obstacleZ - 1.45f;
    }

    private void UpdateStun(float dt)
    {
        stunTimer -= dt;
        agent.position = new Vector3(agentX, agent.position.y, stunZ);
        SetAgentDistance(player.position.z - stunZ);
        if (stunTimer > 0f) return;

        Stunned = false;
        SetAgentDistance(RecoverGap);
        history.Clear();
        agentX = player.position.x;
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

        float now = Time.time;
        history.Add(new Vector2(now, player.position.x));
        while (history.Count > 2 && history[0].x < now - 1.5f) history.RemoveAt(0);

        if (Stunned)
        {
            UpdateStun(dt);
            return;
        }

        if (now >= nextScan)
        {
            nextScan = now + ScanInterval;
            ScanObstacles();
        }

        float agentZ = agent.position.z;
        float gap = player.position.z - agentZ;
        int lane = Mathf.Clamp(Mathf.RoundToInt(DelayedPlayerX(now - ReactionDelay) / LaneWidth), -1, 1);
        if (gap >= CloseGap) lane = AvoidBlocked(lane, agentZ);

        agentX = Mathf.MoveTowards(agentX, lane * LaneWidth, AgentLateralSpeed * dt);
        agent.position = new Vector3(agentX, agent.position.y, agentZ);

        if (Mathf.Abs(agentX - player.position.x) > 1.35f && gap < HoldGap)
        {
            float held = HoldGap + 0.05f;
            SetAgentDistance(held);
            agent.position = new Vector3(agentX, agent.position.y, player.position.z - held);
            agentZ = agent.position.z;
        }

        for (int i = 0; i < obstacles.Count; i++)
        {
            Vector3 o = obstacles[i];
            if (Mathf.Abs(o.z - agentZ) < 1.3f && Mathf.Abs(o.x - agentX) < 1f)
            {
                BeginStun(o.z);
                return;
            }
        }
    }
}
