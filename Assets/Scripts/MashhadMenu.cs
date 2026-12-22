using System.Reflection;
using UnityEngine;

/// <summary>
/// Start menu. When the opening scene (MashhadIntro) begins, its clock is held at zero so the scene stays frozen at
/// its first moment, before the ad is sprayed. A panel lets the player pick one of the playable characters (the
/// hero in the station changes at once) and press PLAY. Then the opening scene plays from the start with the chosen
/// character and the run begins. MashhadIntro is not edited: its private clock is held by reflection.
/// Keys: left/right or A/D to choose, Enter or Space to play.
/// </summary>
[DefaultExecutionOrder(1200)]
public sealed class MashhadMenu : MonoBehaviour
{
    public static bool Active { get; private set; }

    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo StartTimeField = typeof(MashhadIntro).GetField("startTime", Flags);
    private static readonly FieldInfo SkipField = typeof(MashhadIntro).GetField("skipRequested", Flags);
    private static readonly FieldInfo HeroActorField = typeof(MashhadIntro).GetField("heroActor", Flags);
    private static readonly FieldInfo AgentActorField = typeof(MashhadIntro).GetField("agentActor", Flags);

    private MashhadIntro intro;
    private bool wasIntro;
    private int frames;
    private bool frozen;
    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle labelStyle;
    private GUIStyle nameStyle;
    private GUIStyle letterStyle;
    private GUIStyle buttonStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadMenu>() != null) return;
        var host = new GameObject("MR_Menu");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadMenu>();
    }

    private void Update()
    {
        bool introActive = MashhadIntro.Active;
        if (introActive && !wasIntro)
        {
            Active = true;
            frames = 0;
            frozen = false;
            intro = FindObjectOfType<MashhadIntro>();
        }
        wasIntro = introActive;

        if (!Active) return;
        if (!introActive || intro == null)
        {
            Release(false);
            return;
        }

        if (Time.timeScale > 0f) Time.timeScale = 0f;
        HoldIntro();

        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Step(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Step(1);
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) Play();
    }

    private void HoldIntro()
    {
        if (StartTimeField != null) StartTimeField.SetValue(intro, Time.unscaledTime);
        if (SkipField != null) SkipField.SetValue(intro, false);

        frames++;
        if (!frozen && frames > 4)
        {
            frozen = true;
            SetActors(false);
        }
    }

    private void SetActors(bool enable)
    {
        if (intro == null) return;
        var hero = HeroActorField != null ? HeroActorField.GetValue(intro) as Behaviour : null;
        var agent = AgentActorField != null ? AgentActorField.GetValue(intro) as Behaviour : null;
        if (hero != null) hero.enabled = enable;
        if (agent != null) agent.enabled = enable;
    }

    private void Release(bool restartClock)
    {
        if (frozen) SetActors(true);
        frozen = false;
        if (restartClock && intro != null && StartTimeField != null) StartTimeField.SetValue(intro, Time.unscaledTime);
        Active = false;
    }

    private void Play()
    {
        Release(true);
    }

    private static void Step(int direction)
    {
        int count = MashhadCharacters.All.Length;
        MashhadCharacters.Select((MashhadCharacters.Selected + direction + count) % count);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        titleStyle.normal.textColor = Color.white;
        subtitleStyle = new GUIStyle(titleStyle);
        subtitleStyle.normal.textColor = new Color(0.98f, 0.78f, 0.25f);
        labelStyle = new GUIStyle(titleStyle) { fontStyle = FontStyle.Normal };
        labelStyle.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
        nameStyle = new GUIStyle(titleStyle);
        letterStyle = new GUIStyle(titleStyle);
        buttonStyle = new GUIStyle(titleStyle);
    }

    private static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private static void Text(Rect rect, string text, GUIStyle style, int size, Color color)
    {
        style.fontSize = Mathf.Max(8, size);
        Color previous = style.normal.textColor;
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
        style.normal.textColor = previous;
    }

    private void OnGUI()
    {
        if (!Active) return;
        GUI.depth = -3000;

        float w = Screen.width;
        float h = Screen.height;
        float s = Mathf.Clamp(Mathf.Min(w / 1080f, h / 1920f), 0.75f, 1.35f);
        float u = Mathf.Clamp(Mathf.Min(w / 1000f, h / 1150f), 0.5f, 1.5f);

        float barHeight = 300f * s;
        float panelHeight = 430f * u;
        float panelTop = h - panelHeight;
        int count = MashhadCharacters.All.Length;
        float cardW = 210f * u;
        float cardH = 250f * u;
        float gap = 22f * u;
        float rowWidth = count * cardW + (count - 1) * gap;
        float rowX = (w - rowWidth) * 0.5f;
        float rowY = panelTop + 62f * u;

        float playW = 380f * u;
        float turnW = 150f * u;
        float buttonGap = 16f * u;
        float groupX = (w - (playW + buttonGap + turnW)) * 0.5f;
        float buttonY = rowY + cardH + 18f * u;
        Rect play = new Rect(groupX, buttonY, playW, 80f * u);
        Rect turn = new Rect(groupX + playW + buttonGap, buttonY, turnW, 80f * u);

        // Controls first, so they get the clicks before the blocker behind them.
        for (int i = 0; i < count; i++)
        {
            var card = new Rect(rowX + i * (cardW + gap), rowY, cardW, cardH);
            if (GUI.Button(card, GUIContent.none, GUIStyle.none)) MashhadCharacters.Select(i);
        }
        if (GUI.Button(turn, GUIContent.none, GUIStyle.none)) MashhadCharacters.Turn(MashhadCharacters.Selected);
        if (GUI.Button(play, GUIContent.none, GUIStyle.none))
        {
            Play();
            return;
        }
        GUI.Button(new Rect(0f, 0f, w, h), GUIContent.none, GUIStyle.none);

        if (Event.current.type != EventType.Repaint) return;
        EnsureStyles();

        Fill(new Rect(0f, 0f, w, barHeight), Color.black);
        Text(new Rect(0f, barHeight * 0.14f, w, 90f * s), "MASHHAD RUNNER", titleStyle, Mathf.RoundToInt(64f * s), Color.white);
        Text(new Rect(0f, barHeight * 0.58f, w, 50f * s), "CHOOSE YOUR RUNNER", subtitleStyle, Mathf.RoundToInt(32f * s), new Color(0.98f, 0.78f, 0.25f));

        Fill(new Rect(0f, panelTop, w, panelHeight), new Color(0.04f, 0.05f, 0.08f, 0.96f));
        Fill(new Rect(0f, panelTop, w, 3f * u), new Color(0.98f, 0.78f, 0.25f));
        Text(new Rect(0f, panelTop + 14f * u, w, 40f * u), "TAP A RUNNER, THEN PRESS PLAY", labelStyle, Mathf.RoundToInt(24f * u), new Color(1f, 1f, 1f, 0.75f));

        for (int i = 0; i < count; i++)
        {
            MashhadCharacters.Def def = MashhadCharacters.All[i];
            bool chosen = i == MashhadCharacters.Selected;
            bool available = MashhadCharacters.IsAvailable(i);
            var card = new Rect(rowX + i * (cardW + gap), rowY, cardW, cardH);

            if (chosen) Fill(new Rect(card.x - 6f * u, card.y - 6f * u, card.width + 12f * u, card.height + 12f * u), new Color(0.98f, 0.78f, 0.25f));
            Fill(card, chosen ? new Color(0.22f, 0.26f, 0.34f) : new Color(0.13f, 0.15f, 0.21f));

            float disc = 130f * u;
            var discRect = new Rect(card.x + (card.width - disc) * 0.5f, card.y + 22f * u, disc, disc);
            Fill(discRect, available ? def.accent : new Color(0.35f, 0.35f, 0.38f));
            Text(discRect, def.name.Substring(0, 1), letterStyle, Mathf.RoundToInt(78f * u), Color.white);

            Text(new Rect(card.x, card.y + 164f * u, card.width, 40f * u), def.name, nameStyle, Mathf.RoundToInt(28f * u), Color.white);
            string status = !available ? "FILES MISSING" : (chosen ? "SELECTED" : "");
            Color statusColor = available ? new Color(0.98f, 0.78f, 0.25f) : new Color(1f, 0.45f, 0.40f);
            Text(new Rect(card.x, card.y + 204f * u, card.width, 32f * u), status, labelStyle, Mathf.RoundToInt(20f * u), statusColor);
        }

        Fill(play, new Color(0.16f, 0.64f, 0.40f));
        Text(play, "PLAY", buttonStyle, Mathf.RoundToInt(44f * u), Color.white);
        Fill(turn, new Color(0.25f, 0.30f, 0.42f));
        Text(turn, "TURN", buttonStyle, Mathf.RoundToInt(28f * u), Color.white);
    }
}
