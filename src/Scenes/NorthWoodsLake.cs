using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Moose;
using Birds3D.Cameos.Plane;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.NorthWoods;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// A lake in the Canadian woods, early in October. Down here it is still blue and cold, and on the far shore the sun
/// has just found the first maples. It is so quiet that one can hear a goose think.
/// </summary>
public sealed class NorthWoodsLake : Scene
{
    static readonly Vector3 Granite = Hex(0xA39C94);
    static readonly Vector3 PinkGranite = Hex(0xB09284);
    static readonly Vector3 Moss = Hex(0x74803E);
    static readonly Vector3 FallenLeaves = Hex(0xB8692E);
    static readonly Vector3 GrayWood = Hex(0x8C8074);
    static readonly Vector3 Sedge = Hex(0xB08A48);

    static readonly Vector2 CabinSpot = new(-18.2f, -11.5f);        // (x, z)
    static readonly Vector2 LodgeSpot = new(14.2f, -8.5f);

    public override string Id => "north-woods-lake";
    public override string Name => "The lake in the north woods, October morning";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new FerryMoose()];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        stage.Airway = new Airway();
        ShapeGround(stage);
        BuildLeftShore(stage);
        BuildRightShore(stage);
        DressOurShore(stage);
        stage.WithoutShadows(() => stage.WithoutHiddenSides(() => FarShore.Plant(stage, FarEdge)));
        // The ground comes last, because much of it is behind the trees, and what is hidden costs almost nothing. Nor
        // does anybody miss its shadow: that would fall on itself.
        stage.WithoutShadows(() =>
        {
            CoverGround(stage);
            FarShore.RaiseBlueHills(stage);
        });
        LiftMist(stage);
        LetLeavesFall(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 5.1f, 34), Target = new(0, 4.7f, 0), Drift = 1.2f };
        stage.Look = new Look
        {
            SunDirection = new(0.62f, 0.17f, 0.70f),        // behind us to the right, and hardly up
            SunColor = Hex(0xFFAE60),
            SunPower = 3.3f,
            // Starts at the tips of the trees; after three minutes it has almost reached the water over there.
            Daybreak = new Daybreak(Height: 13, Sinks: 0.030f, Softness: 3.5f),
            Zenith = Hex(0x2F73BE),
            Horizon = Hex(0xD6DEE4),
            Glow = Hex(0xFFC890),
            GlowPower = 0.25f,
            AmbientSky = Hex(0x92B0CA),
            AmbientGround = Hex(0x6A7470),
            AmbientPower = 0.86f,
            Exposure = 0.80f,
            Fog = 0.0017f,
            Mist = 0.42f,
            MistHeight = 2.6f,
            Clouds = 0.25f,
        };
    }

    // ---- The land -----------------------------------------------------------------------------------------

    static float FarEdge(float x) => -57 + 5 * MathF.Sin(x * 0.055f + 1) + 2.5f * MathF.Sin(x * 0.17f);

    /// <summary>
    /// How surely a place is dry: 0 is lake, 1 is land. The far shore, the bank with the cabin, the point with the
    /// maple, and the beach on which we stand.
    /// </summary>
    static float OnLand(float x, float z)
    {
        float ragged = (Noise(x * 0.23f + 5, z * 0.23f) - 0.5f) * 3 + (Noise(x * 0.8f, z * 0.8f + 3) - 0.5f) * 0.8f;
        float far = SmoothStep(1.5f, -1.5f, z - FarEdge(x));
        float cabinBank = SmoothStep(1.15f, 0.85f,
            new Vector2((x + 27) / 13.5f, (z + 11) / 13).Length() + ragged * 0.04f);
        float point = SmoothStep(1.15f, 0.85f, new Vector2((x - 27) / 11, (z + 5) / 13).Length() + ragged * 0.04f);
        float ours = SmoothStep(16.6f, 18.4f, z + ragged * 0.7f + 0.016f * x * x);
        return MathF.Max(MathF.Max(far, cabinBank), MathF.Max(point, ours));
    }

    static void ShapeGround(Stage stage)
    {
        // The area is the whole lake. It tells the mirror where to stop, so that it does not draw what nobody will see.
        stage.Water = new Water(Level: 0, Hex(0x123A40), Chop: 0.07f, ReflectsWorld: true, Sheen: 0.46f,
            Area: (new(-110, -72), new(110, 19)));
        stage.Ground = (x, z) =>
        {
            float bed = -1.5f - 0.8f * SmoothStep(14, 2, z);
            float land = 0.45f + 0.55f * Noise(x * 0.21f + 5, z * 0.21f);
            float behindCabin = 1.6f * SmoothStep(-17, -27, x) + 1.4f * SmoothStep(20, 30, x);
            float hills = SmoothStep(-62, -150, z) * (9 + 13 * Noise(x * 0.013f + 2, z * 0.010f));
            return float.Lerp(bed, land + behindCabin * SmoothStep(-40, -25, z) + hills, OnLand(x, z));
        };
    }

    static void CoverGround(Stage stage) =>
        Terrain.Add(stage, (x, z, normal) => GroundColor(stage, x, z, normal), skipBelow: -1);

    static Vector3 GroundColor(Stage stage, float x, float z, Vector3 normal)
    {
        float height = stage.Ground(x, z);
        float grain = 0.85f + 0.3f * Noise(x * 2.1f, z * 2.1f);
        var rock = Mix(Granite, PinkGranite, Noise(x * 0.3f, z * 0.3f + 9)) * grain;
        float leafy = Noise(x * 0.55f + 20, z * 0.55f);
        var soil = Mix(Moss, FallenLeaves, SmoothStep(0.35f, 0.65f, leafy));
        // Moss and leaves lie where it is level and dry. Along the water the granite is bare, and here and there it
        // comes up like the back of a whale: there is not much soil on the Canadian Shield.
        float outcrop = SmoothStep(0.56f, 0.68f, Noise(x * 0.34f + 52, z * 0.62f + 11));
        float covered = 0.85f * SmoothStep(0.36f, 0.70f, height + 0.35f * (Noise(x * 0.9f, z * 0.9f) - 0.5f))
            * SmoothStep(0.72f, 0.9f, normal.Y) * (1 - outcrop);
        return Mix(rock, soil, covered);
    }

    // ---- Left: the cabin and the jetty --------------------------------------------------------------------

    static void BuildLeftShore(Stage stage)
    {
        Jetty.Add(stage, from: new(-16.0f, 0.62f, -6.7f), to: new(-6.0f, 0.62f, -4.5f), width: 1.5f, GrayWood,
            stage.SideA);
        Canoe.Add(stage, new(-7.6f, 0, -3.3f), yaw: 78, Hex(0xC2261C));
        LogCabin.Add(stage, stage.OnGround(CabinSpot.X, CabinSpot.Y), yaw: 24, perches: null, snow: 0,
            foundation: 0.75f);
        (float X, float Z, float Height)[] spruces =
        [
            (-23.5f, -9, 13), (-14.6f, -17, 11.5f), (-22.5f, -17.5f, 15), (-18.4f, -19, 12.5f), (-27, -13, 14),
            (-29.5f, -20, 15.5f), (-20.8f, -3.2f, 5.5f), (-25, -24, 14),
        ];
        foreach (var (x, z, height) in spruces)
            Conifer.Add(stage, stage.OnGround(x, z), height, snow: 0, green: Hex(0x26443A));
        AutumnTree.Add(stage, stage.OnGround(-24.5f, -2.5f), height: 9, tufts: 1300, AutumnTree.BirchGold,
            spread: 0.26f, isBirch: true, lean: new(1.4f, 0.6f));
        AddBoulders(stage, stage.SideA,
            (-16.6f, 1.2f, 1.7f), (-14.4f, 3.2f, 1.0f), (-19.3f, 3.6f, 1.5f), (-13.6f, -1.6f, 0.7f));
    }

    // ---- Right: the maple, and the beaver -----------------------------------------------------------------

    static void BuildRightShore(Stage stage)
    {
        AutumnTree.Add(stage, stage.OnGround(20.6f, -5), height: 11.5f, tufts: 6500, AutumnTree.MapleRed,
            spread: 0.36f, lean: new(-1.6f, 1.2f));
        AutumnTree.Add(stage, stage.OnGround(18.4f, -12.5f), height: 9.5f, tufts: 1300, AutumnTree.BirchGold,
            spread: 0.24f, isBirch: true, lean: new(-1.8f, 0));
        AutumnTree.Add(stage, stage.OnGround(24, -13), height: 11, tufts: 1100, AutumnTree.MapleRed, spread: 0.34f);
        foreach (var (x, z, height) in new[] { (22.4f, -18, 14f), (27.5f, -9, 15f), (26, -20, 13f), (30f, -15, 15f) })
            Conifer.Add(stage, stage.OnGround(x, z), height, snow: 0, green: Hex(0x26443A));
        BeaverLodge.Add(stage, new(LodgeSpot.X, 0, LodgeSpot.Y), radius: 2.7f, sticks: 340, stage.SideB);
        BeaverLodge.AddStump(stage, stage.OnGround(17.6f, -4.5f), height: 1.35f, radius: 0.36f);
        AddBoulders(stage, stage.SideB,
            (16.4f, 0.6f, 1.6f), (18.6f, 3.4f, 2.0f), (15.2f, 3.3f, 0.9f), (14.2f, 13.6f, 1.1f), (9.6f, -6.0f, 0.8f));
    }

    static void AddBoulders(Stage stage, List<Perch> perches, params (float X, float Z, float Size)[] boulders)
    {
        foreach (var (x, z, size) in boulders)
        {
            var radii = new Vector3(size * stage.Between(1.0f, 1.3f), size * 0.72f, size);
            var color = Mix(Granite, PinkGranite, stage.Rng.NextSingle());
            float height = MathF.Max(stage.Ground(x, z), 0) + size * 0.12f;
            Rock.Add(stage, new(x, height, z), radii, color, perches, perchTries: 5);
        }
    }

    // ---- In front -----------------------------------------------------------------------------------------

    static void DressOurShore(Stage stage)
    {
        foreach (var (x, z, size) in new[] { (-9.8f, 17.2f, 0.9f), (-8.0f, 18.2f, 0.5f), (8.6f, 17.6f, 0.85f),
            (2.8f, 18.4f, 0.35f), (-3.6f, 17.8f, 0.45f) })
        {
            var color = Mix(Granite, PinkGranite, stage.Rng.NextSingle());
            stage.WithoutHiddenSides(() =>
                Rock.Add(stage, stage.OnGround(x, z), new Vector3(1.25f, 0.7f, 1) * size, color));
        }
        for (int i = 0; i < 70; i++)            // sedge, thick in the corners and open in the middle
        {
            float x = stage.Between(-13, 13);
            if (stage.Rng.NextSingle() > 0.08f + SmoothStep(3, 10, MathF.Abs(x))) continue;
            float z = stage.Between(15.4f, 19.5f);
            if (stage.Ground(x, z) < -0.35f) continue;
            Reeds.Add(stage, new(x, 0, z), count: 34, height: 0.95f, Sedge.Jitter(stage.Rng, 0.15f), spread: 0.45f,
                width: 0.028f);
        }
        foreach (var (x, z, size) in new[] { (-11.2f, 19.2f, 0.62f), (-9.0f, 19.8f, 0.42f), (10.6f, 18.8f, 0.60f),
            (12.4f, 17.6f, 0.75f), (5.9f, 20.2f, 0.34f), (-4.6f, 20.4f, 0.30f) })
        {
            AddBlueberryBush(stage, stage.OnGround(x, z), size);
        }
        WaterLily.Add(stage, new(-8.4f, 0, 13.2f), radius: 2.6f, pads: 46, flowerShare: 0.10f);
        WaterLily.Add(stage, new(8.2f, 0, 14.2f), radius: 1.8f, pads: 26, flowerShare: 0.12f);
        stage.WithoutShadows(() => StrewLeaves(stage));        // they lie flat, and nobody would see it
    }

    /// <summary>Knee-high, and in October as red as any maple.</summary>
    static void AddBlueberryBush(Stage stage, Vector3 at, float size)
    {
        var middle = at + new Vector3(0, size * 0.55f, 0);
        for (int i = 0; i < 9; i++)
        {
            var twig = OnCircle(i * 2.4f, size * 0.7f, size * stage.Between(0.7f, 1.2f));
            stage.Solid.Tube(at, at + twig, 0.014f, 0.006f, 4, Hex(0x4A332C), caps: false);
        }
        Blossom.AddCloud(stage, middle, new Vector3(1.15f, 0.65f, 1) * size, tufts: 190, size: 0.055f, crown: at,
            depth: 0.6f, AutumnTree.MapleRed);
    }

    /// <summary>Red and gold on the granite, and some of them on the water, where they stay until it freezes.</summary>
    static void StrewLeaves(Stage stage)
    {
        for (int i = 0; i < 1700; i++)
        {
            float x = stage.Between(-14, 14);
            float z = stage.Between(11, 26);
            float ground = stage.Ground(x, z);
            bool floats = ground < 0;
            if (floats && stage.Rng.NextSingle() < 0.80f) continue;
            var colors = stage.Rng.NextSingle() < 0.65f ? AutumnTree.MapleRed : AutumnTree.BirchGold;
            var spot = new Vector3(x, MathF.Max(ground, 0) + 0.015f, z);
            AddLeaf(stage, spot, colors[stage.Rng.Next(4)]);
        }
    }

    /// <summary>A maple leaf has five points, and lying on the ground that is all one sees of it.</summary>
    static void AddLeaf(Stage stage, Vector3 at, Vector3 color)
    {
        float size = stage.Between(0.08f, 0.17f);
        float turn = stage.Between(0, MathF.Tau);
        for (int i = 0; i < 5; i++)
        {
            // Each point is a triangle that begins just behind the middle of the leaf, so that the five overlap there.
            float angle = turn + (i - 2) * 0.95f;
            float length = size * (i == 2 ? 1.15f : i is 0 or 4 ? 0.7f : 1);
            stage.Solid.Tri(at + OnCircle(angle - 1.9f, size * 0.26f), at + OnCircle(angle + 1.9f, size * 0.26f),
                at + OnCircle(angle, length, 0.01f), color.Jitter(stage.Rng, 0.1f));
        }
    }

    // ---- Air and birds ------------------------------------------------------------------------------------

    /// <summary>The water is warmer than the air this morning, so it smokes.</summary>
    static void LiftMist(Stage stage)
    {
        (float X, float Z, float Width, float Height)[] banks =
        [
            (-14, -44, 26, 2.6f), (22, -40, 24, 2.2f), (2, -31, 20, 1.7f), (-22, -25, 13, 1.5f), (16, -21, 12, 1.2f),
            (-3, -17, 10, 0.9f),
        ];
        foreach (var (x, z, width, height) in banks)
        {
            // As deep as it is high. A bank that is much deeper would end on the water in a hard line.
            stage.MistBanks.Add(new MistBank(new(x, height * 0.95f, z), new(width, height, height), Hex(0xC9D6E2),
                Opacity: 0.55f));
        }
    }

    static void LetLeavesFall(Stage stage)
    {
        stage.Flakes = new Flakes(Count: 34, Size: 0.10f, Fall: new(-0.35f, -0.55f, 0.1f), Hex(0xE0662A), Leaf: true);
        stage.LooseLeaves = new LooseLeaves(AutumnTree.MapleRed, Size: 0.11f, Drift: new(-0.4f, -0.7f, 0.2f),
            PerTakeOff: 16);
    }

    static void InviteBirds(Stage stage)
    {
        var besideCanoe = (new Vector2(-7.6f, -3.3f), 3.2f);
        WaterPerches.Add(stage, stage.SideA, minX: -13.5f, maxX: -2.6f, minZ: -1.6f, maxZ: 11.5f, count: 34, gap: 1.75f,
            besideCanoe);
        WaterPerches.Add(stage, stage.SideB, minX: 2.6f, maxX: 13.5f, minZ: -4, maxZ: 11.5f, count: 38, gap: 1.75f);
        stage.Residents = [(Geese.CanadaGoose, 1)];
        stage.BirdCount = 19;
        stage.BirdSize = 0.75f;             // beside a moose a goose is small
        stage.Flight = new FlightPlan
        {
            MinHeight = 13.8f,
            MaxHeight = 14.8f,
            Depth = -13,
            Sway = 2,
            FlyPast = 35,
            MinRest = 20,
            MaxRest = 30,
        };
        stage.Loners.Add(new LoonOnTheLake(stage, middle: new(5, 0, -15), reach: new(4.5f, 3.5f),
            new Random(stage.Rng.Next())));
    }
}
