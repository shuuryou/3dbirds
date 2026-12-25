using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Reunion;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Market;
using Birds3D.Species.Families;
using Birds3D.TimeOfDay;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// The square of an old town on the day before Christmas, at this very hour: the light is that of the real sun, and
/// the clock on the tower is right. The waxwings have come from the far north for one rowan tree.
/// </summary>
public sealed class ChristmasMarket : Scene
{
    // Colors of the canvas on the stalls
    static readonly Vector3 Red = Hex(0xB02E30);
    static readonly Vector3 FirGreen = Hex(0x2E6444);

    static readonly Vector3 TreeSpot = new(9.8f, -0.05f, -5.5f);
    static readonly Vector3 DrinksSpot = new(14.6f, 0, 2.6f);
    const float DrinksYaw = -48;            // degrees

    // One house on each side stands forward and looks across the square.
    static readonly Vector3 LeftHouse = new(-25.5f, 0, -9);
    static readonly Vector3 RightHouse = new(26.5f, 0, -8);
    const float SideHouseYaw = 52;          // degrees

    /// <summary>All the strings end just below the star. This one comes from the far side of the square.</summary>
    static readonly Vector3 TopOfTree = TreeSpot + BigTree.StarAbove - new Vector3(0, 0.62f, 0);
    static readonly StringOfBulbs LongString = new(
        GabledHouse.OnGableBeam(LeftHouse, SideHouseYaw, floors: 2, along: 1.4f), TopOfTree, sag: 2.1f);
    static readonly Vector3 CarouselSpot = new(0.6f, 0, -6.5f);

    public override string Id => "christmas-market";
    public override string Name => "Christmas market, right now";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new MarketReunion(LongString, DrinksSpot, DrinksYaw)];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        stage.WithoutShadows(() => LaySnow(stage));
        BuildLeftSide(stage);
        BuildRightSide(stage);
        BuildMiddle(stage);
        stage.WithShadowsByDay(() => BuildTown(stage));
        LightTheForeground(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 6.2f, 34), Target = new(0, 6.2f, 0), Fov = 38, Drift = 1.2f };
        stage.DayCycle = MarketHours.Create();
        // Falling snow is lit from below, by the whole square.
        var lights = stage.DayCycle.Lights;
        var inTheAir = lights.Add(new LightHours { DuskHeight = -0.5f, DawnHeight = -0.5f, Slowness = 5 });
        stage.Flakes = new Flakes(Count: 1600, Size: 0.036f, Fall: new(0.22f, -0.85f, 0.08f),
            Hex(0xF6EEE6), Glow: 0.42f, Switch: inTheAir);
    }

    /// <summary>
    /// Nobody switches on a whole market. One stall has its light on while the sun is still there, the next one finds
    /// that it will do for another while, and the man with the lamps comes last.
    /// </summary>
    /// <param name="sunHeight">Of the sun when it comes on, in degrees.</param>
    static void Lit(Stage stage, float sunHeight, Action build, float slowness = 0.03f)
    {
        var hours = new LightHours { DuskHeight = sunHeight, DawnHeight = sunHeight * 0.8f, Slowness = slowness };
        stage.OnSwitch(stage.DayCycle?.Lights.Add(hours), build);
    }

    // ---- The square ---------------------------------------------------------------------------------------

    static void LaySnow(Stage stage)
    {
        stage.Ground = (x, z) =>
        {
            float drifts = Noise(x * 0.14f + 5, z * 0.17f) * 0.22f + Noise(x * 0.5f, z * 0.6f + 9) * 0.06f - 0.14f;
            float isTrodden = Trodden(x, z);
            float bank = 0.55f * SmoothStep(12.5f, 16, z) * (0.5f + Noise(x * 0.3f, 4));     // shoveled toward us
            return drifts * (1 - 0.8f * isTrodden) - 0.05f * isTrodden + bank;
        };
        var fresh = Hex(0xEDF1FC);
        var inShade = Hex(0xA9B6E0);
        var trodden = Hex(0xB9B2B8);
        Terrain.Add(stage, (x, z, normal) =>
        {
            var snow = Mix(inShade, fresh, normal.Y * 7 - 6);
            float patches = 0.55f + 0.45f * Noise(x * 1.7f, z * 1.9f);
            return Mix(snow, trodden, 0.85f * Trodden(x, z) * patches);
        }, columns: 130, rows: 100);
        // Where the whole town has been walking, one guest more makes little difference.
        stage.Footprints = new Footprints(stage, Hex(0xE4E9F8), lasts: 85,
            softness: (x, z) => 1 - 0.65f * Trodden(x, z));
    }

    /// <summary>
    /// Where a whole town has been walking to and fro all day, 0..1: around the carousel, in front of the stalls, and
    /// from there to the houses. The front of the square is still fresh.
    /// </summary>
    static float Trodden(float x, float z)
    {
        float Around(Vector3 spot, float radius) =>
            SmoothStep(radius + 1.6f, radius, Vector2.Distance(new(x, z), new(spot.X, spot.Z)));

        float edge = 1.5f * (Noise(x * 0.5f, z * 0.5f + 20) - 0.5f);
        float street = SmoothStep(-10, -12.5f, z + edge);
        float fromPath = MathF.Abs(z + 1.4f - 0.05f * x + edge);
        float acrossSquare = SmoothStep(2.2f, 1.2f, fromPath) * SmoothStep(17, 13, MathF.Abs(x));
        return MathF.Max(MathF.Max(street, acrossSquare), Around(CarouselSpot, 4.2f));
    }

    // ---- Left: the rowan ----------------------------------------------------------------------------------

    static void BuildLeftSide(Stage stage)
    {
        Rowan.Add(stage, stage.OnGround(-14.2f, 2.8f), height: 8.2f, bunches: 62, stage.SideA);
        FrozenFountain.Add(stage, stage.OnGround(-5.4f, -0.6f), stage.SideA);
        Lit(stage, sunHeight: 2.6f, () =>
            MarketStall.Add(stage, stage.OnGround(-9.8f, -6.2f), yaw: 28, Goods.Gingerbread, Red,
                perches: null, power: 17));
        Lit(stage, sunHeight: -0.6f, () =>
            MarketStall.Add(stage, stage.OnGround(-17.6f, -5.6f), yaw: 42, Goods.Candles, FirGreen, perches: null));
        Snowman.Add(stage, stage.OnGround(-9.9f, 8), yaw: 14);
        Lit(stage, sunHeight: -3.1f, () =>
            StreetLamp.Add(stage, stage.OnGround(-12.3f, 4.2f), height: 3.5f, stage.SideA, power: 22));
        ParkBench.Add(stage, stage.OnGround(-13.2f, 6.3f), yaw: 16, Hex(0x6E4A34), stage.SideA);
        // Berries fall down, and somebody has to eat those as well.
        GroundPerches.Add(stage, stage.SideA, minX: -18.5f, maxX: -11, minZ: 7.4f, maxZ: 9.2f, count: 12, gap: 0.9f);
    }

    // ---- Right: the big tree ------------------------------------------------------------------------------

    static void BuildRightSide(Stage stage)
    {
        Lit(stage, sunHeight: 2.2f, () => BigTree.Add(stage, TreeSpot, stage.SideB));
        TreeStar.Add(stage, TreeSpot + BigTree.StarAbove);
        Lit(stage, sunHeight: 3.6f, () =>
            MarketStall.Add(stage, stage.OnGround(DrinksSpot.X, DrinksSpot.Z), DrinksYaw, Goods.HotDrinks, Red,
                stage.SideB, power: 20));
        Lit(stage, sunHeight: 1.2f, () =>
            MarketStall.Add(stage, stage.OnGround(17.8f, -6.4f), yaw: -40, Goods.Baubles, FirGreen, stage.SideB));

        // The light of all those little bulbs, as one lamp in front of the tree.
        Lit(stage, sunHeight: 2.2f, () => stage.Lamps.Add(
            new Lamp(TreeSpot + new Vector3(-2.6f, 7.0f, 6.5f), Hex(0xFFC27A), Power: 34, Reach: 14)));

        // From the top of the tree to the houses around the square.
        Lit(stage, sunHeight: -2.4f, () => LongString.Add(stage, stage.SideB, first: 0.65f, last: 0.78f));
        // The houses at the back are not quite in line. This string goes on behind the front of the nearest that the
        // second from the right can be, so it always reaches the wall.
        var backHouse = GabledHouse.OnGableBeam(new(23.8f, 0, -22.3f), yaw: 0, floors: 2, along: 0);
        Lit(stage, sunHeight: -2.9f, () =>
            new StringOfBulbs(TopOfTree, backHouse, sag: 0.9f)
                .Add(stage, stage.SideB, first: 0.09f, last: 0.25f));
        var rightHouse = GabledHouse.OnGableBeam(RightHouse, -SideHouseYaw, floors: 2, along: -2.6f);
        Lit(stage, sunHeight: -2.0f, () =>
            new StringOfBulbs(TopOfTree, rightHouse, sag: 1.1f)
                .Add(stage, stage.SideB, first: 0.13f, last: 0.60f));
    }

    // ---- The middle and the back --------------------------------------------------------------------------

    static void BuildMiddle(Stage stage)
    {
        Lit(stage, sunHeight: 1.8f, () =>
            Carousel.Add(stage, stage.OnGround(CarouselSpot.X, CarouselSpot.Z), freeSeats: [6], lampPower: 15));
        Lit(stage, sunHeight: -0.2f, () => ChristmasPyramid.Add(stage, stage.OnGround(-5.6f, -12.5f)));
        Lit(stage, sunHeight: 1.5f, () =>
            MarketStall.Add(stage, stage.OnGround(5.4f, -13), yaw: -6, Goods.Baubles, Red, perches: null));
        Lit(stage, sunHeight: 0.4f, () =>
            MarketStall.Add(stage, stage.OnGround(-12.2f, -14), yaw: 14, Goods.HotDrinks, Red, perches: null));
    }

    static void BuildTown(Stage stage)
    {
        stage.OnSwitch(stage.DayCycle?.Households.Floodlights, () => ChurchTower.Add(stage, new(-8.5f, 0, -44)));
        (float Width, int Floors, uint Plaster, uint Timber)[] houses =
        [
            (6.4f, 2, 0xD9C8A8, 0x5A3428), (5.2f, 3, 0xC8B49A, 0x3E2C2A), (7.0f, 2, 0xE2D2B4, 0x6A2E28),
            (5.6f, 2, 0xC9B6B0, 0x44302C), (6.6f, 2, 0xE0CDA4, 0x4C2E26), (5.0f, 3, 0xD0C2B4, 0x5E3A2C),
            (7.2f, 2, 0xDCC49C, 0x3C2A28), (5.8f, 3, 0xCDBBA6, 0x6A3430), (6.8f, 2, 0xE0D0B4, 0x4A2E28),
            (6.2f, 3, 0xC8B8A0, 0x56342A),
        ];
        float x = -34;
        foreach (var (width, floors, plaster, timber) in houses)
        {
            var at = new Vector3(x + width / 2, 0, -21 + stage.Between(-1.3f, 0.9f));
            GabledHouse.Add(stage, at, width, floors, Hex(plaster), Hex(timber), hasSnow: true,
                light: 0.5f);
            x += width + 0.7f;
        }
        // One on each side comes forward, so that the square has corners.
        GabledHouse.Add(stage, LeftHouse, 7, floors: 2, Hex(0xD8C6A2), Hex(0x4E3028), SideHouseYaw, hasSnow: true,
            light: 0.4f);
        GabledHouse.Add(stage, RightHouse, 7, floors: 2, Hex(0xCDB9A0), Hex(0x5E3230), -SideHouseYaw, hasSnow: true,
            light: 0.4f);
        Ridge.Add(stage, z: -170, height: 24, vary: 9, scale: 0.05f, Hex(0x39427A), top: Hex(0x7480B4));
    }

    // ---- The foreground -----------------------------------------------------------------------------------

    static void LightTheForeground(Stage stage)
    {
        // One lantern seems to be missing in this row. Or not: see Cameos/Reunion/OddLantern.cs.
        foreach (float x in new[] { 4.0f, 5.3f, 7.9f })
        {
            Lit(stage, sunHeight: -0.6f - 0.35f * x, () =>
                SnowLantern.Add(stage, stage.OnGround(x, 12.6f), scale: 0.95f, power: 0));
        }
        SellTrees(stage);
        LeaveToys(stage);
        // Nobody ever sees this one. It stands in for all the windows behind us.
        stage.OnSwitch(stage.DayCycle?.Households.Floodlights, () =>
        {
            stage.Lamps.Add(new Lamp(new(0, 10, 26), Hex(0xFFC890), Power: 175, Reach: 32));
            VisitorLight.Add(stage, Hex(0xFFE2C4));
        });
    }

    /// <summary>The last trees of the year, in the two corners nearest to us. Tomorrow they will be worth nothing.
    /// </summary>
    static void SellTrees(Stage stage)
    {
        (float X, float Z, float Height)[] trees =
        [
            (-13.6f, 12.4f, 2.6f), (-12.1f, 13.6f, 2.0f), (-11.0f, 12.6f, 1.6f),
            (13.9f, 12.6f, 2.5f), (12.6f, 13.8f, 1.8f), (14.8f, 11.0f, 2.0f),
        ];
        foreach (var (x, z, height) in trees)
            Conifer.Add(stage, stage.OnGround(x, z), height, snow: 0.5f, green: Hex(0x2C5A40));
    }

    /// <summary>The children have been called in. They will finish the second snowman tomorrow.</summary>
    static void LeaveToys(Stage stage)
    {
        var mesh = stage.Solid;
        var snow = Hex(0xEDF2FB);
        mesh.At(stage.OnGround(-5.9f, 13.4f), yawDegrees: 118, scale: 1.05f, () => Sledge.AddTo(mesh));
        int seed = stage.Rng.Next();
        mesh.Blob(stage.OnGround(-3.9f, 12.9f) + new Vector3(0, 0.40f, 0), new(0.56f, 0.50f, 0.55f), detail: 3,
            lumpiness: 0.02f, seed, _ => snow);
        mesh.Blob(stage.OnGround(-2.9f, 13.6f) + new Vector3(0, 0.22f, 0), new(0.31f, 0.29f, 0.30f), detail: 3,
            lumpiness: 0.02f, seed + 1, _ => snow);
    }

    static void InviteBirds(Stage stage)
    {
        stage.Track = (new(-18, 0, 11), new(18, 0, 11));
        stage.Residents = [(Waxwings.BohemianWaxwing, 1)];
        stage.BirdCount = 44;
        stage.LooseLeaves = new LooseLeaves([Hex(0xF2F6FF), Hex(0xDCE6FA)], Size: 0.045f, Drift: new(0.2f, -1.0f, 0.1f),
            PerTakeOff: 9);
        stage.Flight = new FlightPlan
        {
            MinHeight = 10.5f, MaxHeight = 13, Depth = 1, Sway = 3, MaxLoops = 1, LoopWidth = 9,
            CloseVisitors = 4,
        };
    }
}
