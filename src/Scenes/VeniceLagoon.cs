using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Honeymoon;
using Birds3D.Cameos.Plane;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Venice;
using Birds3D.Species.Families;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// Venice, eleven in the morning, and a fresh breeze from the sea. The coffee is on the table, the washing is on the
/// line, and every mooring pole is taken.
/// </summary>
public sealed class VeniceLagoon : Scene
{
    const float WaterLevel = -0.9f;         // meters below the street
    const float CanalSlant = 0.27f;         // how far the side canal moves to the left with every meter back
    const float CanalYaw = 15;              // the same in degrees, for the houses along it

    static readonly Vector3 Ochre = Hex(0xD9A262);
    static readonly Vector3 Terracotta = Hex(0xC9683F);
    static readonly Vector3 Rose = Hex(0xDB8F80);
    static readonly Vector3 Cream = Hex(0xEBCF9C);
    static readonly Vector3 OxBlood = Hex(0xB04E3A);
    static readonly Vector3 Geranium = Hex(0xD8324A);
    static readonly Vector3 Leaves = Hex(0x4E7A3A);

    static readonly Embankment Terrace = new(_ => -48, z => -12.6f + (z - 4) * CanalSlant, Front: 4, Back: -42);
    static readonly Embankment FarBank = new(z => -7.9f + (z - 4) * CanalSlant, LagoonShore, Front: 3.4f, Back: -84);
    static readonly Embankment GardenQuay = new(_ => 16.6f, _ => 48, Front: 0.6f, Back: -34);
    static readonly Embankment OurQuay = new(_ => -40, _ => 40, Front: 36, Back: 14.7f);
    static readonly Embankment[] City = [Terrace, FarBank, GardenQuay, OurQuay];

    public override string Id => "venice-lagoon";
    public override string Name => "Venice, a breezy morning";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new HoneymoonGondola()];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        stage.Airway = new Airway();
        FillTheLagoon(stage);
        foreach (var bank in City)
            bank.Build(stage, WaterLevel);
        BuildNearHouses(stage);
        BuildCanal(stage);
        LayTheTables(stage);
        LandingStage.Add(stage, WaterLevel);
        PlantPots(stage);
        MarkTheChannel(stage);
        BuildDistance(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 6.6f, 34), Target = new(0, 4.6f, 0) };
        stage.Look = new Look
        {
            SunDirection = new(0.52f, 0.66f, 0.54f),        // late morning, over our right shoulder
            SunColor = Hex(0xFFF0D0),
            SunPower = 2.9f,
            Zenith = Hex(0x1D72D8),
            Horizon = Hex(0xCFEAF7),
            Glow = Hex(0xFFEBC4),
            GlowPower = 0.20f,
            AmbientSky = Hex(0x9CC8EE),
            AmbientGround = Hex(0xB59A80),
            AmbientPower = 0.72f,
            Fog = 0.0021f,
            Clouds = 0.36f,
        };
    }

    /// <summary>X of the shore on the lagoon side: it runs back and to the right, so that we see the fronts.</summary>
    static float LagoonShore(float z) => -1.0f + MathF.Max(0, -10 - z) * 0.30f;

    static void FillTheLagoon(Stage stage)
    {
        // For the birds: almost everywhere the height of the street, also over the water, which keeps them from flying
        // into the quay walls. Only where the gondolas go it dips down to the water, on a ramp of air.
        stage.Ground = (_, z) =>
            WaterLevel * Mathematics.SmoothStep(5.2f, 8.2f, z) * Mathematics.SmoothStep(14.6f, 12.2f, z);
        stage.Water = new Water(WaterLevel, Hex(0x1F9C96), Chop: 0.62f, ReflectsWorld: true);
    }

    // ---- Left: the cafe on the canal ----------------------------------------------------------------------

    static void BuildNearHouses(Stage stage)
    {
        Palazzo.Add(stage, new(-19.0f, 0, -4.1f), CanalYaw, new PalazzoStyle
        {
            Width = 7.4f, Floors = 3, Plaster = Terracotta, GrandWindows = 3, Awning = Hex(0xB23A34),
        }, stage.SideA);
        Palazzo.Add(stage, new(-26.4f, 0, -2.2f), CanalYaw, new PalazzoStyle
        {
            Width = 7.6f, Floors = 2, Plaster = Cream,
        });
        Palazzo.Add(stage, new(-6.6f, 0, -6.9f), CanalYaw, new PalazzoStyle
        {
            Width = 7.4f, Floors = 2, Plaster = Ochre, GrandWindows = 3, HasRoofTerrace = true,
        }, stage.SideA);
    }

    /// <summary>The bridge in front, the wash above, and a house at the end where the canal turns.</summary>
    static void BuildCanal(Stage stage)
    {
        var parapet = StoneBridge.Add(stage, new(-14.6f, 0, 0.2f), length: 6.8f, rise: 1.6f, WaterLevel);
        parapet.AddPerches(stage.SideA, gap: 1.1f);

        // Both ends are just inside the walls of the houses on either side.
        WashingLine.AddBetween(stage, new(-16.14f, 6.6f, -7.55f), new(-10.86f, 6.8f, -8.65f), bareEnds: 0.59f);
        WashingLine.AddBetween(stage, new(-16.94f, 9.2f, -10.58f), new(-11.47f, 8.6f, -10.92f), bareEnds: 0.69f);

        var plain = new PalazzoStyle { IsDetailed = false, Width = 8, Floors = 3 };
        Palazzo.Add(stage, new(-23.6f, 0, -15.5f), CanalYaw, plain with { Plaster = Rose });
        Palazzo.Add(stage, new(-9.8f, 0, -18.5f), CanalYaw, plain with { Plaster = OxBlood });
        Palazzo.Add(stage, new(-19.5f, WaterLevel, -31), CanalYaw, plain with { Plaster = Cream, Width = 11,
            Floors = 4 });

        var place = Matrix4x4.CreateRotationY(0.27f + MathF.PI)
            * Matrix4x4.CreateTranslation(-14.9f, WaterLevel, -9.5f);
        Matrix4x4 Pose(float time) => Gondola.Nod(place, time, character: 5);
        stage.Props.Add(new Prop(Gondola.BuildHull(), Pose, SurfaceKind.Glossy));
        stage.Props.Add(new Prop(Gondola.BuildCover(), Pose));
    }

    static void LayTheTables(Stage stage)
    {
        var green = Hex(0x3E8A68);
        (float X, float Z, bool HasParasol)[] tables =
        [
            (-18.4f, 2.0f, true), (-15.4f, 2.3f, false), (-16.9f, -0.6f, true), (-20.3f, -0.4f, false),
            (-6.0f, 1.6f, true), (-3.0f, 1.2f, false), (-4.6f, -1.6f, true),
        ];
        foreach (var (x, z, hasParasol) in tables)
        {
            if (hasParasol)
                CafeParasol.Add(stage, new(x + 0.2f, 0, z - 0.85f), stage.Between(-12, 12), Hex(0xF7EFDC),
                    Hex(0xE0693C));
            CafeTable.Add(stage, new(x, 0, z), stage.Between(-25, 25), green, stage.SideA);
        }
        GroundPerches.Add(stage, stage.SideA, minX: -19, maxX: -14.2f, minZ: -1, maxZ: 3.5f, count: 10, gap: 1.2f);
        GroundPerches.Add(stage, stage.SideA, minX: -7.6f, maxX: -1.4f, minZ: -3, maxZ: 3.0f, count: 11, gap: 1.2f);

        var blue = Hex(0x2C5FA3);
        foreach (float x in new[] { -17.2f, -14.0f, -6.7f, -3.9f, -1.4f })
        {
            MooringPole.Add(stage, new(x, WaterLevel, 5.1f + stage.Between(-0.2f, 0.3f)), stage.Between(2.3f, 2.8f),
                blue, Hex(0xF4EEDF), new(stage.Between(-0.12f, 0.12f), stage.Between(-0.05f, 0.08f)), stage.SideA);
        }
    }

    // ---- Right, in front, and far away --------------------------------------------------------------------

    /// <summary>A pink house with a walled garden, and pots of geraniums wherever a gull has left some room.</summary>
    static void PlantPots(Stage stage)
    {
        WallInGarden(stage);
        Palazzo.Add(stage, new(24.4f, 0, -9.5f), -26, new PalazzoStyle
        {
            Width = 9, Floors = 2, Plaster = Rose, GrandWindows = 4, HasRoofTerrace = true,
        }, stage.SideB);
        GroundPerches.Add(stage, stage.SideB, minX: 6.8f, maxX: 16.4f, minZ: -3.9f, maxZ: -1.9f, count: 9, gap: 1.2f);
        GroundPerches.Add(stage, stage.SideB, minX: 17, maxX: 20, minZ: -6, maxZ: 0, count: 6, gap: 1.2f);

        (float X, float Z, float Size)[] pots =
        [
            (-10.6f, 15.5f, 0.36f), (-9.7f, 15.8f, 0.27f), (9.9f, 15.4f, 0.38f), (10.7f, 15.7f, 0.28f),
            (17.3f, -0.1f, 0.34f), (-13.4f, 3.2f, 0.32f), (-7.4f, 2.7f, 0.32f), (-1.5f, 2.8f, 0.30f),
        ];
        foreach (var (x, z, size) in pots)
            FlowerBox.AddPot(stage, new(x, 0, z), size, Geranium, Leaves);
        PlaceBollard(stage, new(-7.4f, 0, 15.15f), stage.SideA);
        PlaceBollard(stage, new(7.2f, 0, 15.15f), stage.SideB);
        GroundPerches.Add(stage, stage.SideA, minX: -8.5f, maxX: -3, minZ: 15.1f, maxZ: 16.3f, count: 4, gap: 1.6f);
        GroundPerches.Add(stage, stage.SideB, minX: 3, maxX: 8.8f, minZ: 15.1f, maxZ: 16.3f, count: 4, gap: 1.6f);
    }

    /// <summary>Cast iron, with a coil of rope that nobody has needed for years.</summary>
    static void PlaceBollard(Stage stage, Vector3 at, List<Perch> perches)
    {
        var iron = Hex(0x33383C);
        var rope = Hex(0xC8B083);
        Vector3 Up(float y) => at + new Vector3(0, y, 0);
        stage.Solid.Tube(at, Up(0.07f), 0.24f, 0.22f, 12, iron);
        stage.Solid.Tube(Up(0.07f), Up(0.42f), 0.13f, 0.12f, 12, iron);
        stage.Solid.Ball(Up(0.46f), new(0.21f, 0.11f, 0.21f), detail: 2, iron);
        perches.Add(new Perch(Up(0.565f), Vector3.UnitY) { IsPrized = true });
        const int pieces = 60;
        Vector3 OnCoil(int piece)
        {
            float turns = piece / 20f;
            return at + Mathematics.OnCircle(turns * MathF.Tau, 0.40f - 0.03f * turns, 0.035f + 0.05f * turns)
                + new Vector3(0.75f, 0, 0.35f);
        }
        for (int i = 0; i < pieces; i++)
            stage.Solid.Tube(OnCoil(i), OnCoil(i + 1), 0.033f, 0.033f, 5, rope, caps: false);
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0.75f, 0, 0.35f), new(0.55f, 0.3f, 0.55f)));
    }

    static void WallInGarden(Stage stage)
    {
        const float wallZ = -10.5f;
        stage.Solid.Box(new(19.2f, 1.1f, wallZ), new(5.0f, 2.2f, 0.4f), Hex(0xB8705A));
        stage.Solid.Box(new(19.2f, 2.26f, wallZ), new(5.2f, 0.16f, 0.6f), Hex(0xEDE6D8));
        stage.Solid.Box(new(16.9f, 1.1f, wallZ - 9), new(0.4f, 2.2f, 18), Hex(0xB8705A));
        stage.Solid.Box(new(16.9f, 2.26f, wallZ - 9), new(0.6f, 0.16f, 18), Hex(0xEDE6D8));
        Bougainvillea.Add(stage, new(16.9f, 2.3f, wallZ + 0.2f), new(20.6f, 2.3f, wallZ + 0.2f), drop: 1.7f,
            count: 950);
        Bougainvillea.Add(stage, new(16.7f, 2.3f, wallZ - 9), new(16.7f, 2.3f, wallZ), drop: 1.3f, count: 900);
        for (float x = 17.6f; x < 21.5f; x += 1.2f)
            stage.SideB.Add(new Perch(new(x, 2.34f, wallZ), Vector3.UnitY));
        Vector3[] greens = [Hex(0x4C7A3E), Hex(0x5B8A48), Hex(0x3F6C3A)];
        LeafTree.Add(stage, new(19.4f, 0, -14.5f), height: 6.4f, greens, perches: null, spread: 0.30f, heaps: 9);
        LeafTree.Add(stage, new(18.6f, 0, -21), height: 7.5f, greens, perches: null, spread: 0.26f, heaps: 8);
    }

    static void MarkTheChannel(Stage stage)
    {
        Lagoon.DriveDolphin(stage, new(4.4f, WaterLevel, -13), height: 2.4f, stage.SideB);
        Lagoon.DriveDolphin(stage, new(10.5f, WaterLevel, -24), height: 2.4f, perches: null);
        Lagoon.DriveDolphin(stage, new(15.5f, WaterLevel, -40), height: 2.4f, perches: null);
    }

    static void BuildDistance(Stage stage)
    {
        var plain = new PalazzoStyle { IsDetailed = false };
        (float Z, float Width, int Floors, Vector3 Plaster)[] street =
        [
            (-24, 7, 2, Rose), (-34, 8, 3, Ochre), (-45, 8, 2, Terracotta), (-57, 9, 3, Cream), (-71, 9, 2, OxBlood),
        ];
        foreach (var (z, width, floors, plaster) in street)
        {
            Palazzo.Add(stage, new(LagoonShore(z) - 1.6f - width / 2, 0, z), yaw: 20,
                plain with { Width = width, Floors = floors, Plaster = plaster });
        }
        ChurchIsland.Add(stage, new(38, WaterLevel, -118), yaw: -14);
        Lagoon.RaiseHorizon(stage, WaterLevel);
        Lagoon.RunWaterBus(stage, WaterLevel);
        Lagoon.SetSails(stage, WaterLevel);
        // Nobody flies that far back, and every obstacle costs time for every bird.
        stage.Obstacles.RemoveAll(obstacle => obstacle.Center.Z < -13);
    }

    static void InviteBirds(Stage stage)
    {
        stage.Track = (new(-21, WaterLevel, 10.4f), new(21, WaterLevel, 10.4f));
        stage.Residents = [(Gulls.YellowLeggedGull, 3), (Gulls.BlackHeadedGull, 2)];
        stage.BirdCount = 26;
        stage.BirdSize = 0.6f;
        stage.Flight = new FlightPlan { MinHeight = 7.5f, MaxHeight = 10.5f, Depth = 3, Sway = 3, MaxLoops = 1,
            LoopWidth = 11, CloseVisitors = 4 };
    }
}
