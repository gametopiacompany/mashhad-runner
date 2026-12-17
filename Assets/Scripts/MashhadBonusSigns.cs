using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>Marks a coin that was already enlarged so it is not scaled twice.</summary>
public sealed class MashhadScaledMarker : MonoBehaviour
{
}

/// <summary>
/// Two gameplay additions that read RunnerGame's world list without editing it:
///  - every coin is made 1.7 times larger;
///  - floating advertising signs that bob up and down are placed in a free lane next to obstacles. Touching one
///    (the runner's body, standing or sliding, has to overlap its current height, so sometimes a jump is needed)
///    adds +5 coins, every third sign +10.
/// </summary>
public sealed class MashhadBonusSigns : MonoBehaviour
{
    private sealed class Sign
    {
        public GameObject go;
        public float x;
        public float z;
        public float baseY;
        public float phase;
        public int value;
        public bool collected;
        public float collectedAt;
    }

    private const float CoinScale = 1.7f;
    private const float LaneWidth = 2.2f;
    private const float SignAmplitude = 1f;

    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo WorldObjectsField = typeof(RunnerGame).GetField("worldObjects", Flags);
    private static readonly FieldInfo CoinsField = typeof(RunnerGame).GetField("coins", Flags);
    private static readonly FieldInfo SlideTimerField = typeof(RunnerGame).GetField("slideTimer", Flags);
    private static FieldInfo itemGameObject;
    private static FieldInfo itemKind;

    private readonly List<Sign> signs = new List<Sign>();
    private readonly List<Vector3> obstacles = new List<Vector3>();
    private readonly System.Random rng = new System.Random(77);
    private RunnerGame game;
    private Transform player;
    private float nextScan;
    private float nextSignZ = 60f;
    private int spawned;
    private Font font;
    private bool fontTried;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadBonusSigns>() != null) return;
        var host = new GameObject("MR_Bonus_Signs");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadBonusSigns>();
    }

    private bool Acquire()
    {
        if (WorldObjectsField == null || CoinsField == null) return false;
        if (game == null)
        {
            game = FindObjectOfType<RunnerGame>();
            player = null;
            nextSignZ = 60f;
            spawned = 0;
        }
        if (game == null) return false;
        if (player == null)
        {
            GameObject go = GameObject.Find("Player");
            if (go == null) return false;
            player = go.transform;
        }
        return true;
    }

    private void ClearSigns()
    {
        for (int i = 0; i < signs.Count; i++)
        {
            if (signs[i].go != null) Destroy(signs[i].go);
        }
        signs.Clear();
    }

    private void Update()
    {
        if (!Acquire())
        {
            ClearSigns();
            return;
        }
        if (Time.timeScale <= 0f) return;

        float now = Time.time;
        if (now >= nextScan)
        {
            nextScan = now + 0.1f;
            Scan();
            TrySpawn();
        }
        UpdateSigns();
    }

    private void Scan()
    {
        obstacles.Clear();
        IList list = WorldObjectsField.GetValue(game) as IList;
        if (list == null) return;

        float pz = player.position.z;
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
            if (p.z < pz - 5f || p.z > pz + 170f) continue;
            int kind = Convert.ToInt32(itemKind.GetValue(item));
            if (kind == 0)
            {
                MashhadScaledMarker marker;
                if (!go.TryGetComponent<MashhadScaledMarker>(out marker))
                {
                    go.AddComponent<MashhadScaledMarker>();
                    go.transform.localScale *= CoinScale;
                }
            }
            else if (kind >= 2)
            {
                obstacles.Add(new Vector3(p.x, kind, p.z));
            }
        }
    }

    private bool LaneBusy(int lane, float z)
    {
        float x = lane * LaneWidth;
        for (int i = 0; i < obstacles.Count; i++)
        {
            Vector3 o = obstacles[i];
            if (Mathf.Abs(o.x - x) < 1.2f && Mathf.Abs(o.z - z) < 4.5f) return true;
        }
        return false;
    }

    private void TrySpawn()
    {
        float pz = player.position.z;
        if (nextSignZ > pz + 120f) return;
        float minZ = Mathf.Max(nextSignZ, pz + 70f);

        bool found = false;
        Vector3 best = Vector3.zero;
        for (int i = 0; i < obstacles.Count; i++)
        {
            Vector3 o = obstacles[i];
            if (o.z < minZ) continue;
            if (!found || o.z < best.z)
            {
                best = o;
                found = true;
            }
        }
        if (!found) return;

        float z = best.z + (float)(rng.NextDouble() * 5.0 - 2.5);
        int obstacleLane = Mathf.RoundToInt(best.x / LaneWidth);
        int[] offsets = { 1, -1, 2, -2 };
        int lane = -9;
        for (int i = 0; i < offsets.Length; i++)
        {
            int candidate = obstacleLane + offsets[i];
            if (candidate < -1 || candidate > 1) continue;
            if (LaneBusy(candidate, z)) continue;
            lane = candidate;
            break;
        }
        if (lane == -9)
        {
            nextSignZ = best.z + 6f;
            return;
        }

        SpawnSign(lane * LaneWidth, z);
        nextSignZ = z + 50f + (float)rng.NextDouble() * 30f;
    }

    private void SpawnSign(float x, float z)
    {
        var sign = new Sign();
        sign.value = spawned % 3 == 2 ? 10 : 5;
        spawned++;
        sign.x = x;
        sign.z = z;
        sign.baseY = 1.5f;
        sign.phase = (float)(rng.NextDouble() * 6.28);
        sign.go = BuildSign(sign.value);
        sign.go.transform.position = new Vector3(x, sign.baseY, z);
        signs.Add(sign);
    }

    private static Material Mat(string name, float r, float g, float b, float emission)
    {
        return MashhadMaterials.Get(name, new Color(r, g, b), 0.05f, 0.4f, emission);
    }

    private GameObject BuildSign(int value)
    {
        var b = new MashhadMeshBatch();
        Material frame = Mat("MR_Sign_Frame", 0.16f, 0.22f, 0.36f, 0f);
        Material panel = value >= 10 ? Mat("MR_Sign_PanelHi", 0.14f, 0.72f, 0.42f, 0.3f) : Mat("MR_Sign_Panel", 1f, 0.78f, 0.16f, 0.3f);
        Material light = Mat("MR_Sign_Light", 1f, 0.98f, 0.85f, 0.8f);
        b.Box(frame, Vector3.zero, new Vector3(1.8f, 1.15f, 0.14f));
        b.Box(panel, new Vector3(0f, 0f, -0.08f), new Vector3(1.6f, 0.95f, 0.04f));
        float[] xs = { -0.82f, 0.82f };
        float[] ys = { -0.5f, 0.5f };
        for (int i = 0; i < xs.Length; i++)
        {
            for (int j = 0; j < ys.Length; j++)
            {
                b.Ellipsoid(light, new Vector3(xs[i], ys[j], -0.1f), new Vector3(0.07f, 0.07f, 0.07f), 3, 6, false);
            }
        }
        GameObject go = b.Build("MR_BonusSign", transform, false);
        AddLabel(go.transform, "+" + value);
        return go;
    }

    private void AddLabel(Transform parent, string text)
    {
        try
        {
            if (!fontTried)
            {
                fontTried = true;
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            if (font == null) return;
            var label = new GameObject("Value");
            label.transform.SetParent(parent, false);
            label.transform.localPosition = new Vector3(0f, 0f, -0.12f);
            TextMesh tm = label.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = 0.12f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = new Color(0.10f, 0.15f, 0.30f);
            label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
        catch (Exception e)
        {
            Debug.LogWarning("MashhadBonusSigns could not create the sign label: " + e.Message);
        }
    }

    private void Collect(Sign sign)
    {
        int coins = (int)CoinsField.GetValue(game);
        CoinsField.SetValue(game, coins + sign.value);
        sign.collected = true;
        sign.collectedAt = Time.time;
    }

    private void UpdateSigns()
    {
        float pz = player.position.z;
        float px = player.position.x;
        float py = player.position.y;
        bool sliding = SlideTimerField != null && (float)SlideTimerField.GetValue(game) > 0f;
        float playerHeight = sliding ? 0.9f : 1.9f;

        for (int i = signs.Count - 1; i >= 0; i--)
        {
            Sign s = signs[i];
            if (s.go == null)
            {
                signs.RemoveAt(i);
                continue;
            }

            if (s.collected)
            {
                float k = (Time.time - s.collectedAt) / 0.3f;
                if (k >= 1f)
                {
                    Destroy(s.go);
                    signs.RemoveAt(i);
                }
                else
                {
                    s.go.transform.localScale = Vector3.one * ((1f + 0.6f * k) * (1f - k));
                    s.go.transform.position = new Vector3(s.x, s.go.transform.position.y + 2f * Time.deltaTime, s.z);
                }
                continue;
            }

            if (s.z < pz - 15f)
            {
                Destroy(s.go);
                signs.RemoveAt(i);
                continue;
            }

            float y = s.baseY + SignAmplitude * Mathf.Sin(Time.time * 2.4f + s.phase);
            s.go.transform.position = new Vector3(s.x, y, s.z);
            if (Mathf.Abs(s.z - pz) < 1.1f && Mathf.Abs(s.x - px) < 1.15f && y + 0.55f > py && y - 0.55f < py + playerHeight)
            {
                Collect(s);
            }
        }
    }
}
