using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Colourful rounded HUD skin drawn on top of RunnerGame's plain IMGUI HUD without editing RunnerGame:
/// five rounded cards (coins, lives, word letters, distance, best) cover the plain text labels and show icons made
/// at runtime; the default button and box styles are replaced with rounded blue buttons and a light rounded panel;
/// the PAUSED / RUN OVER titles are redrawn larger. Only reads the game state. Visual only.
/// </summary>
public sealed class MashhadHud : MonoBehaviour
{
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo CoinsField = typeof(RunnerGame).GetField("coins", Flags);
    private static readonly FieldInfo LivesField = typeof(RunnerGame).GetField("lives", Flags);
    private static readonly FieldInfo DistanceField = typeof(RunnerGame).GetField("distance", Flags);
    private static readonly FieldInfo BestField = typeof(RunnerGame).GetField("bestDistance", Flags);
    private static readonly FieldInfo LettersField = typeof(RunnerGame).GetField("collectedLetters", Flags);
    private static readonly FieldInfo PausedField = typeof(RunnerGame).GetField("paused", Flags);
    private static readonly FieldInfo GameOverField = typeof(RunnerGame).GetField("gameOver", Flags);

    private static readonly Color PanelCover = new Color(0.94f, 0.965f, 0.995f, 1f);

    private RunnerGame game;
    private float nextCheck;
    private bool ready;
    private Texture2D buttonTex;
    private Texture2D buttonHoverTex;
    private Texture2D buttonActiveTex;
    private Texture2D panelTex;
    private Texture2D pillTex;
    private Texture2D tileOnTex;
    private Texture2D tileOffTex;
    private Texture2D coinTex;
    private Texture2D heartTex;
    private Texture2D starTex;
    private Texture2D playTex;
    private GUIStyle pillStyle;
    private GUIStyle numberStyle;
    private GUIStyle tileOnStyle;
    private GUIStyle tileOffStyle;
    private GUIStyle titleStyle;

    private int coins;
    private int lives;
    private int best;
    private float distance;
    private HashSet<int> letters;
    private bool paused;
    private bool over;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadHud>() != null) return;
        var host = new GameObject("MR_Hud");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadHud>();
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + 1f;
            game = FindObjectOfType<RunnerGame>();
        }
    }

    private static int ReadInt(FieldInfo field, object target, int fallback)
    {
        if (field == null) return fallback;
        object value = field.GetValue(target);
        return value is int ? (int)value : fallback;
    }

    private static float ReadFloat(FieldInfo field, object target, float fallback)
    {
        if (field == null) return fallback;
        object value = field.GetValue(target);
        return value is float ? (float)value : fallback;
    }

    private static bool ReadBool(FieldInfo field, object target)
    {
        if (field == null) return false;
        object value = field.GetValue(target);
        return value is bool && (bool)value;
    }

    private void ReadState()
    {
        coins = ReadInt(CoinsField, game, 0);
        lives = ReadInt(LivesField, game, 0);
        best = ReadInt(BestField, game, 0);
        distance = ReadFloat(DistanceField, game, 0f);
        paused = ReadBool(PausedField, game);
        over = ReadBool(GameOverField, game);
        letters = LettersField != null ? LettersField.GetValue(game) as HashSet<int> : null;
    }

    private static Texture2D NewTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.hideFlags = HideFlags.HideAndDontSave;
        return tex;
    }

    private static Texture2D Rounded(int size, float radius, Color top, Color bottom, Color border, float borderWidth)
    {
        Texture2D tex = NewTexture(size);
        var pixels = new Color[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f - half;
                float py = y + 0.5f - half;
                float dx = Mathf.Max(Mathf.Abs(px) - (half - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(py) - (half - radius), 0f);
                float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                float alpha = Mathf.Clamp01(0.5f - dist);
                Color fill = Color.Lerp(bottom, top, (float)y / (size - 1));
                float edge = Mathf.Clamp01(dist + borderWidth + 0.5f);
                Color c = Color.Lerp(fill, border, edge);
                c.a = alpha;
                pixels[y * size + x] = c;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static Texture2D Icon(int size, Func<float, float, Color> shade)
    {
        Texture2D tex = NewTexture(size);
        var pixels = new Color[size * size];
        const int ss = 3;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = 0f;
                float g = 0f;
                float b = 0f;
                float a = 0f;
                for (int sy = 0; sy < ss; sy++)
                {
                    for (int sx = 0; sx < ss; sx++)
                    {
                        float u = ((x + (sx + 0.5f) / ss) / size) * 2f - 1f;
                        float v = ((y + (sy + 0.5f) / ss) / size) * 2f - 1f;
                        Color c = shade(u, v);
                        r += c.r * c.a;
                        g += c.g * c.a;
                        b += c.b * c.a;
                        a += c.a;
                    }
                }
                float n = ss * ss;
                pixels[y * size + x] = a > 0.0001f ? new Color(r / a, g / a, b / a, a / n) : new Color(0f, 0f, 0f, 0f);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static Color CoinShade(float u, float v)
    {
        float r = Mathf.Sqrt(u * u + v * v);
        if (r > 1f) return new Color(0f, 0f, 0f, 0f);
        if (r > 0.84f) return new Color(0.78f, 0.52f, 0.10f, 1f);
        if (r > 0.74f) return new Color(1f, 0.92f, 0.55f, 1f);
        float cell = 0.40f;
        if (Mathf.Abs(u) < cell && Mathf.Abs(v) < cell)
        {
            int cx = Mathf.Clamp(Mathf.FloorToInt((u / cell + 1f) * 1.5f), 0, 2);
            int cy = Mathf.Clamp(Mathf.FloorToInt((v / cell + 1f) * 1.5f), 0, 2);
            bool dark = (cx == 1 && cy == 1) || (cx != 1 && cy != 1);
            if (dark) return new Color(0.75f, 0.48f, 0.06f, 1f);
        }
        return Color.Lerp(new Color(1f, 0.72f, 0.12f, 1f), new Color(1f, 0.88f, 0.34f, 1f), (v + 1f) * 0.5f);
    }

    private static Color HeartShade(float u, float v)
    {
        float x = u * 1.2f;
        float y = v * 1.15f + 0.15f;
        float a = x * x + y * y - 1f;
        float f = a * a * a - x * x * y * y * y;
        if (f > 0f) return new Color(0f, 0f, 0f, 0f);
        Color c = Color.Lerp(new Color(0.85f, 0.10f, 0.22f, 1f), new Color(1f, 0.35f, 0.42f, 1f), (v + 1f) * 0.5f);
        float hx = (u + 0.42f) / 0.22f;
        float hy = (v - 0.35f) / 0.14f;
        if (hx * hx + hy * hy < 1f) c = Color.Lerp(c, Color.white, 0.55f);
        return c;
    }

    private static Color StarShade(float u, float v)
    {
        float r = Mathf.Sqrt(u * u + v * v);
        float theta = Mathf.Atan2(v, u);
        float boundary = 0.45f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Cos(2.5f * (theta - Mathf.PI * 0.5f))), 1.4f);
        if (r > boundary) return new Color(0f, 0f, 0f, 0f);
        return Color.Lerp(new Color(1f, 0.70f, 0.10f, 1f), new Color(1f, 0.90f, 0.35f, 1f), (v + 1f) * 0.5f);
    }

    private static Color PlayShade(float u, float v)
    {
        float r = Mathf.Sqrt(u * u + v * v);
        if (r > 1f) return new Color(0f, 0f, 0f, 0f);
        if (u > -0.25f && Mathf.Abs(v) < 0.5f * (0.55f - u) / 0.8f) return Color.white;
        return Color.Lerp(new Color(0.15f, 0.62f, 0.32f, 1f), new Color(0.35f, 0.85f, 0.45f, 1f), (v + 1f) * 0.5f);
    }

    private void EnsureResources()
    {
        if (ready) return;
        ready = true;

        buttonTex = Rounded(48, 14f, new Color(0.30f, 0.62f, 1f), new Color(0.10f, 0.40f, 0.88f), new Color(0.80f, 0.92f, 1f), 3f);
        buttonHoverTex = Rounded(48, 14f, new Color(0.42f, 0.72f, 1f), new Color(0.16f, 0.48f, 0.95f), new Color(0.90f, 0.96f, 1f), 3f);
        buttonActiveTex = Rounded(48, 14f, new Color(0.10f, 0.40f, 0.88f), new Color(0.06f, 0.28f, 0.70f), new Color(0.70f, 0.85f, 1f), 3f);
        panelTex = Rounded(64, 20f, new Color(0.96f, 0.98f, 1f), new Color(0.84f, 0.91f, 0.98f), new Color(0.20f, 0.50f, 0.90f), 3f);
        pillTex = Rounded(48, 16f, new Color(0.17f, 0.27f, 0.45f), new Color(0.09f, 0.15f, 0.28f), new Color(0.55f, 0.75f, 1f), 2f);
        tileOnTex = Rounded(32, 9f, new Color(0.40f, 0.88f, 0.48f), new Color(0.14f, 0.64f, 0.30f), Color.white, 2f);
        tileOffTex = Rounded(32, 9f, new Color(0.26f, 0.34f, 0.48f), new Color(0.18f, 0.24f, 0.36f), new Color(0.42f, 0.52f, 0.68f), 2f);
        coinTex = Icon(64, CoinShade);
        heartTex = Icon(64, HeartShade);
        starTex = Icon(64, StarShade);
        playTex = Icon(64, PlayShade);
    }

    private void EnsureStyles()
    {
        if (pillStyle != null) return;

        pillStyle = new GUIStyle();
        pillStyle.normal.background = pillTex;
        pillStyle.border = new RectOffset(16, 16, 16, 16);

        numberStyle = new GUIStyle(GUI.skin.label);
        numberStyle.fontSize = 28;
        numberStyle.fontStyle = FontStyle.Bold;
        numberStyle.alignment = TextAnchor.MiddleLeft;
        numberStyle.normal.textColor = Color.white;

        tileOnStyle = new GUIStyle();
        tileOnStyle.normal.background = tileOnTex;
        tileOnStyle.border = new RectOffset(9, 9, 9, 9);
        tileOnStyle.fontSize = 24;
        tileOnStyle.fontStyle = FontStyle.Bold;
        tileOnStyle.alignment = TextAnchor.MiddleCenter;
        tileOnStyle.normal.textColor = Color.white;

        tileOffStyle = new GUIStyle(tileOnStyle);
        tileOffStyle.normal.background = tileOffTex;
        tileOffStyle.normal.textColor = new Color(0.62f, 0.70f, 0.84f);

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 56;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = new Color(0.10f, 0.25f, 0.58f);
    }

    private void ApplySkin()
    {
        GUISkin skin = GUI.skin;
        if (skin.button.normal.background == buttonTex) return;

        GUIStyle button = skin.button;
        button.normal.background = buttonTex;
        button.hover.background = buttonHoverTex;
        button.active.background = buttonActiveTex;
        button.focused.background = buttonTex;
        button.onNormal.background = buttonTex;
        button.onHover.background = buttonHoverTex;
        button.onActive.background = buttonActiveTex;
        button.onFocused.background = buttonTex;
        button.border = new RectOffset(16, 16, 16, 16);
        button.fontSize = 26;
        button.fontStyle = FontStyle.Bold;
        button.alignment = TextAnchor.MiddleCenter;
        button.wordWrap = true;
        button.normal.textColor = Color.white;
        button.hover.textColor = Color.white;
        button.active.textColor = Color.white;
        button.focused.textColor = Color.white;

        GUIStyle box = skin.box;
        box.normal.background = panelTex;
        box.border = new RectOffset(24, 24, 24, 24);
    }

    private void Pill(int index)
    {
        pillStyle.Draw(new Rect(14f, 22f + 48f * index, 270f, 40f), GUIContent.none, false, false, false, false);
    }

    private void DrawCards()
    {
        Pill(0);
        GUI.DrawTexture(new Rect(24f, 25f + 0f, 34f, 34f), coinTex);
        GUI.Label(new Rect(68f, 22f, 210f, 40f), coins.ToString(), numberStyle);

        Pill(1);
        Color previous = GUI.color;
        for (int i = 0; i < 3; i++)
        {
            GUI.color = i < lives ? Color.white : new Color(1f, 1f, 1f, 0.22f);
            GUI.DrawTexture(new Rect(24f + i * 40f, 73f, 34f, 34f), heartTex);
        }
        GUI.color = previous;
        if (lives > 3) GUI.Label(new Rect(150f, 70f, 120f, 40f), "x " + lives, numberStyle);

        Pill(2);
        string[] word = { "B", "R", "T" };
        for (int i = 0; i < 3; i++)
        {
            bool have = letters != null && letters.Contains(i);
            GUIStyle tile = have ? tileOnStyle : tileOffStyle;
            tile.Draw(new Rect(24f + i * 50f, 120f, 42f, 34f), new GUIContent(word[i]), false, false, false, false);
        }

        Pill(3);
        GUI.DrawTexture(new Rect(24f, 169f, 34f, 34f), playTex);
        GUI.Label(new Rect(68f, 166f, 210f, 40f), Mathf.FloorToInt(distance) + " m", numberStyle);

        Pill(4);
        GUI.DrawTexture(new Rect(24f, 217f, 34f, 34f), starTex);
        GUI.Label(new Rect(68f, 214f, 210f, 40f), best + " m", numberStyle);
    }

    private void DrawTitle(float centerX, float coverY, float coverHeight, string text)
    {
        Color previous = GUI.color;
        GUI.color = PanelCover;
        GUI.DrawTexture(new Rect(centerX - 230f, coverY, 460f, coverHeight), Texture2D.whiteTexture);
        GUI.color = previous;
        GUI.Label(new Rect(centerX - 230f, coverY, 460f, coverHeight), text, titleStyle);
    }

    private void OnGUI()
    {
        if (game == null) return;
        GUI.depth = -1000;
        EnsureResources();
        EnsureStyles();
        ApplySkin();
        if (Event.current.type != EventType.Repaint) return;

        ReadState();
        float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1080f, Screen.height / 1920f), 0.75f, 1.35f);
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

        DrawCards();
        float centerX = Screen.width / scale * 0.5f;
        if (paused && !over) DrawTitle(centerX, 702f, 80f, "PAUSED");
        if (over) DrawTitle(centerX, 712f, 100f, "RUN OVER");

        GUI.matrix = old;
    }
}
