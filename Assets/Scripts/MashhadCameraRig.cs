using System.Reflection;
using UnityEngine;

/// <summary>
/// Chase camera without editing RunnerGame. RunnerGame still moves the camera in its own LateUpdate; this component
/// runs after it (execution order 1000) and writes the final pose from its own smoothed position. The view looks far
/// down the road (so the path ahead is in focus) with a wide field of view (so the surroundings stay visible). It
/// follows jumps a little, rises with the runner while running on metro roofs, dips briefly on landing, re-applies
/// the hit shake and winds gently left and right inside the underpass so the tunnel feels like it turns.
/// While the intro plays the intro drives the camera.
/// </summary>
[DefaultExecutionOrder(1000)]
public sealed class MashhadCameraRig : MonoBehaviour
{
    private const float Height = 3.8f;
    private const float Back = 5.8f;
    private const float LookHeight = 1.1f;
    private const float LookAhead = 9f;
    private const float Fov = 68f;

    private static readonly FieldInfo ShakeField = typeof(RunnerGame).GetField("shakeTimer", BindingFlags.Instance | BindingFlags.NonPublic);

    private RunnerGame game;
    private Transform player;
    private Camera cam;
    private Vector3 pos;
    private bool init;
    private float nextAcquire;
    private float swayWeight;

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

        float roof = MashhadMetroRoofs.Offset;
        float py = Mathf.Clamp(player.position.y, 0f, 3f);
        float inTunnel = RouteMap.ZoneAt(player.position.z + 25f) == RouteZone.Underpass ? 1f : 0f;
        swayWeight = Mathf.MoveTowards(swayWeight, inTunnel, dt * 0.8f);
        float wave = Mathf.Sin(player.position.z * 0.035f) * swayWeight;

        Vector3 desired = new Vector3(player.position.x * 0.4f - wave * 1.2f, Height + py * 0.3f + roof * 0.8f, player.position.z - Back);
        if (!init)
        {
            pos = cam.transform.position;
            init = true;
        }
        pos = Vector3.Lerp(pos, desired, 1f - Mathf.Exp(-9f * dt));

        Vector3 shown = pos;
        float bump = MashhadHeroCharacter.LandImpulse;
        MashhadHeroCharacter.LandImpulse = Mathf.MoveTowards(bump, 0f, dt * 5f);
        shown.y -= 0.16f * bump;
        if (ShakeField != null)
        {
            float shake = (float)ShakeField.GetValue(game);
            if (shake > 0f) shown += Random.insideUnitSphere * 0.15f * Mathf.Clamp01(shake / 0.25f);
        }
        cam.transform.position = shown;
        cam.transform.LookAt(new Vector3(player.position.x + wave * 3.5f, LookHeight + py * 0.4f + roof, player.position.z + LookAhead));
        cam.transform.Rotate(0f, 0f, -wave * 4f, Space.Self);
        cam.fieldOfView = Fov;
    }
}
