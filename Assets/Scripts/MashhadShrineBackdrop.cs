using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Uses a photo of the Imam Reza shrine avenue as the background at the end of the BRT street. The photo is read from
/// Resources (Resources/MashhadSky/ShrineBackdrop.jpg, or the original file name of the photo, as texture or sprite)
/// and hangs in the sky dome with softly faded edges. While the runner approaches the underpass portal the photo grows
/// and its dome rises to match the size and place of the 3D shrine standing on the portal (ShrineComplex), then fades
/// out between 150 m and 50 m before the portal, so the 3D shrine with its pigeons, rays and sparkles takes over and it
/// feels like driving into the tunnel under the shrine. A flock of pigeons circles the dome of the photo. If the texture
/// is missing a hint is logged once and nothing else changes: the old sky shrine stays. Visual only.
/// </summary>
public sealed class MashhadShrineBackdrop : MonoBehaviour
{
    /// <summary>True when the photo backdrop is built; MashhadShrineDetail then hides the old flat sky shrine.</summary>
    public static bool Ready { get; private set; }

    private static readonly string[] TexturePaths =
    {
        "MashhadSky/ShrineBackdrop",
        "ShrineBackdrop",
        "MashhadSky/khybn-hy-mnthy-bh-Hrm-mm-rD-1-1",
        "khybn-hy-mnthy-bh-Hrm-mm-rD-1-1"
    };

    private const float Radius = 265f;
    private const float Width = 100f;
    private const float Height = 91f;
    private const float DomeU = 0.42f;
    private const float DomeV = 0.612f;
    private const float MinDomeY = 17.5f;
    private const float FadeStart = 150f;
    private const float FadeEnd = 50f;
    private const int BirdCount = 14;
    private const int QueuePhoto = 1008;
    private const int QueueBirds = 1010;
    private const int Grid = 12;

    private static readonly Color Cream = new Color(0.98f, 0.94f, 0.88f, 1f);

    private readonly List<Mesh> meshes = new List<Mesh>();
    private readonly List<Material> materials = new List<Material>();
    private Transform skyRoot;
    private Transform quad;
    private Transform birdRoot;
    private Transform player;
    private Material photoMaterial;
    private Transform[] birds;
    private Transform[] wingsL;
    private Transform[] wingsR;
    private float[] phases;
    private float[] speeds;
    private float[] radii;
    private float[] heights;
    private float flockTime;
    private float nextCheck;
    private float nextFindPlayer;
    private bool built;
    private bool textureMissing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<MashhadShrineBackdrop>() != null) return;
        var host = new GameObject("MR_Shrine_Backdrop");
        DontDestroyOnLoad(host);
        host.AddComponent<MashhadShrineBackdrop>();
    }

    private static Texture2D LoadTexture()
    {
        for (int i = 0; i < TexturePaths.Length; i++)
        {
            Texture2D texture = Resources.Load<Texture2D>(TexturePaths[i]);
            if (texture != null) return texture;
            Sprite sprite = Resources.Load<Sprite>(TexturePaths[i]);
            if (sprite != null && sprite.texture != null) return sprite.texture;
        }
        return null;
    }

    private void Update()
    {
        if (!built)
        {
            if (textureMissing || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.5f;
            TryBuild();
            return;
        }

        if (skyRoot == null || quad == null)
        {
            Cleanup();
            built = false;
            Ready = false;
            return;
        }

        if (player == null && Time.unscaledTime >= nextFindPlayer)
        {
            nextFindPlayer = Time.unscaledTime + 0.5f;
            GameObject go = GameObject.Find("Player");
            if (go != null) player = go.transform;
        }

        UpdatePose();
        float dt = Time.deltaTime;
        if (dt > 0f && birdRoot.gameObject.activeInHierarchy)
        {
            flockTime += dt;
            AnimateFlock();
        }
    }

    private void TryBuild()
    {
        GameObject host = GameObject.Find("MR_Sky_Environment");
        if (host == null) return;
        Transform root = host.transform.Find("MR_Sky_Root");
        if (root == null) return;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            enabled = false;
            return;
        }

        Texture2D texture = LoadTexture();
        if (texture == null)
        {
            textureMissing = true;
            Debug.LogWarning("MashhadShrineBackdrop: photo not found. Put it at Assets/Resources/MashhadSky/ShrineBackdrop.jpg " +
                "(or Assets/Resources/ShrineBackdrop.jpg). Until then the old sky shrine stays.");
            return;
        }
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        skyRoot = root;
        photoMaterial = new Material(shader);
        photoMaterial.name = "MR_Shrine_Photo";
        photoMaterial.mainTexture = texture;
        photoMaterial.renderQueue = QueuePhoto;
        materials.Add(photoMaterial);

        Mesh mesh = BuildQuad();
        meshes.Add(mesh);
        var go = new GameObject("Sky_Shrine_Photo");
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var meshRenderer = go.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = photoMaterial;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.lightProbeUsage = LightProbeUsage.Off;
        meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        quad = go.transform;
        quad.localPosition = new Vector3(0f, MinDomeY, Radius);

        BuildFlock(shader);
        built = true;
        Ready = true;
    }

    // ------------------------------------------------------------------ photo

    private static Mesh BuildQuad()
    {
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var colors = new List<Color>();
        var triangles = new List<int>();

        for (int j = 0; j <= Grid; j++)
        {
            for (int i = 0; i <= Grid; i++)
            {
                float u = i / (float)Grid;
                float v = j / (float)Grid;
                vertices.Add(new Vector3((u - DomeU) * Width, (v - DomeV) * Height, 0f));
                uvs.Add(new Vector2(u, v));

                float fadeU = Mathf.SmoothStep(0f, 1f, u / 0.16f) * Mathf.SmoothStep(0f, 1f, (1f - u) / 0.16f);
                float fadeTop = Mathf.SmoothStep(0f, 1f, (1f - v) / 0.18f);
                float fadeBottom = Mathf.SmoothStep(0f, 1f, v / 0.14f);
                colors.Add(new Color(0.97f, 0.98f, 1f, fadeU * fadeTop * fadeBottom));
            }
        }

        int stride = Grid + 1;
        for (int j = 0; j < Grid; j++)
        {
            for (int i = 0; i < Grid; i++)
            {
                int i0 = j * stride + i;
                int i1 = i0 + 1;
                int i2 = i0 + stride;
                int i3 = i2 + 1;
                triangles.Add(i0);
                triangles.Add(i2);
                triangles.Add(i1);
                triangles.Add(i1);
                triangles.Add(i2);
                triangles.Add(i3);
            }
        }

        var mesh = new Mesh();
        mesh.name = "MR_Shrine_Photo";
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private void UpdatePose()
    {
        float pz = player != null ? player.position.z : 0f;
        bool brt = RouteMap.ZoneAt(pz) == RouteZone.Brt;
        int portal = RouteMap.NextPortalZ(pz);
        float d = portal > 0 ? portal - pz : 1000f;
        float alpha = brt ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FadeEnd, FadeStart, d)) : 0f;

        Camera cam = Camera.main;
        float camX = cam != null ? cam.transform.position.x : 0f;
        float camY = cam != null ? cam.transform.position.y : 5.5f;

        float dist = Mathf.Max(30f, d + ShrineComplex.CentreOffset);
        float scale = Mathf.Max(1f, 8.3f * 24f / dist);
        float domeY = Mathf.Max(MinDomeY, (ShrineComplex.PodiumHeight + 13f - camY) / dist * Radius);
        float localX = -camX * Radius / Mathf.Max(dist, Radius);

        quad.localPosition = new Vector3(localX, domeY, Radius);
        quad.localScale = new Vector3(scale, scale, 1f);
        photoMaterial.color = new Color(1f, 1f, 1f, alpha);

        bool visible = alpha > 0.01f;
        if (quad.gameObject.activeSelf != visible) quad.gameObject.SetActive(visible);
        if (birdRoot.gameObject.activeSelf != visible) birdRoot.gameObject.SetActive(visible);
        birdRoot.localPosition = new Vector3(localX, domeY + 6f * scale, Radius);
        birdRoot.localScale = new Vector3(scale, scale, scale);
    }

    // ------------------------------------------------------------------ pigeons

    private void BuildFlock(Shader shader)
    {
        Mesh bodyMesh = BuildBirdBody();
        Mesh wingMesh = BuildBirdWing();
        meshes.Add(bodyMesh);
        meshes.Add(wingMesh);
        var material = new Material(shader);
        material.name = "MR_Shrine_Photo_Birds";
        material.renderQueue = QueueBirds;
        materials.Add(material);

        birdRoot = new GameObject("Sky_Shrine_Photo_Birds").transform;
        birdRoot.SetParent(skyRoot, false);

        birds = new Transform[BirdCount];
        wingsL = new Transform[BirdCount];
        wingsR = new Transform[BirdCount];
        phases = new float[BirdCount];
        speeds = new float[BirdCount];
        radii = new float[BirdCount];
        heights = new float[BirdCount];
        for (int i = 0; i < BirdCount; i++)
        {
            var bird = new GameObject("Photo_Pigeon").transform;
            bird.SetParent(birdRoot, false);
            MakePart("Body", bodyMesh, material, bird);
            wingsL[i] = MakePart("WingL", wingMesh, material, bird);
            wingsR[i] = MakePart("WingR", wingMesh, material, bird);
            wingsR[i].localScale = new Vector3(-1f, 1f, 1f);
            birds[i] = bird;
            phases[i] = i * 0.9f;
            speeds[i] = 0.3f + (i % 5) * 0.05f;
            radii[i] = 14f + (i % 4) * 6f;
            heights[i] = -4f + (i % 5) * 4f;
        }
        AnimateFlock();
    }

    private void AnimateFlock()
    {
        if (birds == null) return;
        for (int i = 0; i < birds.Length; i++)
        {
            if (birds[i] == null) continue;
            float a = phases[i] + flockTime * speeds[i];
            Vector3 pos = new Vector3(Mathf.Cos(a) * radii[i], heights[i] + Mathf.Sin(a * 2f) * 2.5f, Mathf.Sin(a) * radii[i] * 0.5f);
            Vector3 velocity = new Vector3(-Mathf.Sin(a) * radii[i], 0f, Mathf.Cos(a) * radii[i] * 0.5f);
            birds[i].localPosition = pos;
            if (velocity.sqrMagnitude > 0.001f)
            {
                birds[i].localRotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);
            }
            float flap = 22f + Mathf.Sin(flockTime * (9f + i % 3) + phases[i]) * 38f;
            wingsL[i].localRotation = Quaternion.Euler(0f, 0f, -flap);
            wingsR[i].localRotation = Quaternion.Euler(0f, 0f, flap);
        }
    }

    private static Transform MakePart(string name, Mesh mesh, Material material, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var meshRenderer = go.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.lightProbeUsage = LightProbeUsage.Off;
        meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return go.transform;
    }

    private static Mesh ColoredMesh(string name, Vector3[] points, Color[] colors, int[] triangles)
    {
        var mesh = new Mesh();
        mesh.name = name;
        mesh.vertices = points;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh BuildBirdBody()
    {
        Color tail = new Color(0.85f, 0.82f, 0.78f, 1f);
        var points = new[]
        {
            new Vector3(-0.5f, 0f, -1.3f), new Vector3(0.5f, 0f, -1.3f), new Vector3(0f, 0f, 1.5f),
            new Vector3(-0.6f, 0f, -1.3f), new Vector3(0.6f, 0f, -1.3f), new Vector3(0f, 0f, -2.4f),
            new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0.55f, 0.3f), new Vector3(0f, 0.35f, -1.4f), new Vector3(0f, -0.45f, -0.6f)
        };
        var colors = new[] { Cream, Cream, Cream, tail, tail, tail, Cream, Cream, tail, tail };
        var triangles = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 6, 8, 9 };
        return ColoredMesh("MR_Photo_Bird_Body", points, colors, triangles);
    }

    private static Mesh BuildBirdWing()
    {
        Color edge = new Color(0.88f, 0.82f, 0.74f, 1f);
        var points = new[] { new Vector3(0f, 0f, 0.9f), new Vector3(-3.2f, 0f, 0.5f), new Vector3(-3f, 0f, -0.6f), new Vector3(0f, 0f, -1f) };
        var colors = new[] { Cream, edge, edge, Cream };
        var triangles = new[] { 0, 1, 2, 0, 2, 3 };
        return ColoredMesh("MR_Photo_Bird_Wing", points, colors, triangles);
    }

    private void Cleanup()
    {
        for (int i = 0; i < meshes.Count; i++)
        {
            if (meshes[i] != null) Destroy(meshes[i]);
        }
        for (int i = 0; i < materials.Count; i++)
        {
            if (materials[i] != null) Destroy(materials[i]);
        }
        meshes.Clear();
        materials.Clear();
        birds = null;
    }

    private void OnDestroy()
    {
        Cleanup();
        Ready = false;
    }
}
