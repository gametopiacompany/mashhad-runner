using System.Reflection;
using UnityEngine;

/// <summary>
/// Reads the on-screen LEFT and RIGHT buttons of RunnerGame before RunnerGame consumes them, so the highway lane
/// controller (MashhadHighway) can use them for its four lanes. Does nothing else.
/// </summary>
[DefaultExecutionOrder(-50)]
public sealed class MashhadHighwayInput : MonoBehaviour
{
    public static bool PendingLeft;
    public static bool PendingRight;

    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo TouchLeftField = typeof(RunnerGame).GetField("touchLeft", Flags);
    private static readonly FieldInfo TouchRightField = typeof(RunnerGame).GetField("touchRight", Flags);

    private RunnerGame game;
    private float nextFind;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadHighwayInput>() != null) return;
        var host = new GameObject("MR_Highway_Input");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadHighwayInput>();
    }

    private void Update()
    {
        PendingLeft = false;
        PendingRight = false;
        if (game == null)
        {
            if (Time.unscaledTime < nextFind) return;
            nextFind = Time.unscaledTime + 0.5f;
            game = FindObjectOfType<RunnerGame>();
            if (game == null) return;
        }
        if (TouchLeftField != null && (bool)TouchLeftField.GetValue(game)) PendingLeft = true;
        if (TouchRightField != null && (bool)TouchRightField.GetValue(game)) PendingRight = true;
    }
}
