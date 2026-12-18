using UnityEngine;

/// <summary>
/// Puts the selected character model in place of the rounded cartoon hero, both for the real player and for the hero
/// of the opening scene. The hero keeps running its own logic (lane movement, jump, slide, stumble, blink); this
/// component hides its parts and copies the pose of its body (position, rotation, squash and stretch) onto the model,
/// so the model jumps, slides and leans into lane changes like the hero did. The imported models have no animation
/// clips, so the whole body is animated: a small waddle while running. If a model is missing the cartoon hero stays.
/// </summary>
[DefaultExecutionOrder(250)]
public sealed class MashhadCharacterSkin : MonoBehaviour
{
    private const float BaseScale = 0.9f;

    private MashhadHeroCharacter hero;
    private Transform body;
    private Transform container;
    private Renderer[] procedural = new Renderer[0];
    private int version = -1;
    private float nextScan;
    private bool hiddenByUs;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadCharacterSkinInstaller>() != null) return;
        var host = new GameObject("MR_Character_Skins");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadCharacterSkinInstaller>();
    }

    private void LateUpdate()
    {
        if (hero == null)
        {
            hero = GetComponent<MashhadHeroCharacter>();
            if (hero == null) return;
        }

        if (body == null)
        {
            body = transform.Find("MR_Hero_P");
            if (body == null) return;
            procedural = body.GetComponentsInChildren<Renderer>(true);
        }

        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.5f;
            procedural = body.GetComponentsInChildren<Renderer>(true);
        }

        if (version != MashhadCharacters.Version) Rebuild();

        if (container == null)
        {
            if (hiddenByUs) ShowProcedural();
            return;
        }

        for (int i = 0; i < procedural.Length; i++)
        {
            if (procedural[i] != null && procedural[i].enabled) procedural[i].enabled = false;
        }
        hiddenByUs = true;

        bool visible = body.gameObject.activeSelf;
        if (container.gameObject.activeSelf != visible) container.gameObject.SetActive(visible);

        float roll = 0f;
        float pitch = 0f;
        if (!MashhadMenu.Active)
        {
            float clock = hero.introMode ? Time.unscaledTime : Time.time;
            if (hero.introMode && hero.introAction == 1)
            {
                roll = Mathf.Sin(clock * 5f) * 2.5f;
                pitch = 6f;
            }
            else if (!hero.introMode || hero.introAction == 0)
            {
                roll = Mathf.Sin(clock * 9.5f) * 3f;
            }
        }

        container.localPosition = body.localPosition;
        container.localRotation = body.localRotation * Quaternion.Euler(pitch, 0f, roll);
        container.localScale = body.localScale / BaseScale;
    }

    private void Rebuild()
    {
        version = MashhadCharacters.Version;
        if (container != null) Destroy(container.gameObject);
        container = null;
        Transform created = MashhadCharacters.Create(MashhadCharacters.Selected, transform);
        if (created != null) container = created;
    }

    private void ShowProcedural()
    {
        hiddenByUs = false;
        for (int i = 0; i < procedural.Length; i++)
        {
            if (procedural[i] != null) procedural[i].enabled = true;
        }
    }

    private void OnDestroy()
    {
        if (container != null) Destroy(container.gameObject);
    }
}

/// <summary>Adds a skin to every non-agent hero that does not have one yet.</summary>
public sealed class MashhadCharacterSkinInstaller : MonoBehaviour
{
    private float next;

    private void Update()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 0.25f;

        MashhadHeroCharacter[] heroes = FindObjectsOfType<MashhadHeroCharacter>(true);
        for (int i = 0; i < heroes.Length; i++)
        {
            if (heroes[i].isAgent) continue;
            if (heroes[i].GetComponent<MashhadCharacterSkin>() != null) continue;
            heroes[i].gameObject.AddComponent<MashhadCharacterSkin>();
        }
    }
}
