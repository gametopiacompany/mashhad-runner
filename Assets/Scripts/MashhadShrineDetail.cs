using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Keeps a single shrine in the BRT scene: the one standing on the underpass portal at the end of the street
/// (built by ShrineComplex), which the runner reaches and drives into the tunnel under. The small roadside shrine
/// landmark is always removed. When the photo backdrop is ready (MashhadShrineBackdrop) the flat shrine and the
/// pigeons painted on the sky dome are switched off as well; without the photo they stay as they were. Visual only.
/// </summary>
public sealed class MashhadShrineDetail : MonoBehaviour
{
    private const string Landmark = "MR_Distant_Shrine_Skyline_Landmark";
    private static readonly string[] SkyParts = { "Sky_Shrine_Detail", "Sky_Shrine" };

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

        if (!MashhadShrineBackdrop.Ready) return;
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
