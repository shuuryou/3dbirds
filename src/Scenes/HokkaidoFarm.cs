using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Plane;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Hokkaido;
using Birds3D.Species.Families;
using Birds3D.TimeOfDay;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// Deep snow, a warm farmhouse on the left, forest on the right, a volcano far behind. What time it is there depends on
/// the clock of whoever looks at it.
/// </summary>
public sealed class HokkaidoFarm : Scene
{
    const float PathOfTheFox = 16.5f;                       // z; runs from left to right, in front of the fences

    static readonly Vector2 HouseSpot = new(-13, -2);       // (x, z)
    const float HouseYaw = 18;                              // degrees
    static readonly Vector3 FenceWood = Hex(0x6B5646);

    public override string Id => "hokkaido-farm";
    public override string Name => "Hokkaido in winter, right now";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new DivingFox()];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        stage.Airway = new Airway();
        ShapeGround(stage);
        RaiseMountains(stage);
        BuildFarm(stage);
        PlantBirches(stage);
        PlantForest(stage);
        DressForeground(stage);
        LetItSnow(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage) => stage.DayCycle = HokkaidoHours.Create();

    static void ShapeGround(Stage stage)
    {
        stage.Ground = (x, z) =>
        {
            float drifts = Noise(x * 0.07f + 3, z * 0.09f) * 1.3f + Noise(x * 0.28f, z * 0.33f + 7) * 0.22f - 0.7f;
            drifts *= 1 - 0.85f * SmoothStep(11, 6, Vector2.Distance(new(x, z), HouseSpot));    // level yard
            float hillsBehind = SmoothStep(-18, -120, z) * 9 * Noise(x * 0.02f + 40, z * 0.02f);
            float riseOnRight = SmoothStep(12, 34, x) * 1.6f;
            return drifts + hillsBehind + riseOnRight;
        };
        // Level snow is bright; anything that slopes even a little turns bluish.
        Terrain.Add(stage, (_, _, normal) => Mix(Hex(0xDFE8F6), Hex(0xFBFCFF), normal.Y * 6 - 5));
        // It is snowing, so whoever wants to read tracks has to be quick.
        stage.Footprints = new Footprints(stage, Hex(0xF2F5FC), lasts: 80);
    }

    static void RaiseMountains(Stage stage)
    {
        Mountain.Add(stage, new(48, -8, -330), radius: 190, height: 92, rock: Hex(0x6A7C96), snow: Hex(0xEDF2FA),
            snowLine: 0.20f, rough: 0.20f, volcano: true);
        Ridge.Add(stage, z: -190, height: 15, vary: 7, scale: 0.09f, Hex(0x7F92A8), top: Hex(0xC3D0E0));
        Ridge.Add(stage, z: -125, height: 6.5f, vary: 3, scale: 0.22f, Hex(0x4B6068), top: Hex(0x8497A3));
    }

    static void BuildFarm(Stage stage)
    {
        var lamps = MoveIn(stage);
        House.Add(stage, stage.OnGround(HouseSpot.X, HouseSpot.Y), yaw: HouseYaw, new HouseStyle
        {
            Width = 9,
            Depth = 6.4f,
            Wall = 2.9f,
            Roof = 3.1f,
            Snow = 0.38f,
            Planks = true,
            WallColor = Hex(0x8A6B52),
            RoofColor = Hex(0x8C3B34),
            TrimColor = Hex(0xEDE6D8),
            Lamps = lamps,
        }, stage.SideA);
        ShineOnTheSnow(stage, lamps);
        Barn.Add(stage, stage.OnGround(-25, -15), yaw: 28, walls: Hex(0xA23B32), roof: Hex(0x4E5560), snow: 0.30f,
            stage.SideA);
        Fence.Add(stage, new(-7, 5.5f), new(4, 7.5f), FenceWood, snow: 0.16f, stage.SideA);
        Fence.Add(stage, new(-20, 6), new(-9.5f, 5.5f), FenceWood, snow: 0.16f, stage.SideA);
        StackFirewood(stage, stage.OnGround(-7.6f, -1));
        BareTree.Add(stage, stage.OnGround(-20.5f, 1.5f), height: 8, Hex(0x5A4B44), stage.SideA, snow: 0.6f);
    }

    /// <summary>
    /// One switch per window; the first four are on the short sides, the others along the front. On a farm the day
    /// begins long before the sun, and in the kitchen the light stays on until somebody notices that it is no longer
    /// needed.
    /// </summary>
    static LightSwitch[] MoveIn(Stage stage)
    {
        if (stage.DayCycle?.Lights is not { } lights) return [];
        (float Dusk, float Dawn, double Bedtime, double GetsUp)[] rooms =
        [
            (-3.5f, 1, 8.2, 18.6), (-1.0f, 7, 10.4, 17.4), (-2.4f, 4, 9.6, 18.0), (-5.0f, 0, 10.1, 17.9),
            (-0.5f, 11.5f, 10.8, 17.2), (1.6f, 13.5f, 13.1, 16.9), (-3.0f, 9.5f, 9.3, 18.3),
        ];
        return [.. rooms.Select(room => lights.Add(new LightHours
        {
            DuskHeight = room.Dusk,
            DawnHeight = room.Dawn,
            Bedtime = room.Bedtime,
            GetsUp = room.GetsUp,
        }))];
    }

    /// <summary>Light falls out of the windows, and a little moonlight on the shadow sides of the birds.</summary>
    static void ShineOnTheSnow(Stage stage, LightSwitch[] lamps)
    {
        if (stage.DayCycle?.Lights is not { } lights) return;
        var turn = Matrix4x4.CreateRotationY(HouseYaw * MathF.PI / 180);
        foreach (var (x, lamp) in new[] { (-2.9f, lamps[4]), (0.6f, lamps[5]), (3.2f, lamps[6]) })
        {
            var spot = stage.OnGround(HouseSpot.X, HouseSpot.Y) + Vector3.Transform(new(x, 1.5f, 4.6f), turn);
            stage.Lamps.Add(new Lamp(spot, Hex(0xFF9C48), Power: 7, Reach: 9, Switch: lamp));
        }
        var moonlight = lights.Add(new LightHours { DuskHeight = -3, DawnHeight = -3, Slowness = 7 });
        stage.Lamps.Add(new Lamp(new(5, 8, 24), Hex(0x9CB8FF), Power: 20, Reach: 32, Switch: moonlight));
        stage.OnSwitch(moonlight, () => VisitorLight.Add(stage, Hex(0xD0DCFF)));
    }

    static void StackFirewood(Stage stage, Vector3 at)
    {
        const int logsPerRow = 7;
        for (int i = 0; i < 26; i++)
        {
            float x = i % logsPerRow * 0.27f;
            float y = 0.12f + i / logsPerRow * 0.25f;
            stage.Solid.Tube(at + new Vector3(x, y, 0), at + new Vector3(x, y, 0.9f), 0.13f, 0.13f, 7,
                Hex(0xA9845C).Jitter(stage.Rng, 0.15f));
        }
    }

    static void PlantBirches(Stage stage)
    {
        (float X, float Z, float Height)[] birches =
            [(8.5f, 0.5f, 8.5f), (11f, 3.5f, 9.5f), (14.5f, 1f, 9f), (17.5f, 4.5f, 9.5f), (20.5f, 1.5f, 10f)];
        foreach (var (x, z, height) in birches)
        {
            BareTree.Add(stage, stage.OnGround(x, z), height, Hex(0x6A5A56), stage.SideB, birch: true,
                snow: 0.35f);
        }
    }

    static void PlantForest(Stage stage)
    {
        // The front row, where the birds sit.
        (float X, float Z, float Height)[] spruces =
        [
            (10f, -4f, 8f), (13.5f, -5.5f, 10.5f), (17f, -3.5f, 9f),
            (20f, -7f, 12f), (23.5f, -3f, 10f), (24f, 3f, 8.5f),
        ];
        foreach (var (x, z, height) in spruces)
        {
            var foot = stage.OnGround(x, z);
            Conifer.Add(stage, foot, height, snow: 0.9f, stage.SideB);
            var radii = new Vector3(0.2f, 0.45f, 0.2f) * height;
            stage.Obstacles.Add(new Obstacle(foot + new Vector3(0, height * 0.35f, 0), radii));
        }

        // The mass of the forest behind it.
        for (int i = 0; i < 95; i++)
        {
            float z = stage.Between(-60, -8);
            float x = stage.Between(5 + (-z - 8) * -0.25f, 34 - z * 0.7f);
            Conifer.Add(stage, stage.OnGround(x, z), stage.Between(7, 13), snow: 0.85f);
        }

        // A darker edge far behind the farm.
        for (int i = 0; i < 46; i++)
        {
            float z = stage.Between(-95, -42);
            float x = stage.Between(-75, 0) + z * 0.2f;
            Conifer.Add(stage, stage.OnGround(x, z), stage.Between(7, 12), snow: 0.8f);
        }
    }

    /// <summary>Dry grass poking through, some young spruces, and a fox's tracks toward the barn.</summary>
    static void DressForeground(Stage stage)
    {
        for (int i = 0; i < 26; i++)
        {
            var spot = new Vector3(stage.Between(-24, 24), 0, stage.Between(9, 25));
            // The fox dives into the snow in the middle of its path, and nothing should grow out of that hole.
            if (MathF.Abs(spot.X) < 4 && MathF.Abs(spot.Z - PathOfTheFox) < 1.3f) spot.Z += 3;
            Reeds.Add(stage, spot, count: 9, height: 0.55f, Hex(0xA98F62), spread: 0.35f);
        }
        Conifer.Add(stage, stage.OnGround(13.5f, 14), height: 2.6f, snow: 0.9f);
        Conifer.Add(stage, stage.OnGround(15.3f, 12.2f), height: 1.8f, snow: 0.9f);
        Conifer.Add(stage, stage.OnGround(-17.5f, 13), height: 2.1f, snow: 0.9f);
        OldTrail.Add(stage, new(9, 26), new(-8.3f, 6.8f), bend: 1.6f, PrintShape.Dog, size: 0.21f, stride: 0.42f);
    }

    static void LetItSnow(Stage stage) =>
        stage.Flakes = new Flakes(Count: 1500, Size: 0.045f, Fall: new(0.5f, -1.25f, 0.15f), Hex(0xFFFFFF));

    static void InviteBirds(Stage stage)
    {
        stage.Track = (new(-15, 0, PathOfTheFox), new(15, 0, PathOfTheFox));
        stage.Residents = [(Tits.ShimaEnaga, 1)];
        stage.BirdCount = 42;
        stage.Flight = new FlightPlan { MinHeight = 7.5f, MaxHeight = 11.5f, Depth = 3, Sway = 4,
            CloseVisitors = 4 };
    }
}
