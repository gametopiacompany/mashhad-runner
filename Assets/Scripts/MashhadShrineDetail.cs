using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Keeps a single shrine in the BRT scene: the 3D one standing on the underpass portal at the end of the street
/// (built by ShrineComplex), which the runner reaches and drives into the tunnel under. The flat shrine and the
/// pigeons painted on the sky dome and the small roadside shrine landmark are switched off or removed. Visual only.
/// </summary>
public sealed class MashhadShrineDetail : MonoBehaviour
{
    private const string Landmark = "MR_Distant_Shrine_Skyline_Landmark";
    private static readonly string[] SkyParts = { "Sky_Shrine_Detail", "Sky_Shrine", "Sky_Shrine_Vista", "Sky_Shrine_Extra" };

    private float nextScan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadShrineDetail>() != null) return;
        var host = new GameObject("MR_Single_Shrine");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadShrineDetail>();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 0.3f;

        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == Landmark) Destroy(roots[i]);
        }

        GameObject host = GameObject.Find("MR_Sky_Environment");
        if (host == null) return;
        Transform skyRoot = host.transform.Find("MR_Sky_Root");
        if (skyRoot == null) return;

        for (int i = 0; i < SkyParts.Length; i++)
        {
            Transform part = skyRoot.Find(SkyParts[i]);
            if (part != null && part.gameObject.activeSelf) part.gameObject.SetActive(false);
        }
        for (int i = 0; i < skyRoot.childCount; i++)
        {
            Transform child = skyRoot.GetChild(i);
            if (child.name == "Sky_Pigeon" && child.gameObject.activeSelf) child.gameObject.SetActive(false);
        }
    }
}
