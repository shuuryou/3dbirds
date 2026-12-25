using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Plane;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Farmyard;
using Birds3D.Species.Families;
using Birds3D.TimeOfDay;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// A farm in summer, at this very hour: the barn stands open, the wash is out, and the sparrows are having breakfast
/// with the hens. They call it breakfast all day.
/// </summary>
public sealed class SummerFarmyard : Scene
{
    const float WheatHeight = 0.95f;

    static readonly Vector3 Meadow = Hex(0x55803A);
    static readonly Vector3 MeadowLight = Hex(0x7C9A48);
    static readonly Vector3 Wheat = Hex(0xCFA24A);
    static readonly Vector3 Dust = Hex(0xBFA27A);
    static readonly Vector3 GrayWood = Hex(0x85735F);

    public override string Id => "summer-farmyard";
    public override string Name => "The farmyard in summer, right now";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new HuntingCat()];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        stage.Airway = new Airway();
        ShapeGround(stage);
        RaiseHills(stage);
        PlantFarTrees(stage);
        SowWheat(stage);
        LetTheCowsOut(stage);
        BuildFarm(stage);
        HangOutTheWash(stage);
        KeepChickens(stage);
        GrowMeadowFlowers(stage);
        LightTheNight(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 5.2f, 33), Target = new(0, 4.5f, 0) };
        stage.DayCycle = FarmyardHours.Create();
    }

    // ---- The land -----------------------------------------------------------------------------------------

    /// <summary>The cart track leaves the yard between the barn and the wheat; this is its X at a given Z.</summary>
    static float TrackCenter(float z) => -2.2f + MathF.Sin((z + 6) * 0.075f) * 3.2f - z * 0.03f;

    /// <summary>How surely a place is in the wheat field: 0 is outside, 1 inside.</summary>
    static float InWheat(float x, float z)
    {
        float besideTrack = SmoothStep(1.6f, 2.2f, x - TrackCenter(z));
        return besideTrack * SmoothStep(-14.2f, -14.9f, z) * SmoothStep(-58, -56, z);
    }

    static void ShapeGround(Stage stage)
    {
        stage.Ground = (x, z) =>
        {
            float bumps = (Noise(x * 0.13f + 4, z * 0.13f) - 0.5f) * 0.35f;
            float rise = SmoothStep(-8, -100, z) * (7 + 7 * Noise(x * 0.016f + 9, z * 0.014f));
            float leftHill = SmoothStep(-20, -80, z) * SmoothStep(10, -60, x) * 5;
            return bumps + rise + leftHill + WheatHeight * InWheat(x, z);
        };
        Terrain.Add(stage, (x, z, _) => GroundColor(x, z));
        stage.Footprints = new Footprints(stage, Dust, lasts: 120, softness: (x, z) => 0.8f * BareEarth(x, z));
    }

    /// <summary>Bare earth where everybody walks: in front of the barn, and along the track.</summary>
    static float BareEarth(float x, float z)
    {
        float yard = SmoothStep(9.5f, 6, new Vector2((x + 9) * 0.75f, (z - 3.4f) * 1.6f).Length());
        float track = SmoothStep(1.9f, 0.6f, MathF.Abs(x - TrackCenter(z))) * SmoothStep(4, 0, z);
        return MathF.Max(yard, 0.85f * track);
    }

    static Vector3 GroundColor(float x, float z)
    {
        var grass = Mix(Meadow, MeadowLight, 0.75f * Noise(x * 0.35f, z * 0.35f) + 0.25f * Noise(x * 1.9f, z * 1.9f));
        if (z < -56)
        {
            // Far fields, each with its own crop.
            float field = Noise(MathF.Floor(x / 24 + z * 0.01f) * 3.7f, MathF.Floor(z / 26) * 5.3f);
            grass = Mix(grass, field > 0.6f ? Wheat : Hex(0x86A05A), 0.65f);
        }

        float worn = BareEarth(x, z) * (0.75f + 0.25f * Noise(x * 1.3f, z * 1.3f));
        var ground = Mix(grass, Dust, worn);
        return Mix(ground, Wheat * (0.9f + 0.2f * Noise(x * 0.8f, z * 0.8f)), InWheat(x, z));
    }

    static void RaiseHills(Stage stage)
    {
        Ridge.Add(stage, z: -230, height: 30, vary: 13, scale: 0.07f, Hex(0x5F86A0), top: Hex(0x7C9DB2));
        Ridge.Add(stage, z: -165, height: 19, vary: 6, scale: 0.12f, Hex(0x557A52), top: Hex(0x6C8E5C));
    }

    static void PlantFarTrees(Stage stage)
    {
        Vector3[] greens = [Hex(0x4B7338), Hex(0x5A8440), Hex(0x3F6636)];
        for (int i = 0; i < 26; i++)            // the hedgerow behind the fields
        {
            float x = -75 + i * 6.2f + stage.Between(-2, 2);
            float z = stage.Between(-72, -61);
            LeafTree.Add(stage, stage.OnGround(x, z), stage.Between(5, 9), greens, perches: null,
                spread: 0.28f, heaps: 6);
        }
        for (int i = 0; i < 9; i++)             // poplars along the road
        {
            float x = 12 + i * 5.5f;
            LeafTree.Add(stage, stage.OnGround(x, -84), stage.Between(10, 13), greens, perches: null,
                spread: 0.05f, heaps: 8);
        }
        // Nobody flies that far back, and every obstacle costs time for every bird.
        stage.Obstacles.Clear();
    }

    /// <summary>
    /// The field itself is only a raised, golden piece of ground. The stalks along its edge, and a thin scatter of
    /// ears on top, make the eye believe that it is wheat all the way.
    /// </summary>
    static void SowWheat(Stage stage)
    {
        for (int i = 0; i < 5200; i++)
        {
            bool isEdge = i % 4 == 0;
            float z = isEdge ? -14.4f - stage.Between(0, 0.7f) : -15 - 30 * MathF.Pow(stage.Rng.NextSingle(), 1.6f);
            bool isBesideTrack = i % 9 == 1;
            float x = TrackCenter(z) + 1.9f + stage.Between(0, isBesideTrack ? 0.5f : 34 - z * 0.55f);
            float ground = stage.Ground(x, z) - WheatHeight * InWheat(x, z);
            AddStalk(stage, new Vector3(x, ground, z), stage.Between(1.0f, 1.3f));
        }
        var scarecrowSpot = stage.OnGround(9.2f, -17.5f) - new Vector3(0, WheatHeight, 0);
        Scarecrow.Add(stage, scarecrowSpot, yaw: -12, coat: Hex(0x4E5F7E), stage.SideB);
    }

    /// <summary>The foot stays put and the ear bows: each corner has its own share of the wind.</summary>
    static void AddStalk(Stage stage, Vector3 foot, float height)
    {
        var color = Wheat.Jitter(stage.Rng, 0.16f);
        var top = foot + new Vector3(stage.Between(-0.12f, 0.16f), height, stage.Between(-0.05f, 0.15f));
        var halfWidth = new Vector3(0.035f, 0, 0);
        var windy = new Vector2(2.2f, 0);
        stage.Solid.Raw(foot - halfWidth, Vector3.Zero, color * 0.8f, default);
        stage.Solid.Raw(foot + halfWidth, Vector3.Zero, color * 0.8f, default);
        stage.Solid.Raw(top, Vector3.Zero, color * 1.1f, windy);
        var ear = new Vector3(0.05f, 0, 0);
        stage.Solid.Raw(top - ear - new Vector3(0, 0.22f, 0), Vector3.Zero, color, windy);
        stage.Solid.Raw(top + ear - new Vector3(0, 0.22f, 0), Vector3.Zero, color, windy);
        stage.Solid.Raw(top + new Vector3(0.03f, 0.05f, 0), Vector3.Zero, color * 1.1f, windy);
    }

    static void LetTheCowsOut(Stage stage)
    {
        (float X, float Z, float Yaw)[] cows = [(-6.6f, -21, 70), (-9.4f, -27, -110), (-7.2f, -38, 95), (-13, -46, 60)];
        foreach (var (x, z, yaw) in cows)
            Cow.Add(stage, stage.OnGround(x, z), yaw);
    }

    // ---- Left: the barn -----------------------------------------------------------------------------------

    static void BuildFarm(Stage stage)
    {
        var barnSpot = stage.OnGround(-12.6f, -4.5f);
        var lamp = stage.DayCycle?.Lights.Add(new LightHours { DuskHeight = -2.5f, DawnHeight = -1.5f });
        TimberBarn.Add(stage, barnSpot, yaw: 5, stage.SideA, lamp);
        WeatherVane.Mount(stage, barnSpot + new Vector3(-5.2f, 7.5f, 0.5f));
        Tractor.Add(stage, stage.OnGround(-5.6f, 2.6f), yaw: 62, Hex(0x3E6E96), Hex(0xC2532F), stage.SideA);
        StandMilkChurns(stage, new(-16.6f, 0, 0.6f));
        Fence.Add(stage, new(-22, 7.4f), new(-13.6f, 7.9f), GrayWood, snow: 0, stage.SideA);
        GroundPerches.Add(stage, stage.SideA, minX: -13, maxX: -2.8f, minZ: 8.4f, maxZ: 12.4f, count: 34, gap: 0.8f);
        GroundPerches.Add(stage, stage.SideA, minX: -15, maxX: -8, minZ: 3.5f, maxZ: 8, count: 12, gap: 0.9f);
    }

    static void StandMilkChurns(Stage stage, Vector3 at)
    {
        var tin = Hex(0xA9B0B4);
        for (int i = 0; i < 3; i++)
        {
            var foot = stage.OnGround(at.X + i * 0.62f, at.Z + i % 2 * 0.35f);
            Vector3 Level(float y) => foot + new Vector3(0, y, 0);
            stage.Solid.Tube(Level(0), Level(0.62f), 0.25f, 0.25f, 12, tin);
            stage.Solid.Tube(Level(0.62f), Level(0.80f), 0.25f, 0.14f, 12, tin);
            stage.Solid.Tube(Level(0.80f), Level(0.95f), 0.18f, 0.18f, 12, tin * 0.9f);
            stage.SideA.Add(new Perch(Level(0.95f), Vector3.UnitY));
        }
    }

    // ---- Right: the washing, the apple tree and the hens --------------------------------------------------

    static void HangOutTheWash(Stage stage)
    {
        WashingLine.Add(stage, stage.OnGround(5.4f, 5.2f), stage.OnGround(14.2f, 0.2f), height: 2.55f, stage.SideB);
        var tree = stage.OnGround(17.2f, -1.5f);
        var inTheTree = new List<Perch>();
        LeafTree.Add(stage, tree, height: 8.2f, [Hex(0x4F7F36), Hex(0x5E8E3E), Hex(0x477534)], inTheTree,
            spread: 0.33f, heaps: 15);
        // A third of the places will do, or the whole flock would settle here and leave the breakfast alone.
        stage.SideB.AddRange(inTheTree.Where((_, i) => i % 3 == 0));
        HangSwing(stage, tree + new Vector3(-0.4f, 3.9f, 1.7f));
        Fence.Add(stage, new(14.6f, 7.6f), new(22, 7.0f), GrayWood, snow: 0, stage.SideB);
    }

    /// <summary>Someone has only just jumped off.</summary>
    static void HangSwing(Stage stage, Vector3 branch)
    {
        const float ropeLength = 3.2f;
        var swing = new MeshBuilder();
        foreach (float x in new[] { -0.3f, 0.3f })
            swing.Tube(new(x, 0, 0), new(x, -ropeLength, 0), 0.02f, 0.02f, 4, Hex(0xC9B48A));
        swing.Box(new(0, -ropeLength, 0), new(0.8f, 0.06f, 0.28f), Hex(0xB5483A));
        var place = Matrix4x4.CreateRotationY(0.9f) * Matrix4x4.CreateTranslation(branch);
        // A pendulum: the longer the rope, the slower it goes. This one takes 3.6 seconds, as three meters should.
        stage.Props.Add(new Prop(swing,
            time => Matrix4x4.CreateRotationX(0.16f * MathF.Sin(time * MathF.Tau / 3.6f)) * place));
    }

    static void KeepChickens(Stage stage)
    {
        HenHouse.Add(stage, stage.OnGround(2.9f, -6.2f), yaw: 12, boards: Hex(0x9A4A38), stage.SideB);
        ScatterGrain(stage);
        (float X, float Z, float Yaw, uint Feathers, uint Tail)[] hens =
        [
            (2.5f, 5.4f, 65, 0xA8592C, 0x3A2A22), (4.1f, 6.2f, -70, 0xF0EADC, 0xE4DAC6),
            (12.2f, 5.6f, -50, 0x7A3F24, 0x2C2420), (0.4f, 1.4f, 20, 0xA8592C, 0x3A2A22),
        ];
        foreach (var (x, z, yaw, feathers, tail) in hens)
        {
            Hen.Add(stage, stage.OnGround(x, z), yaw, scale: 0.7f, Hex(feathers), Hex(tail));
            stage.Obstacles.Add(new Obstacle(stage.OnGround(x, z), new(0.3f, 0.45f, 0.3f)));
        }
        GroundPerches.Add(stage, stage.SideB, minX: 2.8f, maxX: 13, minZ: 8.4f, maxZ: 12.4f, count: 38, gap: 0.8f);
        GroundPerches.Add(stage, stage.SideB, minX: 6, maxX: 13, minZ: 6, maxZ: 9, count: 8, gap: 0.9f);
    }

    /// <summary>Breakfast, and the reason why anybody comes down to the ground at all.</summary>
    static void ScatterGrain(Stage stage)
    {
        for (int i = 0; i < 260; i++)
        {
            int side = i % 2 * 2 - 1;
            var spot = stage.OnGround(side * stage.Between(2.5f, 13), stage.Between(7.8f, 12.4f));
            spot.Y += 0.02f;
            float size = stage.Between(0.018f, 0.032f);
            stage.Solid.Tri(spot + new Vector3(-size, 0, 0), spot + new Vector3(size, 0, 0),
                spot + new Vector3(0, size, -size), Hex(0xD9BC68));
        }
    }

    // ---- In front, and the birds --------------------------------------------------------------------------

    static void GrowMeadowFlowers(Stage stage)
    {
        for (int i = 0; i < 95; i++)
        {
            var spot = new Vector3(stage.Between(-16, 16), 0, stage.Between(16.6f, 19.5f));
            Reeds.Add(stage, spot, count: 16, height: 0.42f, Hex(0x6E9440), spread: 0.55f);
        }
        for (int i = 0; i < 46; i++)
        {
            var spot = new Vector3(stage.Between(-15, 15), 0, stage.Between(16.8f, 19));
            switch (i % 5)
            {
                case 0 or 1:        // poppies
                    Flowers.Add(stage, spot, count: 5, height: 0.52f, size: 0.085f, petals: Hex(0xD23A22),
                        heart: Hex(0x2A1A18), spread: 0.7f, cup: 0.8f);
                    break;
                case 2:             // cornflowers
                    Flowers.Add(stage, spot, count: 5, height: 0.50f, size: 0.055f, petals: Hex(0x4F6FD0),
                        heart: Hex(0x33407A), spread: 0.6f, cup: 0.5f);
                    break;
                default:            // daisies
                    Flowers.Add(stage, spot, count: 7, height: 0.34f, size: 0.060f, petals: Hex(0xF6F3EA),
                        heart: Hex(0xE5B832), spread: 0.6f, cup: 0.1f);
                    break;
            }
        }
        for (int i = 0; i < 40; i++)            // loose tufts between the barn and the fields
        {
            var spot = new Vector3(stage.Between(-22, 24), 0, stage.Between(-12, 8));
            Reeds.Add(stage, spot, count: 9, height: 0.32f, Hex(0x6E9440), spread: 0.45f);
        }
    }

    /// <summary>Beetles over the grass, and a little of the moon for the shadow sides of birds and cats.</summary>
    static void LightTheNight(Stage stage)
    {
        if (stage.DayCycle?.Lights is not { } lights) return;
        var rng = new Random(7);
        var fireflies = lights.Add(new LightHours { DuskHeight = -4, DawnHeight = -7, Slowness = 3 });
        Fireflies.Add(stage, new(-15, 0.3f, 13), new(15, 1.6f, 19), count: 17, fireflies, rng);
        Fireflies.Add(stage, new(1, 0.4f, -12), new(22, 2.4f, 4), count: 19, fireflies, rng);
        Fireflies.Add(stage, new(-3, 0.5f, -40), new(26, 2.0f, -15), count: 10, fireflies, rng);
        var moonlight = lights.Add(new LightHours { DuskHeight = -3, DawnHeight = -3, Slowness = 7 });
        stage.Lamps.Add(new Lamp(new(3, 7, 25), Hex(0x9CB8FF), Power: 26, Reach: 30, Switch: moonlight));
        stage.OnSwitch(moonlight, () => VisitorLight.Add(stage, Hex(0xD0DCFF)));
    }

    static void InviteBirds(Stage stage)
    {
        // Between the breakfast and the flowers: the path of the cat.
        stage.Track = (new(-13.5f, 0, 14.9f), new(13.5f, 0, 14.9f));
        stage.Residents = [(Sparrows.HouseSparrow, 1), (Sparrows.HouseSparrowHen, 1)];
        stage.BirdCount = 46;
        stage.Flight = new FlightPlan { MinHeight = 8, MaxHeight = 10.5f, Depth = 2, Sway = 3,
            CloseVisitors = 4 };
    }
}
