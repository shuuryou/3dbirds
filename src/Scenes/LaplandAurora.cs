using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Lapland;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// Lapland in the polar night. The sun has not been up for three weeks and nobody has missed it: there is a moon, a
/// fire, somebody at home in the cabin, and the whole sky to look at.
/// </summary>
public sealed class LaplandAurora : Scene
{
    const float IceLevel = -0.75f;

    static readonly Vector2 FireSpot = new(-8.6f, 4.2f);        // (x, z)
    static readonly Vector2 CabinSpot = new(12.2f, -2.5f);

    public override string Id => "lapland-aurora";
    public override string Name => "Lapland, northern lights";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new DivingFox()];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        ShapeGround(stage);
        RaiseFells(stage);
        Camp.Add(stage, FireSpot);
        BuildCabin(stage);
        PlantStatues(stage);
        PlantFarForest(stage);
        DressForeground(stage);
        VisitorLight.Add(stage, Hex(0xC8DCF4));
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 5.6f, 34), Target = new(0, 6.3f, 0), Fov = 39 };
        stage.Look = new Look
        {
            // A full moon, high behind our left shoulder. To the engine it is simply a weak, blue sun.
            SunDirection = new(-0.52f, 0.62f, 0.58f),
            SunColor = Hex(0xB4C8FF),
            SunPower = 0.46f,
            Zenith = Hex(0x0A1238),
            Horizon = Hex(0x23466E),
            GlowPower = 0,
            AmbientSky = Hex(0x6F8FD8),
            AmbientGround = Hex(0x7389C4),       // snow throws a lot of light back up
            AmbientPower = 0.17f,
            Fog = 0.0028f,
            Clouds = 0,
            Stars = 2.2f,
            Exposure = 0.95f,
            Aurora = new Aurora { Brightness = 0.6f },
        };
    }

    // ---- The land -----------------------------------------------------------------------------------------

    /// <summary>How surely a place is on the lake: 0 is land, 1 is ice. The shore wanders a little.</summary>
    static float OnLake(float x, float z)
    {
        float shore = (Noise(x * 0.12f + 3, z * 0.12f) - 0.5f) * 6;
        float nearShore = SmoothStep(-6.5f, -9.5f, z + shore + 0.006f * x * x);
        float farShore = SmoothStep(-66, -60, z + shore * 2);
        float left = SmoothStep(-46, -40, x + shore - z * 0.25f - 16);
        float right = SmoothStep(30, 24, x + shore + z * 0.12f);
        return nearShore * farShore * left * right;
    }

    static void ShapeGround(Stage stage)
    {
        stage.Ground = (x, z) =>
        {
            float drifts = Noise(x * 0.10f + 8, z * 0.13f) * 0.75f + Noise(x * 0.33f, z * 0.40f + 5) * 0.16f - 0.4f;
            float yard = SmoothStep(8, 5, Vector2.Distance(new(x, z), CabinSpot));
            float camp = SmoothStep(7, 4.5f, Vector2.Distance(new(x, z), FireSpot + new Vector2(-1, -1)));
            drifts *= 1 - 0.85f * MathF.Max(yard, camp);
            float fell = SmoothStep(-62, -165, z) * (7 + 9 * Noise(x * 0.012f + 2, z * 0.01f));
            float land = drifts + fell;

            // The wind keeps the ice bare, but leaves long, low ridges of snow on it.
            float ridges = Noise(x * 0.10f + z * 0.05f, z * 0.30f + 40);
            float lakeBed = IceLevel - 0.35f + 0.62f * SmoothStep(0.55f, 0.85f, ridges);
            return float.Lerp(land, lakeBed, OnLake(x, z));
        };
        Terrain.Add(stage, (_, _, normal) => Mix(Hex(0xA9BBE2), Hex(0xEEF3FD), normal.Y * 7 - 6));
        // Ice is water that holds still. Without any chop it is a perfect mirror.
        stage.Water = new Water(IceLevel, Hex(0x14304E), Chop: 0.02f);
        // On the ice nobody leaves anything. On land it is so cold and still that a trail lasts all night.
        stage.Footprints = new Footprints(stage, Hex(0xE2EAFA), lasts: 170, softness: (x, z) => 1 - OnLake(x, z));
    }

    /// <summary>The fells of Lapland are so old that they have been worn as round as loaves.</summary>
    static void RaiseFells(Stage stage)
    {
        Fell(stage, new(-62, -14, -300), new(150, 66, 90));
        Fell(stage, new(70, -14, -340), new(190, 52, 90));
        Fell(stage, new(190, -14, -260), new(110, 50, 70));
        Fell(stage, new(-220, -14, -280), new(110, 48, 70));
    }

    static void Fell(Stage stage, Vector3 at, Vector3 size)
    {
        float seed = stage.Between(0, 200);
        // Half a turn from left to right, and a quarter from the top to the foot: the front quarter of a ball.
        stage.Solid.AddSurface(40, 14,
            (u, v) =>
            {
                float across = u * 2 - 1;
                float down = v * MathF.PI / 2;
                float height = MathF.Pow(MathF.Max(1 - across * across, 0), 1.3f) * MathF.Cos(down);
                float worn = 0.90f + 0.20f * Noise(u * 7 + seed, v * 4);
                return at + new Vector3(across * size.X, height * size.Y * worn, MathF.Sin(down) * size.Z);
            },
            (u, v, _) =>
            {
                // Trees give up halfway; above that there is only snow and wind.
                float forest = SmoothStep(0.35f, 0.62f, v + 0.25f * Noise(u * 46 + seed, v * 12));
                return Mix(Hex(0xE6EEFC), Hex(0x8797BC), 0.75f * forest);
            });
    }

    // ---- Right: the cabin ---------------------------------------------------------------------------------

    static void BuildCabin(Stage stage)
    {
        LogCabin.Add(stage, stage.OnGround(CabinSpot.X, CabinSpot.Y), yaw: -20, stage.SideB);
        Storehouse.Add(stage, stage.OnGround(5.6f, -3.6f), yaw: 28, stage.SideB);
        Fence.Add(stage, new(9.4f, 5.2f), new(19.5f, 6.4f), Hex(0x6E5C50), snow: 0.24f, stage.SideB);
        SnowLantern.Add(stage, stage.OnGround(7.1f, 3.7f), scale: 1.05f);
        SnowLantern.Add(stage, stage.OnGround(-6.4f, 15.0f), scale: 0.95f, power: 4);
        GroundPerches.Add(stage, stage.SideB, minX: 3, maxX: 12.5f, minZ: 6.8f, maxZ: 10.2f, count: 14, gap: 1.0f);
    }

    // ---- Trees --------------------------------------------------------------------------------------------

    static void PlantStatues(Stage stage)
    {
        (float X, float Z, float Height, float Bend)[] left =
            [(-20.5f, 1.5f, 6.4f, 0.10f), (-18.6f, -6.5f, 8.2f, 0.04f), (-14.2f, -7.5f, 6.0f, 0.06f)];
        foreach (var (x, z, height, bend) in left)
            SnowLadenFir.Add(stage, stage.OnGround(x, z), height, bend, detail: 1, stage.SideA);

        (float X, float Z, float Height, float Bend)[] right =
        [
            (17.8f, -4.5f, 8.8f, 0.05f), (20.6f, 0.5f, 7.2f, 0.14f), (8.0f, -7.5f, 6.4f, 0.08f),
            (15.0f, -8.0f, 7.4f, 0.25f),
        ];
        foreach (var (x, z, height, bend) in right)
            SnowLadenFir.Add(stage, stage.OnGround(x, z), height, bend, detail: 1, stage.SideB);
    }

    static void PlantFarForest(Stage stage)
    {
        // On both sides of the lake, thinning out toward the middle.
        for (int i = 0; i < 120; i++)
        {
            float z = stage.Between(-66, -12);
            float side = i % 2 * 2 - 1;
            float x = side * stage.Between(17 - z * 0.22f, 34 - z * 0.75f);
            if (OnLake(x, z) > 0.05f) continue;
            SnowLadenFir.Add(stage, stage.OnGround(x, z), stage.Between(4.5f, 9.5f), stage.Between(0, 0.16f),
                detail: 0.5f);
        }
        for (int i = 0; i < 330; i++)           // the far shore and the lower slopes of the fell
        {
            float z = -72 - 95 * stage.Rng.NextSingle();
            // Trees keep each other company: only where the noise is high enough.
            float x = stage.Between(-85, 85) * (1 - z * 0.004f);
            if (Noise(x * 0.055f, z * 0.05f + 9) < 0.42f) continue;
            SnowLadenFir.Add(stage, stage.OnGround(x, z), stage.Between(3.5f, 9), stage.Between(0, 0.1f),
                detail: 0.3f);
        }
    }

    static void DressForeground(Stage stage)
    {
        // Young firs, hardly more than snowballs yet.
        (float X, float Z, float Height)[] young =
        [
            (-10.9f, 15.6f, 2.6f), (-9.4f, 17.2f, 1.2f), (-13.6f, 13.2f, 2.0f),
            (10.2f, 16.8f, 1.6f), (12.2f, 14.6f, 3.0f), (8.7f, 17.8f, 0.9f),
        ];
        foreach (var (x, z, height) in young)
            SnowLadenFir.Add(stage, stage.OnGround(x, z), height, stage.Between(0.05f, 0.2f));

        LeaveSkiTracks(stage);
        (float X, float Z)[] shrubs = [(-3.2f, 17.0f), (5.0f, 17.0f), (7.6f, 14.6f), (-16.5f, 9.4f), (15.8f, 9.6f),
            (1.8f, 4.2f), (-1.6f, -2.4f), (3.2f, -1.6f)];
        foreach (var (x, z) in shrubs)
            GrowDwarfBirch(stage, new(x, 0, z));
    }

    /// <summary>All that shows of a dwarf birch in winter is the tips of its twigs, white with frost.</summary>
    static void GrowDwarfBirch(Stage stage, Vector3 at)
    {
        const int twigs = 26;
        stage.Solid.Sway = 0.4f;
        for (int i = 0; i < twigs; i++)
        {
            var root = stage.OnGround(at.X + stage.Between(-0.7f, 0.7f), at.Z + stage.Between(-0.35f, 0.35f));
            var lean = (root - at) with { Y = 0 };
            var tip = root + lean * 0.35f + new Vector3(stage.Between(-0.12f, 0.12f), stage.Between(0.25f, 0.75f), 0);
            stage.Solid.Tube(root, tip, 0.013f, 0.010f, 3, Hex(0x6A5048), caps: false, endColor: Hex(0xD6E0F2));
        }
        stage.Solid.Sway = 0;
    }

    /// <summary>
    /// Somebody came over the lake on skis and went straight to the coffee. Two grooves, laid in short straight pieces.
    /// </summary>
    static void LeaveSkiTracks(Stage stage)
    {
        const int pieces = 32;
        const float skiWidth = 0.11f;               // meters
        const float halfTrack = 0.17f;              // from the middle to each ski
        Vector3[] route = [new(9, 0, 22), new(4.5f, 0, 15.5f), new(-0.5f, 0, 10.5f), new(-3.2f, 0, 6),
            new(-4.8f, 0, 1.5f), new(-7.6f, 0, -0.9f)];

        Vector2 OnTrack(int piece, int side)
        {
            float place = piece * (route.Length - 1f) / pieces;
            var ahead = PointOnCurve(route, place + 0.05f) - PointOnCurve(route, place - 0.05f);
            var sideways = Vector3.Normalize(new Vector3(ahead.Z, 0, -ahead.X));
            var spot = PointOnCurve(route, place) + sideways * (side * halfTrack);
            return new Vector2(spot.X, spot.Z);
        }

        foreach (int side in new[] { -1, 1 })
        {
            Vector2[] points = [.. Enumerable.Range(0, pieces + 1).Select(piece => OnTrack(piece, side))];
            OldTrail.AddLine(stage, points, PrintShape.Runner, skiWidth);
        }
    }

    static void InviteBirds(Stage stage)
    {
        stage.Track = (new(-14, 0, 13.6f), new(14, 0, 13.6f));
        stage.Residents = [(Crows.SiberianJay, 1)];
        stage.BirdCount = 26;
        stage.BirdSize = 0.6f;              // jays that fit on a window sill
        stage.Flight = new FlightPlan { MinHeight = 8.5f, MaxHeight = 10.5f, Depth = 1, Sway = 3,
            CloseVisitors = 4 };
    }
}
