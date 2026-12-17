using System.Reflection;
using UnityEngine;

/// <summary>
/// Closer, lower chase camera without editing RunnerGame. RunnerGame still moves the camera in its own LateUpdate;
/// this component runs after it (execution order 1000) and writes the final pose from its own smoothed position, so
/// the original far camera never shows. The hit shake is re-applied. While the intro plays the intro drives the camera.
/// </summary>
[DefaultExecutionOrder(1000)]
public sealed class MashhadCameraRig : MonoBehaviour
{
    private const float Height = 4.1f;
    private const float Back = 6.2f;
    private const float LookHeight = 1.2f;
    private const float LookAhead = 6f;

    private static readonly FieldInfo ShakeField = typeof(RunnerGame).GetField("shakeTimer", BindingFlags.Instance | BindingFlags.NonPublic);

    private RunnerGame game;
    private Transform player;
    private Camera cam;
    private Vector3 pos;
    private bool init;
    private float nextAcquire;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadCameraRig>() != null) return;
        var host = new GameObject("MR_Camera_Rig");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadCameraRig>();
    }

    private bool Acquire()
    {
        if (game == null)
        {
            if (Time.unscaledTime < nextAcquire) return false;
            nextAcquire = Time.unscaledTime + 0.5f;
            game = FindObjectOfType<RunnerGame>();
            player = null;
            cam = null;
            init = false;
        }
        if (game == null) return false;
        if (player == null)
        {
            GameObject go = GameObject.Find("Player");
            if (go == null) return false;
            player = go.transform;
        }
        if (cam == null) cam = Camera.main;
        return cam != null;
    }

    private void LateUpdate()
    {
        if (!Acquire()) return;
        if (MashhadIntro.Active)
        {
            init = false;
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 desired = new Vector3(player.position.x * 0.4f, Height, player.position.z - Back);
        if (!init)
        {
            pos = cam.transform.position;
            init = true;
        }
        pos = Vector3.Lerp(pos, desired, 1f - Mathf.Exp(-9f * dt));

        Vector3 shown = pos;
        if (ShakeField != null)
        {
            float shake = (float)ShakeField.GetValue(game);
            if (shake > 0f) shown += Random.insideUnitSphere * 0.15f * Mathf.Clamp01(shake / 0.25f);
        }
        cam.transform.position = shown;
        cam.transform.LookAt(new Vector3(player.position.x, LookHeight, player.position.z + LookAhead));
    }
}
