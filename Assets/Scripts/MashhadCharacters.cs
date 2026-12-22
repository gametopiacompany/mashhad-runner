using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The playable characters offered in the start menu. The models (obj or dae) and their textures are loaded from
/// Resources/Characters/... at runtime. Each model is scaled to a runner's height, stood on the ground, centred and
/// given its texture. The choice and a per-character 180 degree turn are kept in PlayerPrefs.
/// </summary>
public static class MashhadCharacters
{
    public sealed class Def
    {
        public string name;
        public string model;
        public string texture;
        public Color accent;
    }

    public static readonly Def[] All =
    {
        new Def { name = "CHLOE", model = "Characters/Chloe/Chloe", texture = "Characters/Chloe/avatar_chloe", accent = new Color(0.95f, 0.55f, 0.72f) },
        new Def { name = "BALLERINA", model = "Characters/Ballerina/avatar_BallerinaLatticina", texture = "Characters/Ballerina/BallerinaLatticina_tex", accent = new Color(0.72f, 0.62f, 0.95f) },
        new Def { name = "SLICK", model = "Characters/Slick/slick", texture = "Characters/Slick/jack", accent = new Color(0.30f, 0.78f, 0.72f) }
    };

    private const string SelectedKey = "MashhadRunnerCharacter";
    private const string TurnKey = "MashhadRunnerCharacterTurn";
    private const float TargetHeight = 1.7f;

    private static readonly Dictionary<string, GameObject> Models = new Dictionary<string, GameObject>();
    private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static int selected = -1;

    /// <summary>Raised by one on every change so the skins know when to rebuild.</summary>
    public static int Version { get; private set; }

    public static int Selected
    {
        get
        {
            if (selected < 0) selected = Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 0), 0, All.Length - 1);
            return selected;
        }
    }

    public static void Select(int index)
    {
        index = Mathf.Clamp(index, 0, All.Length - 1);
        if (index == Selected) return;
        selected = index;
        PlayerPrefs.SetInt(SelectedKey, index);
        PlayerPrefs.Save();
        Version++;
    }

    public static bool IsTurned(int index)
    {
        return PlayerPrefs.GetInt(TurnKey + index, 0) != 0;
    }

    public static void Turn(int index)
    {
        PlayerPrefs.SetInt(TurnKey + index, IsTurned(index) ? 0 : 1);
        PlayerPrefs.Save();
        Version++;
    }

    public static bool IsAvailable(int index)
    {
        return index >= 0 && index < All.Length && LoadModel(All[index]) != null;
    }

    private static GameObject LoadModel(Def def)
    {
        GameObject model;
        if (!Models.TryGetValue(def.model, out model))
        {
            model = Resources.Load<GameObject>(def.model);
            Models[def.model] = model;
        }
        return model;
    }

    private static Texture2D LoadTexture(Def def)
    {
        Texture2D texture;
        if (!Textures.TryGetValue(def.texture, out texture))
        {
            texture = Resources.Load<Texture2D>(def.texture);
            Textures[def.texture] = texture;
        }
        return texture;
    }

    private static Material GetMaterial(Def def, Texture2D texture)
    {
        Material material;
        if (!Materials.TryGetValue(def.name, out material) || material == null)
        {
            material = ProcKit.CreateMaterial(Color.white, 0.12f);
            material.name = "MR_Character_" + def.name;
            if (texture != null) material.mainTexture = texture;
            Materials[def.name] = material;
        }
        return material;
    }

    /// <summary>
    /// Builds the model of a character under <paramref name="parent"/> with its feet at the parent's origin, facing
    /// +Z, about runner height. Returns null if the model is not in Resources.
    /// </summary>
    public static Transform Create(int index, Transform parent)
    {
        if (index < 0 || index >= All.Length) return null;
        Def def = All[index];
        GameObject prefab = LoadModel(def);
        if (prefab == null) return null;

        // Measure at the world origin so the bounds are not affected by the parent.
        var container = new GameObject("MR_Character_" + def.name).transform;
        var pivot = new GameObject("Pivot").transform;
        pivot.SetParent(container, false);
        var fix = new GameObject("Fix").transform;
        fix.SetParent(pivot, false);
        GameObject instance = Object.Instantiate(prefab, fix, false);

        Collider[] colliders = instance.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++) Object.Destroy(colliders[i]);
        Animator[] animators = instance.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++) animators[i].enabled = false;

        Material material = GetMaterial(def, LoadTexture(def));
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        Bounds bounds = new Bounds();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r is ParticleSystemRenderer) continue;
            var materials = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int m = 0; m < materials.Length; m++) materials[m] = material;
            r.sharedMaterials = materials;
            if (!hasBounds)
            {
                bounds = r.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(r.bounds);
            }
        }

        if (!hasBounds || bounds.size.y < 0.0001f)
        {
            Object.Destroy(container.gameObject);
            return null;
        }

        Quaternion turn = Quaternion.Euler(0f, IsTurned(index) ? 180f : 0f, 0f);
        Vector3 feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        fix.localRotation = turn;
        fix.localPosition = -(turn * feet);
        pivot.localScale = Vector3.one * (TargetHeight / bounds.size.y);

        container.SetParent(parent, false);
        container.localPosition = Vector3.zero;
        container.localRotation = Quaternion.identity;
        return container;
    }
}
