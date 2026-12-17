using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns the player's rounded hero into a cartoon kid without editing MashhadHeroCharacter: shorter chubby legs, a
/// smaller body, a bigger head and a red cap. The agent keeps its adult proportions. Visual only.
/// </summary>
public sealed class MashhadKidHero : MonoBehaviour
{
    private readonly HashSet<int> done = new HashSet<int>();
    private float next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadKidHero>() != null) return;
        var host = new GameObject("MR_Kid_Hero");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadKidHero>();
    }

    private void Update()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 0.5f;

        MashhadHeroCharacter[] heroes = FindObjectsOfType<MashhadHeroCharacter>(true);
        for (int i = 0; i < heroes.Length; i++)
        {
            MashhadHeroCharacter hero = heroes[i];
            if (hero.isAgent) continue;
            Transform body = hero.transform.Find("MR_Hero_P");
            if (body == null) continue;
            if (!done.Add(body.GetInstanceID())) continue;
            Childify(body);
        }
    }

    private static void Childify(Transform body)
    {
        Transform hips = body.Find("Hips");
        if (hips == null) return;
        hips.localPosition = new Vector3(0f, 0.53f, 0f);

        Transform torso = hips.Find("Torso");
        if (torso == null) return;
        torso.localScale = Vector3.one * 0.8f;

        Transform neck = torso.Find("Neck");
        if (neck != null)
        {
            neck.localScale = Vector3.one * 1.5f;
            AddCap(neck);
        }

        string[] sides = { "L", "R" };
        for (int i = 0; i < sides.Length; i++)
        {
            Transform thigh = hips.Find("Thigh" + sides[i]);
            if (thigh != null) thigh.localScale = new Vector3(1.1f, 0.6f, 1.1f);
            Transform shoulder = torso.Find("Shoulder" + sides[i]);
            if (shoulder != null) shoulder.localScale = Vector3.one * 0.9f;
        }
    }

    private static void AddCap(Transform neck)
    {
        Material red = MashhadMaterials.Get("MR_Kid_Cap", new Color(0.9f, 0.18f, 0.16f), 0.02f, 0.3f, 0f);
        var dome = new MashhadMeshBatch();
        dome.Ellipsoid(red, Vector3.zero, new Vector3(0.22f, 0.12f, 0.21f), 5, 10, false);
        GameObject cap = dome.Build("Kid_Cap", neck, true);
        cap.transform.localPosition = new Vector3(0f, 0.36f, 0f);

        var brim = new MashhadMeshBatch();
        brim.Ellipsoid(red, Vector3.zero, new Vector3(0.12f, 0.02f, 0.12f), 4, 8, false);
        GameObject visor = brim.Build("Kid_Brim", neck, true);
        visor.transform.localPosition = new Vector3(0f, 0.33f, 0.17f);
    }
}
