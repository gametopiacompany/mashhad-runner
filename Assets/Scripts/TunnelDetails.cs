using UnityEngine;

/// <summary>
/// Details of the underpass (tunnel) zone, called from EnvironmentFactory.Underpass:
///  - MiniLights: tiny glowing dots along both walls, across the ceiling and in the road, plus LED rails;
///  - the roadworks bay: in the middle underpass chunk the left wall opens into a 40 m excavation site with a pit,
///    sheet piling, shoring, ladder, excavator, workers, mixer, pipes, spoil heaps, floodlights, striped barriers with
///    blinking hazard lamps, cones and hanging warning signs.
/// Everything is outside the three lanes (x between -3.3 and 3.3), so gameplay is not affected.
/// </summary>
public static class TunnelDetails
{
    public const float BayStart = 52f;
    public const float BayEnd = 92f;

    private const float BayInner = -5.6f;
    private const float BayOuter = -16.4f;
    private const float PitInner = -9.5f;
    private const float PitOuter = -14.5f;
    private const float PitFloor = -2.8f;

    private static readonly Color Concrete = new Color(0.62f, 0.63f, 0.62f);
    private static readonly Color Steel = new Color(0.55f, 0.57f, 0.6f);
    private static readonly Color DarkSteel = new Color(0.3f, 0.32f, 0.35f);
    private static readonly Color Earth = new Color(0.36f, 0.26f, 0.18f);
    private static readonly Color EarthDark = new Color(0.22f, 0.16f, 0.12f);
    private static readonly Color Orange = new Color(0.95f, 0.45f, 0.08f);
    private static readonly Color Yellow = new Color(0.98f, 0.8f, 0.1f);
    private static readonly Color White = new Color(0.95f, 0.95f, 0.93f);
    private static readonly Color Red = new Color(0.85f, 0.15f, 0.12f);
    private static readonly Color Black = new Color(0.1f, 0.1f, 0.11f);
    private static readonly Color Amber = new Color(1f, 0.62f, 0.15f);

    private static Vector3 V(float x, float y, float z)
    {
        return new Vector3(x, y, z);
    }

    private static float Rand(int seed)
    {
        float v = Mathf.Sin(seed * 12.9898f) * 43758.5453f;
        return v - Mathf.Floor(v);
    }

    /// <summary>The middle chunk of every underpass holds the roadworks.</summary>
    public static bool IsWorksChunk(int s)
    {
        return RouteMap.ZoneAt(s) == RouteZone.Underpass && !RouteMap.IsZoneStart(s) && !RouteMap.IsZoneEnd(s + RouteMap.ChunkLength);
    }

    // ------------------------------------------------------------------ tiny lights

    public static void MiniLights(MeshBatcher b, int s, int e, bool works)
    {
        var warm = new Color(1f, 0.82f, 0.5f);
        var cool = new Color(0.55f, 0.85f, 1f);
        var amber = new Color(1f, 0.6f, 0.2f);
        var mint = new Color(0.5f, 1f, 0.85f);
        var rail = new Color(0.1f, 0.8f, 0.85f);
        float bz0 = s + BayStart;
        float bz1 = s + BayEnd;

        for (int side = -1; side <= 1; side += 2)
        {
            bool cut = works && side < 0;
            int i = 0;
            for (float z = s + 1f; z < e; z += 2.4f, i++)
            {
                if (cut && z > bz0 - 1f && z < bz1 + 1f) continue;
                float y1 = 2.2f + 0.3f * Mathf.Sin(i * 0.7f + side);
                float y2 = 5f + 0.35f * Mathf.Sin(i * 0.45f + 1f);
                b.Box(V(side * 4.66f, y1, z), V(0.06f, 0.06f, 0.06f), i % 3 == 0 ? cool : warm, 0.2f, 2.2f);
                b.Box(V(side * 4.66f, y2, z + 1.1f), V(0.06f, 0.06f, 0.06f), i % 4 == 0 ? amber : (i % 5 == 0 ? mint : warm), 0.2f, 2f);
            }

            if (cut)
            {
                b.Box(V(side * 4.66f, 1f, (s + bz0) * 0.5f), V(0.03f, 0.05f, bz0 - s), rail, 0.3f, 1.4f);
                b.Box(V(side * 4.66f, 1f, (bz1 + e) * 0.5f), V(0.03f, 0.05f, e - bz1), rail, 0.3f, 1.4f);
            }
            else
            {
                b.Box(V(side * 4.66f, 1f, (s + e) * 0.5f), V(0.03f, 0.05f, e - s), rail, 0.3f, 1.4f);
            }
        }

        for (float z = s + 1f; z < e; z += 3f)
        {
            for (int k = 0; k < 3; k++)
            {
                int seed = (int)z * 7 + k * 13;
                float x = (Rand(seed) - 0.5f) * 8.6f;
                float zz = z + Rand(seed + 1) * 2.6f;
                Color col = Rand(seed + 2) < 0.25f ? cool : (Rand(seed + 3) < 0.3f ? amber : warm);
                b.Box(V(x, 7.36f, zz), V(0.07f, 0.04f, 0.07f), col, 0.2f, 2f);
            }
        }

        float[] studX = { -3.3f, -1.1f, 1.1f, 3.3f };
        for (float z = s + 2f; z < e; z += 4f)
        {
            for (int k = 0; k < studX.Length; k++)
            {
                bool edge = k == 0 || k == studX.Length - 1;
                b.Box(V(studX[k], 0.045f, z), V(0.1f, 0.02f, 0.1f), edge ? amber : cool, 0.2f, 1.6f);
            }
        }
    }

    // ------------------------------------------------------------------ roadworks

    private static void Slab(MeshBatcher b, float z0, float z1)
    {
        b.Box(V(0f, -0.6f, (z0 + z1) * 0.5f), V(36f, 1f, z1 - z0), new Color(0.30f, 0.30f, 0.30f), 0.05f);
    }

    /// <summary>Ground of the works chunk: the ground opens into the pit next to the road.</summary>
    public static void Ground(MeshBatcher b, int s, int e)
    {
        var ground = new Color(0.30f, 0.30f, 0.30f);
        float bz0 = s + BayStart;
        float bz1 = s + BayEnd;
        float zc = (bz0 + bz1) * 0.5f;
        float len = bz1 - bz0;
        Slab(b, s, bz0);
        Slab(b, bz1, e);

        float eastW = 18f - PitInner;
        float eastC = (18f + PitInner) * 0.5f;
        b.Box(V(eastC, -0.6f, zc), V(eastW, 1f, len), ground, 0.05f);
        b.Box(V(eastC, -1.95f, zc), V(eastW, 1.7f, len), Earth, 0.02f);

        float westW = PitOuter + 18f;
        float westC = (-18f + PitOuter) * 0.5f;
        b.Box(V(westC, -0.6f, zc), V(westW, 1f, len), ground, 0.05f);
        b.Box(V(westC, -1.95f, zc), V(westW, 1.7f, len), Earth, 0.02f);

        float pitMid = (PitInner + PitOuter) * 0.5f;
        float pitW = PitInner - PitOuter;
        b.Box(V(pitMid, PitFloor - 0.1f, zc), V(pitW, 0.2f, len), EarthDark, 0.02f);
        b.Box(V(pitMid, -1.4f, bz0 - 0.1f), V(pitW, 2.8f, 0.2f), Earth, 0.02f);
        b.Box(V(pitMid, -1.4f, bz1 + 0.1f), V(pitW, 2.8f, 0.2f), Earth, 0.02f);
    }

    private static void Hanging(MeshBatcher b, string text, float z, Color board, Color ink, float cell)
    {
        float width = DotFont.Width(text, cell) + 0.8f;
        b.Box(V(0f, 6.5f, z), V(width, 1.3f, 0.2f), board, 0.3f, 0.5f);
        b.Box(V(-width * 0.4f, 7.1f, z), V(0.06f, 0.6f, 0.06f), Concrete, 0.4f);
        b.Box(V(width * 0.4f, 7.1f, z), V(0.06f, 0.6f, 0.06f), Concrete, 0.4f);
        DotFont.Draw(b, text, V(0f, 6.5f, z - 0.14f), cell, 0.06f, ink, 0.3f);
    }

    private static void Cone(MeshBatcher b, float x, float z, bool beacon, int index)
    {
        b.Box(V(x, 0.03f, z), V(0.5f, 0.06f, 0.5f), Black, 0.2f);
        b.Cylinder(V(x, 0.36f, z), 0.17f, 0.6f, new Color(1f, 0.4f, 0.05f), 0.3f, 0f, 0.15f);
        b.Cylinder(V(x, 0.42f, z), 0.19f, 0.1f, White, 0.4f, 0f, 0.5f);
        if (beacon)
        {
            b.BoxMat(V(x, 0.78f, z), V(0.16f, 0.16f, 0.16f), index % 2 == 0 ? TunnelFx.HazardA : TunnelFx.HazardB);
        }
    }

    private static void Worker(MeshBatcher b, Vector3 p, int index)
    {
        var pants = new Color(0.2f, 0.25f, 0.4f);
        var vest = new Color(0.98f, 0.55f, 0.1f);
        var skin = new Color(0.9f, 0.7f, 0.55f);
        Color helmet = index % 2 == 0 ? Yellow : White;
        b.Cylinder(p + V(-0.1f, 0.45f, 0f), 0.1f, 0.9f, pants, 0.1f);
        b.Cylinder(p + V(0.1f, 0.45f, 0f), 0.1f, 0.9f, pants, 0.1f);
        b.Cylinder(p + V(0f, 1.2f, 0f), 0.22f, 0.7f, vest, 0.2f, 0f, 0.35f);
        b.Box(p + V(0f, 1.2f, 0f), V(0.46f, 0.07f, 0.46f), White, 0.4f, 0.6f);
        b.Box(p + V(-0.3f, 1.2f, 0f), V(0.1f, 0.6f, 0.12f), vest, 0.2f);
        b.Box(p + V(0.3f, 1.2f, 0f), V(0.1f, 0.6f, 0.12f), vest, 0.2f);
        b.Sphere(p + V(0f, 1.72f, 0f), V(0.3f, 0.32f, 0.3f), skin, 0.1f);
        b.Sphere(p + V(0f, 1.84f, 0f), V(0.36f, 0.22f, 0.36f), helmet, 0.3f);
    }

    private static void Excavator(MeshBatcher b, float x, float z)
    {
        b.Box(V(x - 0.85f, 0.35f, z), V(0.6f, 0.7f, 3.6f), Black, 0.2f);
        b.Box(V(x + 0.85f, 0.35f, z), V(0.6f, 0.7f, 3.6f), Black, 0.2f);
        b.Box(V(x, 1.15f, z), V(2.1f, 0.9f, 2.6f), Yellow, 0.3f);
        b.Box(V(x, 1.2f, z + 1.4f), V(1.8f, 0.8f, 0.5f), DarkSteel, 0.3f);
        b.Box(V(x + 0.4f, 2f, z - 0.4f), V(1f, 1f, 1.1f), Yellow, 0.3f);
        b.Box(V(x + 0.4f, 2.05f, z - 0.97f), V(0.8f, 0.7f, 0.05f), new Color(0.35f, 0.55f, 0.7f), 0.8f, 0.2f);
        b.BoxMat(V(x + 0.4f, 2.62f, z - 0.4f), V(0.2f, 0.12f, 0.2f), TunnelFx.HazardA);

        Vector3 pivot = V(x - 0.7f, 1.7f, z - 0.2f);
        float boom = 3.4f;
        Vector3 boomDir = V(Mathf.Cos(140f * Mathf.Deg2Rad), Mathf.Sin(140f * Mathf.Deg2Rad), 0f);
        b.BoxRot(pivot + boomDir * (boom * 0.5f), V(boom, 0.35f, 0.4f), Quaternion.Euler(0f, 0f, 140f), Yellow, 0.3f);
        Vector3 elbow = pivot + boomDir * boom;
        float stick = 2.4f;
        Vector3 stickDir = V(Mathf.Cos(250f * Mathf.Deg2Rad), Mathf.Sin(250f * Mathf.Deg2Rad), 0f);
        b.BoxRot(elbow + stickDir * (stick * 0.5f), V(stick, 0.3f, 0.35f), Quaternion.Euler(0f, 0f, 250f), Yellow, 0.3f);
        Vector3 tip = elbow + stickDir * stick;
        b.BoxRot(tip + V(-0.2f, -0.2f, 0f), V(0.9f, 0.6f, 0.8f), Quaternion.Euler(0f, 0f, 200f), DarkSteel, 0.3f);
    }

    public static void Roadworks(MeshBatcher b, int s)
    {
        float bz0 = s + BayStart;
        float bz1 = s + BayEnd;
        float zc = (bz0 + bz1) * 0.5f;
        float len = bz1 - bz0;
        float shellMid = (BayInner + BayOuter) * 0.5f;
        float shellWidth = BayInner - BayOuter;
        float pitMid = (PitInner + PitOuter) * 0.5f;

        // Shell: back wall, end walls and roof of the bay.
        b.Box(V(BayOuter - 0.4f, 3.8f, zc), V(0.8f, 7.6f, len + 1.2f), Concrete, 0.15f);
        b.Box(V(shellMid, 3.8f, bz0 - 0.3f), V(shellWidth, 7.6f, 0.6f), Concrete, 0.15f);
        b.Box(V(shellMid, 3.8f, bz1 + 0.3f), V(shellWidth, 7.6f, 0.6f), Concrete, 0.15f);
        b.Box(V(shellMid - 0.4f, 7.8f, zc), V(shellWidth + 0.8f, 0.8f, len + 1.2f), new Color(0.5f, 0.5f, 0.52f), 0.1f);
        for (int k = 0; k < 4; k++)
        {
            float z = bz0 + 5f + k * 10f;
            b.Box(V(-8f, 7.35f, z), V(2.6f, 0.1f, 0.5f), new Color(0.85f, 0.92f, 1f), 0.2f, 2.2f);
            b.Box(V(-13f, 7.35f, z), V(2.6f, 0.1f, 0.5f), new Color(0.85f, 0.92f, 1f), 0.2f, 2.2f);
        }

        // Hazard stripes along the edge of the platform.
        int n = 0;
        for (float z = bz0; z < bz1; z += 0.8f, n++)
        {
            b.Box(V(-5.9f, -0.07f, z + 0.4f), V(0.4f, 0.02f, 0.4f), n % 2 == 0 ? Yellow : Black, 0.3f);
        }

        // Pit: sheet piling, ribs, shoring, ladder, glow and a pipe laid in the trench.
        b.Box(V(PitInner - 0.05f, -1.45f, zc), V(0.1f, 2.7f, len - 0.4f), Steel, 0.5f);
        b.Box(V(PitOuter + 0.05f, -1.45f, zc), V(0.1f, 2.7f, len - 0.4f), Steel, 0.5f);
        for (float z = bz0 + 1f; z < bz1 - 0.5f; z += 1f)
        {
            b.Box(V(PitInner - 0.1f, -1.45f, z), V(0.06f, 2.7f, 0.12f), DarkSteel, 0.4f);
            b.Box(V(PitOuter + 0.1f, -1.45f, z), V(0.06f, 2.7f, 0.12f), DarkSteel, 0.4f);
        }
        for (int k = 0; k < 5; k++)
        {
            float z = bz0 + 4f + k * 8f;
            b.Box(V(pitMid, -1f, z), V(PitInner - PitOuter, 0.22f, 0.22f), Orange, 0.4f);
            b.Box(V(pitMid, -2f, z), V(PitInner - PitOuter, 0.22f, 0.22f), Orange, 0.4f);
        }
        float ladderZ = bz0 + 2.7f;
        b.Box(V(PitInner - 0.15f, -1.25f, ladderZ - 0.35f), V(0.06f, 3f, 0.06f), Yellow, 0.3f);
        b.Box(V(PitInner - 0.15f, -1.25f, ladderZ + 0.35f), V(0.06f, 3f, 0.06f), Yellow, 0.3f);
        for (float y = -2.55f; y < 0.2f; y += 0.35f)
        {
            b.Box(V(PitInner - 0.15f, y, ladderZ), V(0.06f, 0.05f, 0.7f), Yellow, 0.3f);
        }
        b.Box(V(pitMid, PitFloor + 0.12f, zc), V(3.5f, 0.04f, len - 6f), Amber, 0.2f, 1.1f);
        b.CylinderRot(V(pitMid, PitFloor + 0.45f, zc), 0.35f, len - 4f, Quaternion.Euler(90f, 0f, 0f), new Color(0.45f, 0.46f, 0.48f), 0.4f);
        b.Sphere(V(pitMid - 0.8f, PitFloor + 0.2f, bz0 + 14f), V(1.8f, 0.9f, 1.6f), EarthDark, 0.02f);
        b.Sphere(V(pitMid + 0.7f, PitFloor + 0.2f, bz1 - 10f), V(1.4f, 0.7f, 1.2f), EarthDark, 0.02f);

        // Platform: spoil heaps, concrete pipes, planks, barrels, mixer.
        b.Sphere(V(-8.4f, -0.1f, bz1 - 6f), V(3.2f, 1.6f, 3f), Earth, 0.02f);
        b.Sphere(V(-7.2f, -0.1f, bz1 - 9.5f), V(2f, 1f, 2f), Earth, 0.02f);
        var pipe = new Color(0.7f, 0.7f, 0.68f);
        Quaternion alongZ = Quaternion.Euler(90f, 0f, 0f);
        b.CylinderRot(V(-6.5f, 0.35f, bz0 + 12f), 0.35f, 5f, alongZ, pipe, 0.2f);
        b.CylinderRot(V(-7.3f, 0.35f, bz0 + 12f), 0.35f, 5f, alongZ, pipe, 0.2f);
        b.CylinderRot(V(-6.9f, 0.95f, bz0 + 12f), 0.35f, 5f, alongZ, pipe, 0.2f);
        b.Box(V(-6.8f, 0.15f, bz0 + 19f), V(1.6f, 0.3f, 0.5f), new Color(0.55f, 0.4f, 0.25f), 0.1f);
        b.Box(V(-6.8f, 0.45f, bz0 + 19f), V(1.5f, 0.25f, 0.5f), new Color(0.6f, 0.45f, 0.28f), 0.1f);
        for (int k = 0; k < 3; k++)
        {
            b.Cylinder(V(-5.9f, 0.45f, bz1 - 1.5f - k * 0.9f), 0.3f, 0.9f, k % 2 == 0 ? Orange : White, 0.3f);
        }
        float mz = bz1 - 4f;
        b.Box(V(-6.6f, 0.4f, mz), V(1.2f, 0.8f, 1f), DarkSteel, 0.3f);
        b.Sphere(V(-6.6f, 1.2f, mz), V(1.3f, 1.4f, 1.3f), Orange, 0.3f);
        b.Cylinder(V(-6.6f, 0.15f, mz - 0.6f), 0.15f, 0.3f, Black, 0.2f);

        Excavator(b, -7.2f, bz0 + 24f);

        Worker(b, V(-8.6f, -0.1f, bz0 + 16f), 0);
        Worker(b, V(-8.4f, -0.1f, bz0 + 31f), 1);
        Worker(b, V(-6.2f, -0.1f, bz0 + 21f), 2);
        Worker(b, V(-7.8f, -0.1f, bz1 - 12f), 3);
        b.BoxMat(V(-8.9f, 0.3f, bz1 - 12.5f), V(0.18f, 0.18f, 0.18f), TunnelFx.Weld);

        // Floodlights on poles.
        for (int k = 0; k < 2; k++)
        {
            float z = k == 0 ? bz0 + 3f : bz1 - 3f;
            b.Box(V(-6f, 2.3f, z), V(0.12f, 4.6f, 0.12f), Steel, 0.5f);
            b.Box(V(-6f, 4.8f, z), V(0.9f, 0.5f, 0.25f), new Color(0.9f, 0.95f, 1f), 0.3f, 3f);
            b.BoxMat(V(-6f, 5.2f, z), V(0.2f, 0.16f, 0.2f), k == 0 ? TunnelFx.HazardA : TunnelFx.HazardB);
        }

        // Barrier along the opening, with alternating hazard lamps.
        int index = 0;
        for (float z = bz0 - 2f; z < bz1 + 2f; z += 2.4f, index++)
        {
            bool even = index % 2 == 0;
            b.Box(V(-4.3f, 0.95f, z), V(0.1f, 0.25f, 2.2f), even ? Red : White, 0.3f);
            b.Box(V(-4.3f, 0.55f, z), V(0.1f, 0.25f, 2.2f), even ? White : Red, 0.3f);
            b.Box(V(-4.3f, 0.5f, z - 1.15f), V(0.12f, 1f, 0.1f), Steel, 0.4f);
            if (even)
            {
                b.BoxMat(V(-4.3f, 1.25f, z), V(0.22f, 0.22f, 0.22f), (index / 2) % 2 == 0 ? TunnelFx.HazardA : TunnelFx.HazardB);
            }
        }

        // Cone taper before the bay.
        for (int i = 0; i < 9; i++)
        {
            float z = s + 26f + i * 2.6f;
            if (z > bz0 - 1.5f) break;
            Cone(b, -3.8f, z, i % 3 == 0, i / 3);
        }

        // Warning signs hanging from the ceiling.
        Hanging(b, "ROAD WORK", s + 20f, new Color(1f, 0.7f, 0.05f), Black, 0.1f);
        Hanging(b, "SLOW", bz0 - 8f, new Color(1f, 0.7f, 0.05f), Black, 0.14f);
    }
}
