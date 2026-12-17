using UnityEngine;

/// <summary>
/// Builds the Imam Reza shrine that stands on top of the underpass portal at the end of the BRT section. It is the
/// only shrine of the scene: the runner sees it at the end of the street and drives into the tunnel under it.
/// Sandstone hall with battlements and glowing arched windows, a large turquoise iwan with nested glowing golden
/// arches, muqarnas and mosaic, a tall golden dome with golden bands on a turquoise drum, and four golden minarets
/// with balconies, lanterns and finials. Everything is made from simple primitives. The static parts are merged into
/// a few meshes; the dome, sun-ray halo, pigeons and sparkles are separate objects driven by <see cref="ShrineAnimator"/>.
/// </summary>
public static class ShrineComplex
{
    public const float PodiumHeight = 11.64f;
    public const float CentreOffset = 24f;

    private static readonly Color Sand = new Color(0.84f, 0.74f, 0.55f);
    private static readonly Color SandDark = new Color(0.68f, 0.58f, 0.42f);
    private static readonly Color SandLight = new Color(0.93f, 0.85f, 0.68f);
    private static readonly Color Teal = new Color(0.08f, 0.50f, 0.58f);
    private static readonly Color TealLight = new Color(0.30f, 0.76f, 0.80f);
    private static readonly Color TealDark = new Color(0.05f, 0.32f, 0.45f);
    private static readonly Color Gold = new Color(0.95f, 0.72f, 0.2f);
    private static readonly Color GoldBody = new Color(0.93f, 0.68f, 0.2f);
    private static readonly Color GlowWindow = new Color(1f, 0.82f, 0.45f);
    private static readonly Color Recess = new Color(0.10f, 0.07f, 0.05f);

    private static Vector3 V(float x, float y, float z)
    {
        return new Vector3(x, y, z);
    }

    /// <summary>Creates the shrine for the portal whose facade begins at <paramref name="portalZ"/>.</summary>
    public static GameObject Build(int portalZ)
    {
        float zc = portalZ + CentreOffset;
        float y0 = PodiumHeight;
        var centre = new Vector3(0f, 0f, zc);

        var root = new GameObject("Imam Reza Shrine");
        root.transform.position = centre;

        BuildStatic(root.transform, zc, y0);

        var animator = root.AddComponent<ShrineAnimator>();
        BuildAnimated(root.transform, animator, zc, y0);
        return root;
    }

    private static void BuildStatic(Transform parent, float zc, float y0)
    {
        var b = new MeshBatcher(V(0f, 0f, zc), false);

        // Main hall with plinth and a turquoise band.
        b.Box(V(0f, y0 + 0.4f, zc), V(24f, 0.8f, 24f), SandDark, 0.1f);
        b.Box(V(0f, y0 + 4f, zc), V(22f, 8f, 22f), Sand, 0.15f);
        b.Box(V(0f, y0 + 6.2f, zc - 11.05f), V(22.2f, 1.1f, 0.12f), Teal, 0.4f);
        b.Box(V(-11.05f, y0 + 6.2f, zc), V(0.12f, 1.1f, 22.2f), Teal, 0.4f);
        b.Box(V(11.05f, y0 + 6.2f, zc), V(0.12f, 1.1f, 22.2f), Teal, 0.4f);
        b.Box(V(0f, y0 + 8.1f, zc - 11.05f), V(22.2f, 0.25f, 0.14f), Gold, 0.6f, 0.3f);

        for (int i = -5; i <= 5; i++)
        {
            float p = i * 2f;
            b.Box(V(p, y0 + 9.15f, zc - 10.8f), V(1.1f, 0.8f, 0.5f), SandLight, 0.15f);
            b.Box(V(p, y0 + 9.15f, zc + 10.8f), V(1.1f, 0.8f, 0.5f), SandLight, 0.15f);
            b.Box(V(-10.8f, y0 + 9.15f, zc + p), V(0.5f, 0.8f, 1.1f), SandLight, 0.15f);
            b.Box(V(10.8f, y0 + 9.15f, zc + p), V(0.5f, 0.8f, 1.1f), SandLight, 0.15f);
        }

        // Arched glowing windows on the side walls and beside the iwan.
        Quaternion alongX = Quaternion.Euler(0f, 0f, 90f);
        Quaternion alongZ = Quaternion.Euler(90f, 0f, 0f);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int row = 0; row < 2; row++)
            {
                float wy = y0 + 3f + row * 3.2f;
                for (int j = 0; j < 4; j++)
                {
                    float wz = zc - 6.75f + j * 4.5f;
                    b.Box(V(sx * 11.08f, wy, wz), V(0.12f, 1.8f, 1.0f), GlowWindow, 0.2f, 1.2f);
                    b.CylinderRot(V(sx * 11.08f, wy + 0.9f, wz), 0.5f, 0.12f, alongX, GlowWindow, 0.2f, 0f, 1.2f);
                }
            }
            for (int col = 0; col < 2; col++)
            {
                float wx = sx * (8.2f + col * 1.6f);
                for (int row = 0; row < 2; row++)
                {
                    float wy = y0 + 3f + row * 3.2f;
                    b.Box(V(wx, wy, zc - 11.08f), V(1.0f, 1.8f, 0.12f), GlowWindow, 0.2f, 1.2f);
                    b.CylinderRot(V(wx, wy + 0.9f, zc - 11.08f), 0.5f, 0.12f, alongZ, GlowWindow, 0.2f, 0f, 1.2f);
                }
            }
        }

        // Front iwan: wide turquoise face with mosaic, calligraphy band and nested glowing golden arches.
        float fz = zc - 11.7f;
        b.Box(V(0f, y0 + 8.05f, fz), V(13f, 14.5f, 1.8f), Teal, 0.45f);
        b.Box(V(0f, y0 + 15.4f, fz), V(13.4f, 0.5f, 2f), Gold, 0.6f, 0.3f);
        b.Box(V(0f, y0 + 13.8f, fz - 0.05f), V(13f, 1.2f, 1.8f), TealDark, 0.4f);
        for (int i = -10; i <= 10; i++)
        {
            b.Box(V(i * 0.6f, y0 + 13.8f, fz - 0.95f), V(0.3f, 0.55f, 0.1f), Gold, 0.6f, 0.3f);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            b.Sphere(V(side * 6.3f, y0 + 15.9f, fz), V(0.7f, 0.7f, 0.7f), Gold, 0.8f, 0.6f, 0.3f);
            for (int row = 0; row < 9; row++)
            {
                float y = y0 + 2f + row * 1.2f;
                b.BoxRot(V(side * 4.7f, y, fz - 0.9f), V(0.55f, 0.55f, 0.08f), Quaternion.Euler(0f, 0f, 45f), row % 2 == 0 ? TealLight : Gold, 0.5f, 0.2f);
                b.BoxRot(V(side * 5.9f, y, fz - 0.9f), V(0.55f, 0.55f, 0.08f), Quaternion.Euler(0f, 0f, 45f), row % 2 == 0 ? Gold : TealLight, 0.5f, 0.2f);
            }
        }

        float spring = y0 + 8.6f;
        float baseY = y0 + 0.8f;
        Arch(b, spring, baseY, 3.6f, fz - 0.92f, Gold, 0.25f);
        Arch(b, spring, baseY, 3.25f, fz - 0.96f, new Color(1f, 0.74f, 0.32f), 1f);
        Arch(b, spring, baseY, 2.8f, fz - 1f, new Color(1f, 0.86f, 0.5f), 1.6f);
        b.Box(V(0f, y0 + 3f, fz - 1.04f), V(3.2f, 4.4f, 0.08f), Recess, 0.2f);
        b.CylinderRot(V(0f, y0 + 5.2f, fz - 1.04f), 1.6f, 0.08f, alongZ, Recess, 0.2f);
        b.Box(V(0f, y0 + 1.8f, fz - 1.1f), V(1.6f, 2f, 0.06f), GlowWindow, 0.2f, 1.6f);
        for (int k = -5; k <= 5; k++)
        {
            float angle = k * 15f;
            float rad = angle * Mathf.Deg2Rad;
            b.BoxRot(V(Mathf.Sin(rad) * 3.95f, spring + Mathf.Cos(rad) * 3.95f, fz - 0.98f), V(0.5f, 0.7f, 0.12f), Quaternion.Euler(0f, 0f, -angle), Gold, 0.6f, 0.3f);
        }

        // Drum, gold rings and window lights.
        b.Cylinder(V(0f, y0 + 10.5f, zc), 7.4f, 5f, TealDark, 0.4f);
        b.Cylinder(V(0f, y0 + 8.1f, zc), 7.7f, 0.3f, Gold, 0.7f, 0.5f);
        b.Cylinder(V(0f, y0 + 13.05f, zc), 7.7f, 0.3f, Gold, 0.7f, 0.5f);
        for (int i = 0; i < 12; i++)
        {
            float angle = i * 30f;
            float rad = angle * Mathf.Deg2Rad;
            var position = V(Mathf.Sin(rad) * 7.45f, y0 + 10.5f, zc + Mathf.Cos(rad) * 7.45f);
            b.BoxRot(position, V(0.9f, 2.2f, 0.15f), Quaternion.Euler(0f, angle, 0f), GlowWindow, 0.2f, 1.4f);
        }

        // Golden bands around the dome (the dome itself is an ellipsoid of height 17 and radius 7.5).
        float[] bandHeight = { 0.4f, 2f, 4.2f, 6.2f, 7.4f };
        for (int i = 0; i < bandHeight.Length; i++)
        {
            float h = bandHeight[i];
            float r = 7.5f * Mathf.Sqrt(Mathf.Max(0.01f, 1f - (h / 8.5f) * (h / 8.5f)));
            b.Cylinder(V(0f, y0 + 13f + h, zc), r + 0.07f, 0.16f, new Color(0.8f, 0.52f, 0.1f), 0.7f, 0.6f, 0.2f);
        }

        // Finial spire and lantern above the dome.
        b.Cylinder(V(0f, y0 + 21.3f, zc), 0.22f, 4.2f, Gold, 0.8f, 0.6f);
        b.Cylinder(V(0f, y0 + 21.3f, zc), 0.55f, 0.5f, Gold, 0.8f, 0.6f, 0.3f);

        // Corner cupolas on the roof.
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2)
            {
                float x = sx * 8.5f;
                float z = zc + sz * 8.5f;
                b.Cylinder(V(x, y0 + 9.4f, z), 1.5f, 2f, Teal, 0.4f);
                b.Sphere(V(x, y0 + 10.6f, z), V(3.2f, 3.6f, 3.2f), Gold, 0.8f, 0.6f);
                b.Cylinder(V(x, y0 + 12.6f, z), 0.06f, 1.2f, Gold, 0.8f, 0.6f);
            }
        }

        // Four golden minarets, the front pair taller.
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Minaret(b, sx * 12.8f, zc + sz * 9.5f, y0, sz < 0 ? 26f : 21f);
            }
        }

        b.Build("Shrine Static").transform.SetParent(parent, true);
    }

    /// <summary>One glowing layer of the pointed iwan arch: a box up to the spring line with a half cylinder on top.</summary>
    private static void Arch(MeshBatcher b, float spring, float baseY, float radius, float z, Color color, float emission)
    {
        float height = spring - baseY;
        b.Box(V(0f, baseY + height * 0.5f, z), V(radius * 2f, height, 0.08f), color, 0.4f, emission);
        b.CylinderRot(V(0f, spring, z), radius, 0.08f, Quaternion.Euler(90f, 0f, 0f), color, 0.4f, 0f, emission);
    }

    private static void Minaret(MeshBatcher b, float x, float z, float y0, float h)
    {
        b.Cylinder(V(x, y0 + 0.6f, z), 1.4f, 1.2f, SandDark, 0.2f);
        b.Cylinder(V(x, y0 + h * 0.36f, z), 1.05f, h * 0.72f, GoldBody, 0.7f, 0.6f, 0.15f);
        float[] teal = { 0.14f, 0.32f, 0.5f };
        for (int i = 0; i < teal.Length; i++)
        {
            b.Cylinder(V(x, y0 + h * teal[i], z), 1.18f, 0.5f, Teal, 0.45f);
        }
        float[] rings = { 0.2f, 0.38f, 0.56f };
        for (int i = 0; i < rings.Length; i++)
        {
            b.Cylinder(V(x, y0 + h * rings[i], z), 1.15f, 0.18f, Gold, 0.8f, 0.6f, 0.3f);
        }

        float yb = y0 + h * 0.72f;
        b.Cylinder(V(x, yb - 0.45f, z), 1.5f, 0.55f, Teal, 0.45f);
        b.Cylinder(V(x, yb, z), 1.95f, 0.4f, Gold, 0.8f, 0.6f, 0.3f);
        for (int i = 0; i < 14; i++)
        {
            float rad = i * (360f / 14f) * Mathf.Deg2Rad;
            b.Box(V(x + Mathf.Sin(rad) * 1.85f, yb + 0.55f, z + Mathf.Cos(rad) * 1.85f), V(0.1f, 0.7f, 0.1f), Gold, 0.8f, 0.3f);
        }
        b.Cylinder(V(x, yb + 0.95f, z), 1.9f, 0.1f, Teal, 0.45f);
        b.Cylinder(V(x, yb + 2f, z), 1f, 2.2f, TealDark, 0.4f);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            float rad = angle * Mathf.Deg2Rad;
            b.BoxRot(V(x + Mathf.Sin(rad) * 1.02f, yb + 2f, z + Mathf.Cos(rad) * 1.02f), V(0.35f, 1.2f, 0.08f), Quaternion.Euler(0f, angle, 0f), GlowWindow, 0.2f, 1.5f);
        }
        b.Cylinder(V(x, yb + 3.25f, z), 1.3f, 0.3f, Gold, 0.8f, 0.6f, 0.3f);
        b.Sphere(V(x, yb + 4.5f, z), V(2.1f, 3.2f, 2.1f), Gold, 0.85f, 0.6f, 0.25f);
        b.Cylinder(V(x, yb + 6.5f, z), 0.07f, 2.2f, Gold, 0.8f, 0.6f);
        b.Sphere(V(x, yb + 7.7f, z), V(0.45f, 0.45f, 0.45f), Gold, 0.9f, 0.6f, 0.8f);
    }

    private static void BuildAnimated(Transform parent, ShrineAnimator animator, float zc, float y0)
    {
        // Golden dome and its glowing finial orb.
        animator.domeMaterial = ProcKit.CreateMaterial(Gold, 0.85f, 0.7f, 0.3f);
        var dome = ProcKit.Primitive(PrimitiveType.Sphere, "Golden Dome", parent, V(0f, y0 + 13f, zc), new Vector3(15f, 17f, 15f), animator.domeMaterial);
        animator.dome = dome.transform;

        animator.finialMaterial = ProcKit.CreateMaterial(new Color(1f, 0.9f, 0.5f), 0.8f, 0.5f, 1f);
        var orb = ProcKit.Primitive(PrimitiveType.Sphere, "Finial Orb", parent, V(0f, y0 + 23.8f, zc), Vector3.one * 0.9f, animator.finialMaterial);
        animator.finial = orb.transform;

        // Halo of sun rays turning behind the dome.
        var rays = new GameObject("Sun Rays").transform;
        rays.SetParent(parent, false);
        rays.position = V(0f, y0 + 15f, zc + 9f);
        var rayMaterial = ProcKit.GetMaterial(new Color(1f, 0.85f, 0.4f), 0.1f, 0f, 0.9f);
        const int rayCount = 18;
        for (int i = 0; i < rayCount; i++)
        {
            var arm = new GameObject("Ray Arm").transform;
            arm.SetParent(rays, false);
            arm.localPosition = Vector3.zero;
            arm.localRotation = Quaternion.Euler(0f, 0f, i * (360f / rayCount));

            float length = i % 2 == 0 ? 9f : 5.5f;
            var ray = ProcKit.Primitive(PrimitiveType.Cube, "Ray", arm, Vector3.zero, new Vector3(0.5f, length, 0.15f), rayMaterial);
            ray.transform.localPosition = new Vector3(0f, 17f, 0f);
            ray.transform.localRotation = Quaternion.identity;
        }
        animator.rays = rays;

        // Pigeons circling the minarets.
        const int pigeonCount = 10;
        var birdMaterial = ProcKit.GetMaterial(new Color(0.92f, 0.92f, 0.9f), 0.2f);
        animator.pigeons = new Transform[pigeonCount];
        animator.leftWings = new Transform[pigeonCount];
        animator.rightWings = new Transform[pigeonCount];
        for (int i = 0; i < pigeonCount; i++)
        {
            var bird = new GameObject("Pigeon").transform;
            bird.SetParent(parent, false);
            bird.position = V(0f, y0 + 20f, zc);
            var body = ProcKit.Primitive(PrimitiveType.Cube, "Body", bird, bird.position, new Vector3(0.28f, 0.16f, 0.5f), birdMaterial);
            body.transform.localPosition = Vector3.zero;
            animator.pigeons[i] = bird;
            animator.leftWings[i] = Wing(bird, -1f, birdMaterial);
            animator.rightWings[i] = Wing(bird, 1f, birdMaterial);
        }
        animator.orbitCenter = V(0f, y0 + 20f, zc);

        // Rising golden sparkles.
        const int sparkleCount = 14;
        var sparkleMaterial = ProcKit.GetMaterial(new Color(1f, 0.85f, 0.4f), 0.1f, 0f, 1.6f);
        animator.sparkles = new Transform[sparkleCount];
        for (int i = 0; i < sparkleCount; i++)
        {
            var sparkle = ProcKit.Primitive(PrimitiveType.Sphere, "Sparkle", parent, V(0f, y0, zc), Vector3.zero, sparkleMaterial);
            animator.sparkles[i] = sparkle.transform;
        }
        animator.sparkleOrigin = V(0f, y0 + 1f, zc - 4f);
        animator.sparkleHeight = 26f;

        // Warm light on the facade so the portal reads as lit from the shrine.
        var lightObject = new GameObject("Shrine Glow");
        lightObject.transform.SetParent(parent, false);
        lightObject.transform.position = V(0f, y0 + 6f, zc - 22f);
        var glow = lightObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.82f, 0.5f);
        glow.range = 55f;
        glow.intensity = 1.4f;
        glow.shadows = LightShadows.None;
        animator.glowLight = glow;
    }

    private static Transform Wing(Transform bird, float side, Material material)
    {
        var pivot = new GameObject(side < 0f ? "Left Wing" : "Right Wing").transform;
        pivot.SetParent(bird, false);
        pivot.localPosition = new Vector3(side * 0.14f, 0f, 0f);

        var wing = ProcKit.Primitive(PrimitiveType.Cube, "Wing Blade", pivot, Vector3.zero, new Vector3(0.45f, 0.03f, 0.3f), material);
        wing.transform.localPosition = new Vector3(side * 0.22f, 0f, 0f);
        wing.transform.localRotation = Quaternion.identity;
        return pivot;
    }
}
