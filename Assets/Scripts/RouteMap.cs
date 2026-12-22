using UnityEngine;

public enum RouteZone
{
    Brt,
    Underpass,
    Metro,
    RingRoad
}

/// <summary>Colours, fog and sun settings of one route zone. Blended while the runner travels between zones.</summary>
public struct Atmosphere
{
    public Color fog;
    public Color ambientSky;
    public Color ambientEquator;
    public Color ambientGround;
    public Color sunColor;
    public float fogStart;
    public float fogEnd;
    public float sunIntensity;

    public static Atmosphere Lerp(Atmosphere a, Atmosphere b, float t)
    {
        return new Atmosphere
        {
            fog = Color.Lerp(a.fog, b.fog, t),
            ambientSky = Color.Lerp(a.ambientSky, b.ambientSky, t),
            ambientEquator = Color.Lerp(a.ambientEquator, b.ambientEquator, t),
            ambientGround = Color.Lerp(a.ambientGround, b.ambientGround, t),
            sunColor = Color.Lerp(a.sunColor, b.sunColor, t),
            fogStart = Mathf.Lerp(a.fogStart, b.fogStart, t),
            fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, t),
            sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t)
        };
    }
}

/// <summary>
/// Describes the endless route as a repeating cycle of zones, one environment chunk (160 m) at a time.
/// Every zone keeps the same road width, lane count and run speed, so passing from one zone to the next
/// never changes the controls: only scenery, light and fog change.
/// The Imam Reza shrine stands above the portal where the BRT section ends and the underpass begins.
/// The cycle is 6 + 3 + 6 + 6 chunks (3360 m), so every zone boundary is a multiple of 160 m and of the 96 m street
/// segments of the corridor builder (3360 m is 35 segments, the BRT section is 10).
/// </summary>
public static class RouteMap
{
    public const int ChunkLength = 160;

    /// <summary>All zones share one three-lane road. Lane counts per zone are a design decision still open.</summary>
    public const int LaneCount = 3;

    /// <summary>The contract lists three environments, the GDD draft four. Set to false to drop the metro zone.</summary>
    public static readonly bool IncludeMetro = true;

    /// <summary>Number of 160 m chunks of the metro zone (longer than the underpass so the station feels like a place).</summary>
    private const int MetroChunks = 6;

    private static readonly RouteZone[] Cycle = BuildCycle();

    private static RouteZone[] BuildCycle()
    {
        var list = new System.Collections.Generic.List<RouteZone>();
        for (int i = 0; i < 6; i++) list.Add(RouteZone.Brt);
        for (int i = 0; i < 3; i++) list.Add(RouteZone.Underpass);
        if (IncludeMetro)
        {
            for (int i = 0; i < MetroChunks; i++) list.Add(RouteZone.Metro);
        }
        for (int i = 0; i < 6; i++) list.Add(RouteZone.RingRoad);
        return list.ToArray();
    }

    private static int ChunkIndex(float z)
    {
        return Mathf.Max(0, Mathf.FloorToInt(z / ChunkLength));
    }

    public static RouteZone ZoneAt(float z)
    {
        return Cycle[ChunkIndex(z) % Cycle.Length];
    }

    /// <summary>True when the chunk that begins at <paramref name="startZ"/> is the first of its zone.</summary>
    public static bool IsZoneStart(int startZ)
    {
        int index = ChunkIndex(startZ);
        return index == 0 || Cycle[index % Cycle.Length] != Cycle[(index - 1) % Cycle.Length];
    }

    /// <summary>True when the chunk that ends at <paramref name="endZ"/> is the last of its zone.</summary>
    public static bool IsZoneEnd(int endZ)
    {
        int index = Mathf.Max(1, Mathf.FloorToInt((float)endZ / ChunkLength));
        return Cycle[index % Cycle.Length] != Cycle[(index - 1) % Cycle.Length];
    }

    public static RouteZone ZoneAfter(int endZ)
    {
        int index = Mathf.Max(1, Mathf.FloorToInt((float)endZ / ChunkLength));
        return Cycle[index % Cycle.Length];
    }

    /// <summary>The shrine stands over the portal at the start of every underpass.</summary>
    public static bool HasShrine(int startZ)
    {
        return ZoneAt(startZ) == RouteZone.Underpass && IsZoneStart(startZ);
    }

    /// <summary>Z of the next shrine portal at or after the chunk following <paramref name="z"/>, or -1.</summary>
    public static int NextPortalZ(float z)
    {
        int first = ChunkIndex(z) + 1;
        for (int i = 0; i < Cycle.Length * 2; i++)
        {
            int portal = (first + i) * ChunkLength;
            if (HasShrine(portal))
            {
                return portal;
            }
        }
        return -1;
    }

    /// <summary>Distance in metres to the nearest zone boundary within the margin, or a large number.</summary>
    public static float DistanceToBoundary(float z)
    {
        int near = Mathf.RoundToInt(z / ChunkLength);
        float best = float.MaxValue;
        for (int i = near - 1; i <= near + 1; i++)
        {
            if (i <= 0 || Cycle[i % Cycle.Length] == Cycle[(i - 1) % Cycle.Length])
            {
                continue;
            }
            best = Mathf.Min(best, Mathf.Abs(z - i * ChunkLength));
        }
        return best;
    }

    /// <summary>Obstacles are kept away from zone transitions so the change of scenery is never a trap.</summary>
    public static bool IsTransitionSafe(float z)
    {
        return DistanceToBoundary(z) < 14f;
    }

    public static string Name(RouteZone zone)
    {
        switch (zone)
        {
            case RouteZone.Brt: return "BRT";
            case RouteZone.Underpass: return "UNDERPASS";
            case RouteZone.Metro: return "METRO";
            default: return "RING ROAD";
        }
    }

    public static Atmosphere Profile(RouteZone zone)
    {
        switch (zone)
        {
            case RouteZone.Underpass:
                return new Atmosphere
                {
                    fog = new Color(0.07f, 0.09f, 0.13f),
                    ambientSky = new Color(0.36f, 0.38f, 0.46f),
                    ambientEquator = new Color(0.30f, 0.31f, 0.37f),
                    ambientGround = new Color(0.16f, 0.16f, 0.18f),
                    sunColor = new Color(0.9f, 0.92f, 1f),
                    fogStart = 30f, fogEnd = 150f, sunIntensity = 0.2f
                };
            case RouteZone.Metro:
                // A lit station hall: bright cool-white ambient, a light fog so the far end stays readable, and a
                // neutral fill from the sun light. MashhadMetroLights adds warm point lights along the ceiling.
                return new Atmosphere
                {
                    fog = new Color(0.27f, 0.31f, 0.37f),
                    ambientSky = new Color(0.64f, 0.68f, 0.74f),
                    ambientEquator = new Color(0.58f, 0.61f, 0.64f),
                    ambientGround = new Color(0.36f, 0.37f, 0.40f),
                    sunColor = new Color(1f, 0.97f, 0.92f),
                    fogStart = 50f, fogEnd = 210f, sunIntensity = 0.45f
                };
            case RouteZone.RingRoad:
                return new Atmosphere
                {
                    fog = new Color(0.72f, 0.80f, 0.88f),
                    ambientSky = new Color(0.55f, 0.66f, 0.88f),
                    ambientEquator = new Color(0.72f, 0.70f, 0.66f),
                    ambientGround = new Color(0.36f, 0.32f, 0.28f),
                    sunColor = new Color(1f, 0.93f, 0.80f),
                    fogStart = 55f, fogEnd = 200f, sunIntensity = 0.95f
                };
            default:
                return new Atmosphere
                {
                    fog = new Color(0.60f, 0.80f, 0.96f),
                    ambientSky = new Color(0.55f, 0.68f, 0.92f),
                    ambientEquator = new Color(0.74f, 0.74f, 0.72f),
                    ambientGround = new Color(0.42f, 0.38f, 0.32f),
                    sunColor = new Color(1f, 0.95f, 0.84f),
                    fogStart = 62f, fogEnd = 175f, sunIntensity = 1f
                };
        }
    }
}
