using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Opening scene for every run. The game is frozen (timeScale 0) while two staged cartoon actors play: the hero
/// sprays an ad on the inner back wall of a bus station while two passengers wait there, the agent walks in and
/// whistles, the hero is startled and sprints out of the station to the start line with the agent behind, then the
/// real run begins. Tap or press any key to skip.
/// Letterbox bars hide the plain HUD during the scene. RunnerGame is not edited; its private state is reset by
/// reflection when the scene ends so no input made during the intro leaks into the run.
/// </summary>
[DefaultExecutionOrder(1100)]
public sealed class MashhadIntro : MonoBehaviour
{
    public static bool Active { get; private set; }

    private sealed class Piece
    {
        public GameObject go;
        public float time;
    }

    private const float AgentEnterTime = 2.4f;
    private const float AgentWalkTime = 1.2f;
    private const float SprayEnd = 3.6f;
    private const float RunStart = 4.8f;
    private const float RunSpeed = 9.5f;
    private const float AgentChaseSpeed = 10.5f;
    private const float AgentGap = 8f;
    private const float SkipAfter = 0.8f;
    private const float SprayYaw = -90f;

    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo PlayerField = typeof(RunnerGame).GetField("player", Flags);
    private static readonly FieldInfo AgentField = typeof(RunnerGame).GetField("agent", Flags);
    private static readonly FieldInfo LaneField = typeof(RunnerGame).GetField("lane", Flags);
    private static readonly string[] ResetFloats = { "verticalVelocity", "jumpBufferTimer", "slideTimer" };
    private static readonly string[] ResetBools = { "touchLeft", "touchRight", "touchJump", "touchSlide" };

    private static readonly Vector3[] Path =
    {
        new Vector3(-8.85f, 0f, -16.4f),
        new Vector3(-6.9f, 0f, -10f),
        new Vector3(0f, 0f, 0f)
    };
    private static readonly float PathLength = ComputeLength();
    private static readonly Vector3 CamA = new Vector3(-3.6f, 1.8f, -11.6f);
    private static readonly Vector3 CamB = new Vector3(-4.2f, 1.7f, -12.6f);
    private static readonly Vector3 LookA = new Vector3(-8.8f, 1.3f, -16f);
    private static readonly Vector3 LookB = new Vector3(-8.6f, 1.3f, -16f);
    private static readonly Vector3 AgentStart = new Vector3(-1.5f, 0f, -8f);
    private static readonly Vector3 AgentStop = new Vector3(-4.8f, 0f, -12.2f);

    private readonly List<Piece> pieces = new List<Piece>();
    private readonly List<GameObject> persons = new List<GameObject>();
    private readonly List<Renderer> hidden = new List<Renderer>();
    private RunnerGame game;
    private int gameId;
    private Camera cam;
    private GameObject stage;
    private GameObject heroObject;
    private GameObject agentObject;
    private MashhadHeroCharacter heroActor;
    private MashhadHeroCharacter agentActor;
    private float startTime;
    private float previousScale = 1f;
    private float nextCheck;
    private float nextHide;
    private float heroYaw;
    private float agentYaw;
    private Vector3 agentPos;
    private Vector3 camPos;
    private Vector3 camLook;
    private string caption = "";
    private bool skipRequested;
    private GUIStyle captionStyle;
    private GUIStyle hintStyle;

    private static float ComputeLength()
    {
        float total = 0f;
        for (int i = 0; i < Path.Length - 1; i++) total += (Path[i + 1] - Path[i]).magnitude;
        return total;
    }

    private static Vector3 PointAt(float s, out Vector3 direction)
    {
        float remaining = s;
        for (int i = 0; i < Path.Length - 1; i++)
        {
            Vector3 d = Path[i + 1] - Path[i];
            float length = d.magnitude;
            if (remaining <= length || i == Path.Length - 2)
            {
                direction = d / length;
                return Path[i] + direction * Mathf.Min(remaining, length);
            }
            remaining -= length;
        }
        direction = Vector3.forward;
        return Path[Path.Length - 1];
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadIntro>() != null) return;
        var host = new GameObject("MR_Intro");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadIntro>();
    }

    private static Material Mat(string name, float r, float g, float b)
    {
        return MashhadMaterials.Get(name, new Color(r, g, b), 0.02f, 0.3f, 0f);
    }

    private void AddPiece(string name, float time, Action<MashhadMeshBatch> build)
    {
        var b = new MashhadMeshBatch();
        build(b);
        GameObject go = b.Build(name, stage.transform, false);
        go.SetActive(false);
        pieces.Add(new Piece { go = go, time = time });
    }

    private GameObject BuildPerson(string name, Vector3 p, bool sitting, Material shirt, Material trousers, Material hair)
    {
        Material skin = Mat("MR_Intro_Skin", 0.92f, 0.72f, 0.56f);
        var b = new MashhadMeshBatch();
        float seat = 0.45f;
        for (int side = -1; side <= 1; side += 2)
        {
            float x = p.x + side * 0.1f;
            if (sitting)
            {
                b.Ellipsoid(trousers, new Vector3(x, seat + 0.12f, p.z + 0.22f), new Vector3(0.09f, 0.09f, 0.26f), 4, 8, false);
                b.Ellipsoid(trousers, new Vector3(x, 0.25f, p.z + 0.46f), new Vector3(0.08f, 0.25f, 0.08f), 4, 8, false);
            }
            else
            {
                b.Ellipsoid(trousers, new Vector3(x, 0.42f, p.z), new Vector3(0.09f, 0.42f, 0.09f), 4, 8, false);
            }
        }

        float hip = sitting ? seat + 0.1f : 0.85f;
        b.Ellipsoid(shirt, new Vector3(p.x, hip + 0.3f, p.z), new Vector3(0.21f, 0.3f, 0.14f), 5, 10, false);
        b.Ellipsoid(skin, new Vector3(p.x, hip + 0.72f, p.z), new Vector3(0.14f, 0.16f, 0.14f), 5, 10, false);
        b.Ellipsoid(hair, new Vector3(p.x, hip + 0.82f, p.z - 0.02f), new Vector3(0.15f, 0.1f, 0.15f), 4, 8, false);
        for (int side = -1; side <= 1; side += 2)
        {
            b.Ellipsoid(shirt, new Vector3(p.x + side * 0.27f, hip + 0.3f, p.z), new Vector3(0.065f, 0.26f, 0.065f), 4, 8, false);
        }
        return b.Build(name, stage.transform, true);
    }

    private void BuildStage()
    {
        Material wall = Mat("MR_Intro_Wall", 0.92f, 0.90f, 0.85f);
        Material roof = Mat("MR_Intro_Roof", 0.15f, 0.45f, 0.85f);
        Material metal = Mat("MR_Intro_Metal", 0.35f, 0.40f, 0.50f);
        Material wood = Mat("MR_Intro_Bench", 0.65f, 0.42f, 0.25f);
        Material floor = Mat("MR_Intro_Floor", 0.62f, 0.62f, 0.60f);
        var shelter = new MashhadMeshBatch();
        shelter.Box(floor, new Vector3(-6.9f, 0.04f, -16f), new Vector3(5.6f, 0.08f, 8.4f));
        shelter.Box(wall, new Vector3(-9.5f, 1.35f, -16f), new Vector3(0.12f, 2.7f, 8f));
        shelter.Box(wall, new Vector3(-6.9f, 1.35f, -20f), new Vector3(5.4f, 2.7f, 0.12f));
        shelter.Box(roof, new Vector3(-6.9f, 2.75f, -16f), new Vector3(5.8f, 0.14f, 8.4f));
        shelter.Box(metal, new Vector3(-4.2f, 1.35f, -20f), new Vector3(0.12f, 2.7f, 0.12f));
        shelter.Box(metal, new Vector3(-4.2f, 1.35f, -12f), new Vector3(0.12f, 2.7f, 0.12f));
        shelter.Box(wood, new Vector3(-7.4f, 0.4f, -19.3f), new Vector3(2.6f, 0.08f, 0.6f));
        shelter.Box(wood, new Vector3(-7.4f, 0.75f, -19.62f), new Vector3(2.6f, 0.5f, 0.06f));
        shelter.Build("MR_Intro_Shelter", stage.transform, true);

        persons.Clear();
        persons.Add(BuildPerson("MR_Intro_Passenger_A", new Vector3(-6.2f, 0f, -13.6f), false,
            Mat("MR_Intro_ShirtA", 0.95f, 0.55f, 0.15f), Mat("MR_Intro_TrousersA", 0.2f, 0.22f, 0.3f), Mat("MR_Intro_HairA", 0.12f, 0.1f, 0.09f)));
        persons.Add(BuildPerson("MR_Intro_Passenger_B", new Vector3(-7.6f, 0f, -19.3f), true,
            Mat("MR_Intro_ShirtB", 0.82f, 0.25f, 0.45f), Mat("MR_Intro_TrousersB", 0.28f, 0.28f, 0.32f), Mat("MR_Intro_HairB", 0.3f, 0.18f, 0.1f)));

        Material white = Mat("MR_Intro_AdWhite", 0.98f, 0.98f, 0.96f);
        Material green = Mat("MR_Intro_AdGreen", 0.12f, 0.62f, 0.38f);
        Material orange = Mat("MR_Intro_AdOrange", 0.98f, 0.50f, 0.12f);
        Material blue = Mat("MR_Intro_AdBlue", 0.15f, 0.40f, 0.85f);
        Material dark = Mat("MR_Intro_AdDark", 0.12f, 0.15f, 0.22f);

        const float x = -9.40f;
        AddPiece("AdBase", 0.3f, b => b.Box(white, new Vector3(x, 1.5f, -15.3f), new Vector3(0.03f, 1.7f, 2.6f)));
        AddPiece("AdDisc", 0.9f, b => b.Ellipsoid(green, new Vector3(x + 0.02f, 1.85f, -15.8f), new Vector3(0.03f, 0.4f, 0.4f), 5, 12, false));
        AddPiece("AdBarA", 1.5f, b => b.Box(orange, new Vector3(x + 0.02f, 1.9f, -14.7f), new Vector3(0.03f, 0.22f, 1f)));
        AddPiece("AdBarB", 1.9f, b => b.Box(blue, new Vector3(x + 0.02f, 1.5f, -14.7f), new Vector3(0.03f, 0.22f, 1f)));
        AddPiece("AdBarC", 2.3f, b => b.Box(green, new Vector3(x + 0.02f, 1.1f, -14.7f), new Vector3(0.03f, 0.22f, 1f)));
        AddPiece("AdQr", 2.9f, b =>
        {
            string[] rows = { "11101", "10111", "11010", "01111", "10101" };
            for (int r = 0; r < rows.Length; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != '1') continue;
                    b.Box(dark, new Vector3(x + 0.02f, 0.82f + r * 0.12f, -16.1f + c * 0.12f), new Vector3(0.03f, 0.1f, 0.1f));
                }
            }
        });
    }

    private MashhadHeroCharacter SpawnActor(string name, bool isAgent, out GameObject go)
    {
        go = new GameObject(name);
        go.transform.SetParent(stage.transform, false);
        MashhadHeroCharacter actor = go.AddComponent<MashhadHeroCharacter>();
        actor.isAgent = isAgent;
        actor.introMode = true;
        return actor;
    }

    private void Begin(RunnerGame g)
    {
        game = g;
        gameId = g.GetInstanceID();
        Active = true;
        skipRequested = false;
        startTime = Time.unscaledTime;
        previousScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        cam = Camera.main;

        stage = new GameObject("MR_Intro_Stage");
        pieces.Clear();
        BuildStage();
        heroActor = SpawnActor("MR_Intro_Hero", false, out heroObject);
        agentActor = SpawnActor("MR_Intro_Agent", true, out agentObject);
        heroObject.transform.position = Path[0];
        agentObject.SetActive(false);
        heroYaw = SprayYaw;
        agentYaw = 0f;
        agentPos = AgentStart;
        camPos = CamA;
        camLook = LookA;
        nextHide = 0f;
    }

    private void HideRealActors()
    {
        if (Time.unscaledTime < nextHide) return;
        nextHide = Time.unscaledTime + 0.1f;
        Transform[] roots =
        {
            PlayerField != null ? PlayerField.GetValue(game) as Transform : null,
            AgentField != null ? AgentField.GetValue(game) as Transform : null
        };
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] == null) continue;
            Renderer[] renderers = roots[i].GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < renderers.Length; j++)
            {
                if (renderers[j] == null || !renderers[j].enabled) continue;
                renderers[j].enabled = false;
                hidden.Add(renderers[j]);
            }
        }
    }

    private void Finish()
    {
        for (int i = 0; i < hidden.Count; i++)
        {
            if (hidden[i] != null) hidden[i].enabled = true;
        }
        hidden.Clear();

        if (game != null)
        {
            if (LaneField != null) LaneField.SetValue(game, 0);
            for (int i = 0; i < ResetFloats.Length; i++)
            {
                FieldInfo f = typeof(RunnerGame).GetField(ResetFloats[i], Flags);
                if (f != null) f.SetValue(game, 0f);
            }
            for (int i = 0; i < ResetBools.Length; i++)
            {
                FieldInfo f = typeof(RunnerGame).GetField(ResetBools[i], Flags);
                if (f != null) f.SetValue(game, false);
            }
        }

        if (stage != null) Destroy(stage);
        pieces.Clear();
        persons.Clear();
        Active = false;
        Time.timeScale = previousScale;
    }

    private void Update()
    {
        if (!Active)
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.2f;
            RunnerGame g = FindObjectOfType<RunnerGame>();
            if (g != null && g.GetInstanceID() != gameId && Time.timeScale > 0f) Begin(g);
            return;
        }

        if (game == null)
        {
            Finish();
            return;
        }

        float t = Time.unscaledTime - startTime;
        float dt = Time.unscaledDeltaTime;
        if (t > SkipAfter && (skipRequested || Input.anyKeyDown || Input.GetMouseButtonDown(0)))
        {
            Finish();
            return;
        }

        HideRealActors();
        for (int i = 0; i < pieces.Count; i++)
        {
            if (pieces[i].go != null && !pieces[i].go.activeSelf && t >= pieces[i].time) pieces[i].go.SetActive(true);
        }
        for (int i = 0; i < persons.Count; i++)
        {
            if (persons[i] != null) persons[i].transform.position = new Vector3(0f, 0.015f * Mathf.Abs(Mathf.Sin(t * 1.8f + i * 1.7f)), 0f);
        }

        if (t < RunStart) PlayScene(t, dt);
        else PlayRun(t, dt);
    }

    private static float YawTo(Vector3 from, Vector3 to)
    {
        return Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
    }

    private void PlayScene(float t, float dt)
    {
        Vector3 heroPos = Path[0];
        if (t < SprayEnd)
        {
            heroYaw = SprayYaw;
            heroActor.introAction = 1;
            caption = "FRESH AD, FRESH SPRAY...";
        }
        else
        {
            heroYaw = Mathf.MoveTowardsAngle(heroYaw, YawTo(heroPos, AgentStop), 360f * dt);
            heroActor.introAction = 2;
            caption = "HEY! YOU THERE!";
        }
        heroObject.transform.SetPositionAndRotation(heroPos, Quaternion.Euler(0f, heroYaw, 0f));

        if (t >= AgentEnterTime)
        {
            if (!agentObject.activeSelf) agentObject.SetActive(true);
            float k = Mathf.Clamp01((t - AgentEnterTime) / AgentWalkTime);
            agentPos = Vector3.Lerp(AgentStart, AgentStop, k);
            if (k < 1f)
            {
                agentYaw = YawTo(AgentStart, AgentStop);
                agentActor.introAction = 0;
            }
            else
            {
                agentYaw = Mathf.MoveTowardsAngle(agentYaw, YawTo(agentPos, heroPos), 360f * dt);
                agentActor.introAction = 3;
            }
            agentObject.transform.SetPositionAndRotation(agentPos, Quaternion.Euler(0f, agentYaw, 0f));
        }

        float c = Mathf.Clamp01(t / RunStart);
        camPos = Vector3.Lerp(CamA, CamB, c);
        camLook = Vector3.Lerp(LookA, LookB, c);
    }

    private void PlayRun(float t, float dt)
    {
        float s = Mathf.Min((t - RunStart) * RunSpeed, PathLength);
        Vector3 direction;
        Vector3 heroPos = PointAt(s, out direction);
        heroYaw = Mathf.MoveTowardsAngle(heroYaw, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, 720f * dt);
        heroActor.introAction = 0;
        heroObject.transform.SetPositionAndRotation(heroPos, Quaternion.Euler(0f, heroYaw, 0f));
        caption = "RUN!!!";

        Vector3 toHero = heroPos - agentPos;
        toHero.y = 0f;
        float dist = toHero.magnitude;
        if (dist > AgentGap)
        {
            agentPos += toHero / dist * Mathf.Min(AgentChaseSpeed * dt, dist - AgentGap);
        }
        if (dist > 0.01f) agentYaw = Mathf.MoveTowardsAngle(agentYaw, YawTo(agentPos, heroPos), 720f * dt);
        agentActor.introAction = 0;
        agentObject.transform.SetPositionAndRotation(agentPos, Quaternion.Euler(0f, agentYaw, 0f));

        float k = Mathf.SmoothStep(0f, 1f, s / PathLength);
        Vector3 gameCam = new Vector3(heroPos.x * 0.4f, 3.8f, heroPos.z - 5.8f);
        Vector3 gameLook = new Vector3(heroPos.x, 1.1f, heroPos.z + 9f);
        camPos = Vector3.Lerp(CamB, gameCam, k);
        camLook = Vector3.Lerp(LookB, gameLook, k);

        if (s >= PathLength) Finish();
    }

    private void LateUpdate()
    {
        if (!Active || cam == null) return;
        cam.transform.position = camPos;
        cam.transform.LookAt(camLook);
    }

    private void OnGUI()
    {
        if (!Active) return;
        GUI.depth = -2000;
        if (GUI.Button(new Rect(0f, 0f, Screen.width, Screen.height), GUIContent.none, GUIStyle.none)) skipRequested = true;
        if (Event.current.type != EventType.Repaint) return;

        if (captionStyle == null)
        {
            captionStyle = new GUIStyle(GUI.skin.label);
            captionStyle.fontSize = 54;
            captionStyle.fontStyle = FontStyle.Bold;
            captionStyle.alignment = TextAnchor.MiddleCenter;
            captionStyle.normal.textColor = Color.white;
            hintStyle = new GUIStyle(captionStyle);
            hintStyle.fontSize = 28;
            hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
        }

        float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1080f, Screen.height / 1920f), 0.75f, 1.35f);
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
        float w = Screen.width / scale;
        float h = Screen.height / scale;
        Color previous = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0f, 0f, w, 300f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, 1760f, w, Mathf.Max(0f, h - 1760f)), Texture2D.whiteTexture);
        GUI.color = previous;
        GUI.Label(new Rect(0f, 110f, w, 100f), caption, captionStyle);
        GUI.Label(new Rect(0f, 1790f, w, 60f), "TAP TO SKIP", hintStyle);
        GUI.matrix = old;
    }
}
