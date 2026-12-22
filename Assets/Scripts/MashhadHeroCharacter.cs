using System.Reflection;
using UnityEngine;

/// <summary>
/// Replaces the blocky Kenney character with a rounded cartoon hero (green hoodie, jeans, white sneakers) and a
/// suit-wearing variant for the pursuing agent. The parts are small meshes that share the vertex colour material and
/// are animated by code. With introMode the actor is used by the opening scene (unscaled time, scripted actions:
/// 0 run, 1 spray, 2 startled, 3 whistle).
///
/// Runner feel for the player (a Subway-Surfers style response) without editing RunnerGame:
///  - Jump: RunnerGame's own jump is damped by its position lerp, so the jump is integrated here with a snappy rise
///    (gravity 24), a faster fall (gravity 40), apex about 2.2 m, a fast-fall when sliding in the air, squash and
///    stretch, and a camera dip on landing (LandImpulse).
///  - Lane change: the x position follows the chosen lane with a critically damped spring, and the body turns and
///    leans into the move.
///  - Hit: a short stumble forward together with the game's blink.
/// The agent lies face down while MashhadAgentChase.Stunned is true and is drawn MashhadAgentChase.VisualOffset closer.
/// </summary>
public sealed class MashhadHeroCharacter : MonoBehaviour
{
    /// <summary>Set to 1 when the player lands; the camera rig uses it for a small dip and decays it.</summary>
    public static float LandImpulse;

    public bool isAgent;
    public bool introMode;
    public int introAction;

    private const float JumpSpeed = 10.4f;
    private const float UpGravity = 24f;
    private const float DownGravity = 40f;
    private const float FastFall = -22f;
    private const float LandDuration = 0.2f;
    private const float BaseScale = 0.9f;
    private const float LaneWidth = 2.2f;

    private static readonly float AirDuration = JumpSpeed / UpGravity + Mathf.Sqrt(2f * (JumpSpeed * JumpSpeed / (2f * UpGravity)) / DownGravity);

    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo VerticalVelocityField = typeof(RunnerGame).GetField("verticalVelocity", Flags);
    private static readonly FieldInfo SlideTimerField = typeof(RunnerGame).GetField("slideTimer", Flags);
    private static readonly FieldInfo GameOverField = typeof(RunnerGame).GetField("gameOver", Flags);
    private static readonly FieldInfo InvulnerableField = typeof(RunnerGame).GetField("invulnerableTimer", Flags);
    private static readonly FieldInfo SpeedField = typeof(RunnerGame).GetField("currentSpeed", Flags);
    private static readonly FieldInfo LaneField = typeof(RunnerGame).GetField("lane", Flags);

    private struct Pose
    {
        public float tl, tr, kl, kr, sl, sr, el, er, lean, pitch, bob, stretch;
    }

    private static Pose Blend(Pose a, Pose b, float t)
    {
        Pose p;
        p.tl = Mathf.Lerp(a.tl, b.tl, t);
        p.tr = Mathf.Lerp(a.tr, b.tr, t);
        p.kl = Mathf.Lerp(a.kl, b.kl, t);
        p.kr = Mathf.Lerp(a.kr, b.kr, t);
        p.sl = Mathf.Lerp(a.sl, b.sl, t);
        p.sr = Mathf.Lerp(a.sr, b.sr, t);
        p.el = Mathf.Lerp(a.el, b.el, t);
        p.er = Mathf.Lerp(a.er, b.er, t);
        p.lean = Mathf.Lerp(a.lean, b.lean, t);
        p.pitch = Mathf.Lerp(a.pitch, b.pitch, t);
        p.bob = Mathf.Lerp(a.bob, b.bob, t);
        p.stretch = Mathf.Lerp(a.stretch, b.stretch, t);
        return p;
    }

    private static Pose IntroPose(int action, float t)
    {
        Pose p;
        p.tl = 0f;
        p.tr = 0f;
        p.kl = 0f;
        p.kr = 0f;
        p.sl = 8f;
        p.sr = 8f;
        p.el = -15f;
        p.er = -15f;
        p.lean = 4f;
        p.pitch = 0f;
        p.bob = 0f;
        p.stretch = 1f;
        float sway = Mathf.Sin(t * 5f);
        if (action == 1)
        {
            p.sr = -95f + sway * 14f;
            p.er = -12f;
            p.sl = 20f;
            p.el = -50f;
            p.lean = 10f;
            p.bob = Mathf.Abs(Mathf.Sin(t * 10f)) * 0.01f;
        }
        else if (action == 2)
        {
            p.sl = -150f;
            p.sr = -150f;
            p.el = -20f;
            p.er = -20f;
            p.tl = -25f;
            p.tr = -10f;
            p.kl = 30f;
            p.kr = 20f;
            p.lean = -8f;
            p.bob = 0.18f * Mathf.Abs(Mathf.Sin(t * 7f));
        }
        else
        {
            p.sr = -95f;
            p.er = -5f;
            p.sl = -105f;
            p.el = -125f;
            p.lean = 6f;
            p.bob = Mathf.Abs(sway) * 0.02f;
        }
        return p;
    }

    private RunnerGame game;
    private Transform body;
    private Transform torso;
    private Transform neck;
    private Transform thighL;
    private Transform thighR;
    private Transform kneeL;
    private Transform kneeR;
    private Transform shoulderL;
    private Transform shoulderR;
    private Transform elbowL;
    private Transform elbowR;
    private bool built;
    private bool wasAirborne;
    private bool jumping;
    private bool lateralInit;
    private float lateralX;
    private float lateralVelocity;
    private float jumpHeight;
    private float jumpVelocity;
    private float jumpTime;
    private float airTime;
    private float landTimer;
    private float airBlend;
    private float slideBlend;
    private float overBlend;
    private float phase;
    private float lastX;
    private float yaw;
    private float rollSmooth;
    private float stumble;
    private float lastInvulnerable;
    private float agentShift;

    private void Start()
    {
        try
        {
            BuildHero();
            built = true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("MashhadHeroCharacter could not build the hero: " + e.Message);
            if (body != null) Destroy(body.gameObject);
            built = false;
        }

        if (built)
        {
            CharacterAnimator anim = GetComponentInChildren<CharacterAnimator>(true);
            if (anim != null) anim.gameObject.SetActive(false);
        }
        lastX = transform.position.x;
    }

    private float ReadFloat(FieldInfo field, float fallback)
    {
        if (field == null) return fallback;
        if (game == null) game = FindObjectOfType<RunnerGame>();
        if (game == null) return fallback;
        return (float)field.GetValue(game);
    }

    private bool ReadBool(FieldInfo field)
    {
        if (field == null) return false;
        if (game == null) game = FindObjectOfType<RunnerGame>();
        if (game == null) return false;
        return (bool)field.GetValue(game);
    }

    private void SimulateLateral(float dt)
    {
        if (LaneField == null) return;
        if (game == null) game = FindObjectOfType<RunnerGame>();
        if (game == null) return;
        Vector3 p = transform.position;
        if (!lateralInit)
        {
            lateralInit = true;
            lateralX = p.x;
            lateralVelocity = 0f;
        }
        float target = (int)LaneField.GetValue(game) * LaneWidth;
        lateralX = Mathf.SmoothDamp(lateralX, target, ref lateralVelocity, 0.075f, 40f, dt);
        transform.position = new Vector3(lateralX, p.y, p.z);
    }

    private void SimulateJump(float dt)
    {
        if (VerticalVelocityField == null) return;
        Vector3 p = transform.position;
        if (!jumping)
        {
            if (p.y <= 0.01f) return;
            jumping = true;
            jumpHeight = p.y;
            jumpVelocity = JumpSpeed;
            jumpTime = 0f;
        }

        if (game == null) game = FindObjectOfType<RunnerGame>();
        jumpTime += dt;
        jumpVelocity -= (jumpVelocity > 0f ? UpGravity : DownGravity) * dt;
        if (game != null)
        {
            float original = (float)VerticalVelocityField.GetValue(game);
            if (original <= -13.9f) jumpVelocity = Mathf.Min(jumpVelocity, FastFall);
        }

        jumpHeight += jumpVelocity * dt;
        if (jumpHeight <= 0f && jumpTime > 0.05f)
        {
            jumpHeight = 0f;
            jumping = false;
            if (game != null) VerticalVelocityField.SetValue(game, 0f);
        }
        transform.position = new Vector3(p.x, jumpHeight, p.z);
    }

    private void LateUpdate()
    {
        float dt = introMode ? Time.unscaledDeltaTime : Time.deltaTime;
        if (!built || dt <= 0f) return;

        bool controlled = !isAgent && !introMode;
        bool over = !introMode && (isAgent ? MashhadAgentChase.Stunned : ReadBool(GameOverField));
        float runScale = introMode ? 1f : Mathf.Clamp(ReadFloat(SpeedField, 11f) / 11f, 0.8f, 1.8f);

        if (controlled)
        {
            SimulateLateral(dt);
            SimulateJump(dt);
        }
        bool airborne = controlled && transform.position.y > 0.08f;
        if (airborne && !wasAirborne) airTime = 0f;
        if (airborne) airTime += dt;
        if (!airborne && wasAirborne)
        {
            landTimer = LandDuration;
            if (controlled) LandImpulse = 1f;
        }
        if (landTimer > 0f) landTimer -= dt;
        wasAirborne = airborne;

        float invulnerable = controlled ? ReadFloat(InvulnerableField, 0f) : 0f;
        if (invulnerable > lastInvulnerable + 0.5f) stumble = 0.5f;
        lastInvulnerable = invulnerable;
        if (stumble > 0f) stumble -= dt;

        bool sliding = controlled && !airborne && !over && ReadFloat(SlideTimerField, 0f) > 0f;
        airBlend = Mathf.MoveTowards(airBlend, airborne ? 1f : 0f, dt / 0.08f);
        slideBlend = Mathf.MoveTowards(slideBlend, sliding ? 1f : 0f, dt / (sliding ? 0.08f : 0.16f));
        overBlend = Mathf.MoveTowards(overBlend, over ? 1f : 0f, dt / 0.25f);

        if (controlled)
        {
            bool hidden = invulnerable > 0f && Mathf.FloorToInt(Time.time * 14f) % 2 != 0 && !over;
            if (body.gameObject.activeSelf == hidden) body.gameObject.SetActive(!hidden);
        }

        if (!over) phase += dt * 9.5f * runScale * (airborne ? 0.2f : 1f);

        Pose run;
        float s = Mathf.Sin(phase);
        run.tl = -s * 55f;
        run.tr = s * 55f;
        run.kl = Mathf.Max(0f, Mathf.Sin(phase + 1f)) * 70f;
        run.kr = Mathf.Max(0f, Mathf.Sin(phase + 1f + Mathf.PI)) * 70f;
        run.sl = s * 50f;
        run.sr = -s * 50f;
        run.el = -75f;
        run.er = -75f;
        run.lean = 10f;
        run.pitch = 0f;
        run.bob = Mathf.Abs(Mathf.Sin(phase)) * 0.06f;
        run.stretch = 1f;

        float p = Mathf.Clamp01(airTime / AirDuration);
        float arc = Mathf.Clamp01(transform.position.y / 2.2f);
        float tuck = Mathf.Sin(Mathf.Clamp01(p / 0.9f) * Mathf.PI);
        float launch = 1f - Mathf.SmoothStep(0f, 1f, p / 0.25f);
        Pose jump;
        jump.tl = -80f * tuck;
        jump.tr = -40f * tuck;
        jump.kl = 95f * tuck;
        jump.kr = 60f * tuck;
        jump.sl = -150f * Mathf.Sin(Mathf.Clamp01(p / 0.8f) * Mathf.PI);
        jump.sr = jump.sl;
        jump.el = -20f;
        jump.er = -20f;
        jump.lean = 12f + arc * 14f;
        jump.pitch = arc * 10f;
        jump.bob = 0f;
        jump.stretch = 1f + 0.08f * launch - 0.07f * arc;

        Pose slide;
        slide.tl = -60f;
        slide.tr = -60f;
        slide.kl = 25f;
        slide.kr = 25f;
        slide.sl = 150f;
        slide.sr = 150f;
        slide.el = 0f;
        slide.er = 0f;
        slide.lean = 0f;
        slide.pitch = -72f;
        slide.bob = 0f;
        slide.stretch = 0.96f;

        Pose fall;
        fall.tl = -20f;
        fall.tr = 10f;
        fall.kl = 10f;
        fall.kr = 20f;
        fall.sl = -110f;
        fall.sr = -110f;
        fall.el = -10f;
        fall.er = -10f;
        fall.lean = 0f;
        fall.pitch = 70f;
        fall.bob = 0f;
        fall.stretch = 1f;

        Pose pose = Blend(run, jump, airBlend);
        pose = Blend(pose, slide, slideBlend);
        pose = Blend(pose, fall, overBlend);

        if (landTimer > 0f)
        {
            float l = Mathf.Sin(landTimer / LandDuration * Mathf.PI);
            pose.pitch += 8f * l;
            pose.stretch -= 0.16f * l;
            pose.tl -= 20f * l;
            pose.tr -= 20f * l;
            pose.kl += 40f * l;
            pose.kr += 40f * l;
        }

        if (stumble > 0f)
        {
            float st = Mathf.Sin(Mathf.Clamp01(stumble / 0.5f) * Mathf.PI);
            pose.pitch += 26f * st;
            pose.tl -= 35f * st;
            pose.tr += 20f * st;
            pose.sl -= 55f * st;
            pose.sr -= 55f * st;
            pose.stretch -= 0.05f * st;
        }

        if (introMode && introAction != 0) pose = IntroPose(introAction, Time.unscaledTime);

        float vx = (transform.position.x - lastX) / dt;
        lastX = transform.position.x;
        yaw = introMode ? 0f : Mathf.Lerp(yaw, Mathf.Clamp(vx * 2f, -25f, 25f), Mathf.Clamp01(dt * 14f));
        rollSmooth = introMode ? 0f : Mathf.Lerp(rollSmooth, Mathf.Clamp(-vx * 0.9f, -16f, 16f), Mathf.Clamp01(dt * 14f));
        float twist = s * 6f * (1f - airBlend) * (1f - slideBlend);
        float targetShift = (isAgent && !introMode) ? MashhadAgentChase.VisualOffset : 0f;
        agentShift = Mathf.MoveTowards(agentShift, targetShift, 6f * dt);

        float stretchXZ = 1f / Mathf.Sqrt(Mathf.Max(0.5f, pose.stretch));
        body.localRotation = Quaternion.Euler(pose.pitch, yaw, rollSmooth);
        body.localPosition = new Vector3(0f, pose.bob + 0.12f * slideBlend, 0.85f * slideBlend + agentShift);
        body.localScale = new Vector3(BaseScale * stretchXZ, BaseScale * pose.stretch, BaseScale * stretchXZ);

        torso.localRotation = Quaternion.Euler(pose.lean, twist, 0f);
        neck.localRotation = Quaternion.Euler(-pose.lean * 0.6f, -twist, 0f);
        thighL.localRotation = Quaternion.Euler(pose.tl, 0f, 0f);
        thighR.localRotation = Quaternion.Euler(pose.tr, 0f, 0f);
        kneeL.localRotation = Quaternion.Euler(pose.kl, 0f, 0f);
        kneeR.localRotation = Quaternion.Euler(pose.kr, 0f, 0f);
        shoulderL.localRotation = Quaternion.Euler(pose.sl, 0f, 0f);
        shoulderR.localRotation = Quaternion.Euler(pose.sr, 0f, 0f);
        elbowL.localRotation = Quaternion.Euler(pose.el, 0f, 0f);
        elbowR.localRotation = Quaternion.Euler(pose.er, 0f, 0f);
    }

    private static Material Mat(string name, float r, float g, float b)
    {
        return MashhadMaterials.Get(name, new Color(r, g, b), 0.02f, 0.3f, 0f);
    }

    private static Transform Pivot(Transform parent, string name, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go.transform;
    }

    private static void Blob(Transform parent, string name, Vector3 position, Vector3 radii, Material material)
    {
        var batch = new MashhadMeshBatch();
        batch.Ellipsoid(material, Vector3.zero, radii, 5, 10, false);
        GameObject go = batch.Build(name, parent, true);
        go.transform.localPosition = position;
    }

    private void BuildHero()
    {
        string tag = isAgent ? "A" : "P";
        Material hoodie = isAgent ? Mat("MR_H_Hoodie_A", 0.14f, 0.16f, 0.26f) : Mat("MR_H_Hoodie_P", 0.16f, 0.64f, 0.40f);
        Material hoodieDark = isAgent ? Mat("MR_H_HoodieDark_A", 0.10f, 0.11f, 0.18f) : Mat("MR_H_HoodieDark_P", 0.10f, 0.50f, 0.30f);
        Material jeans = isAgent ? Mat("MR_H_Jeans_A", 0.20f, 0.20f, 0.24f) : Mat("MR_H_Jeans_P", 0.22f, 0.42f, 0.80f);
        Material hair = isAgent ? Mat("MR_H_Hair_A", 0.08f, 0.07f, 0.07f) : Mat("MR_H_Hair_P", 0.46f, 0.26f, 0.13f);
        Material skin = Mat("MR_H_Skin", 0.96f, 0.74f, 0.58f);
        Material shoe = isAgent ? Mat("MR_H_Shoe_A", 0.07f, 0.07f, 0.08f) : Mat("MR_H_Shoe_P", 0.97f, 0.97f, 0.97f);
        Material sole = Mat("MR_H_Sole", 0.85f, 0.25f, 0.22f);
        Material white = Mat("MR_H_White", 0.98f, 0.98f, 0.96f);
        Material mark = isAgent ? Mat("MR_H_Mark_A", 0.85f, 0.15f, 0.15f) : Mat("MR_H_Mark_P", 0.10f, 0.55f, 0.35f);
        Material eye = Mat("MR_H_Eye", 0.10f, 0.08f, 0.08f);

        body = Pivot(transform, "MR_Hero_" + tag, Vector3.zero);
        Transform hips = Pivot(body, "Hips", new Vector3(0f, 0.9f, 0f));
        torso = Pivot(hips, "Torso", Vector3.zero);

        Blob(torso, "Chest", new Vector3(0f, 0.34f, 0f), new Vector3(0.27f, 0.36f, 0.17f), hoodie);
        Blob(torso, "Hood", new Vector3(0f, 0.62f, -0.09f), new Vector3(0.2f, 0.1f, 0.12f), hoodieDark);
        Blob(torso, "LogoDisc", new Vector3(0f, 0.38f, -0.168f), new Vector3(0.1f, 0.1f, 0.012f), white);
        Blob(torso, "LogoMark", new Vector3(0f, 0.38f, -0.178f), new Vector3(0.065f, 0.065f, 0.012f), mark);
        if (isAgent) Blob(torso, "Tie", new Vector3(0f, 0.42f, 0.17f), new Vector3(0.04f, 0.17f, 0.012f), mark);

        neck = Pivot(torso, "Neck", new Vector3(0f, 0.6f, 0f));
        Blob(neck, "Head", new Vector3(0f, 0.24f, 0f), new Vector3(0.2f, 0.22f, 0.19f), skin);
        Blob(neck, "Hair", new Vector3(0f, 0.34f, -0.01f), new Vector3(0.21f, 0.13f, 0.2f), hair);
        Blob(neck, "Fringe", new Vector3(0f, 0.31f, 0.1f), new Vector3(0.15f, 0.07f, 0.1f), hair);
        Blob(neck, "TuftL", new Vector3(-0.08f, 0.47f, 0f), new Vector3(0.05f, 0.07f, 0.05f), hair);
        Blob(neck, "TuftR", new Vector3(0.08f, 0.47f, 0f), new Vector3(0.05f, 0.07f, 0.05f), hair);
        Blob(neck, "EarL", new Vector3(-0.2f, 0.22f, 0f), new Vector3(0.04f, 0.05f, 0.03f), skin);
        Blob(neck, "EarR", new Vector3(0.2f, 0.22f, 0f), new Vector3(0.04f, 0.05f, 0.03f), skin);
        Blob(neck, "EyeL", new Vector3(-0.075f, 0.26f, 0.17f), new Vector3(0.025f, 0.035f, 0.02f), eye);
        Blob(neck, "EyeR", new Vector3(0.075f, 0.26f, 0.17f), new Vector3(0.025f, 0.035f, 0.02f), eye);

        for (int side = -1; side <= 1; side += 2)
        {
            string n = side < 0 ? "L" : "R";
            Transform thigh = Pivot(hips, "Thigh" + n, new Vector3(side * 0.11f, 0f, 0f));
            Blob(thigh, "ThighMesh", new Vector3(0f, -0.21f, 0f), new Vector3(0.105f, 0.24f, 0.105f), jeans);
            Transform knee = Pivot(thigh, "Knee" + n, new Vector3(0f, -0.42f, 0f));
            Blob(knee, "ShinMesh", new Vector3(0f, -0.22f, 0f), new Vector3(0.09f, 0.25f, 0.09f), jeans);
            Blob(knee, "ShoeMesh", new Vector3(0f, -0.4f, 0.05f), new Vector3(0.095f, 0.075f, 0.17f), shoe);
            Blob(knee, "SoleMesh", new Vector3(0f, -0.455f, 0.05f), new Vector3(0.1f, 0.03f, 0.18f), sole);

            Transform shoulder = Pivot(torso, "Shoulder" + n, new Vector3(side * 0.3f, 0.52f, 0f));
            Blob(shoulder, "SleeveUpper", new Vector3(0f, -0.17f, 0f), new Vector3(0.085f, 0.2f, 0.085f), hoodie);
            Transform elbow = Pivot(shoulder, "Elbow" + n, new Vector3(0f, -0.36f, 0f));
            Blob(elbow, "SleeveLower", new Vector3(0f, -0.17f, 0f), new Vector3(0.075f, 0.19f, 0.075f), hoodie);
            Blob(elbow, "Hand", new Vector3(0f, -0.38f, 0f), new Vector3(0.065f, 0.065f, 0.065f), skin);

            if (side < 0)
            {
                thighL = thigh;
                kneeL = knee;
                shoulderL = shoulder;
                elbowL = elbow;
            }
            else
            {
                thighR = thigh;
                kneeR = knee;
                shoulderR = shoulder;
                elbowR = elbow;
            }
        }

        body.localScale = Vector3.one * BaseScale;
    }
}
