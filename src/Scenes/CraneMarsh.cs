using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>Kushiro at first light: mist on a stream that never quite freezes, and red-crowned cranes.</summary>
public sealed class CraneMarsh : Scene
{
    static readonly Vector3 DarkSpruce = Hex(0x4A5A55);

    public override string Id => "crane-marsh";
    public override string Name => "Kushiro marsh, first light";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new Foxtrot()];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        PlaceCamera(stage);
        ShapeGround(stage);
        RaiseHills(stage);
        BuildFarmhouse(stage);
        PlantBareTrees(stage);
        PlantForest(stage);
        GrowReeds(stage);
        LeaveTracks(stage);
        LetItSnow(stage);
        InviteBirds(stage);
        GrowReedsAtFarBend(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.Look = new Look
        {
            SunDirection = new(0.72f, 0.24f, -0.42f),       // low, and behind the scene
            SunColor = Hex(0xFFC2A0),
            SunPower = 2.2f,
            Zenith = Hex(0x7F96C8),
            Horizon = Hex(0xF5D6CF),
            Glow = Hex(0xFFB890),
            GlowPower = 0.5f,
            AmbientSky = Hex(0xB3B4DA),
            AmbientGround = Hex(0xBFB4C6),
            AmbientPower = 0.86f,
            Exposure = 0.78f,
            Fog = 0.0055f,
            Mist = 0.45f,
            Clouds = 0.35f,
        };
    }

    static void PlaceCamera(Stage stage) =>
        stage.View = new Viewpoint { Eye = new(0, 5.4f, 34), Target = new(0, 4.3f, 0), Fov = 36 };

    /// <summary>The stream winds toward the viewer; this is the X of its middle at a given Z.</summary>
    static float StreamCenter(float z)
    {
        float bendInDistance = z < -10 ? (z + 10) * 0.25f : 0;
        return 0.5f + MathF.Sin(z * 0.13f) * 4.2f + bendInDistance;
    }

    /// <summary>Meters to the edge of the stream; negative is in the water.</summary>
    static float ToBank(float x, float z)
    {
        float halfWidth = 1.9f - MathF.Min(z, 0) * 0.02f;
        return MathF.Abs(x - StreamCenter(z)) - halfWidth;
    }

    static void ShapeGround(Stage stage)
    {
        stage.Water = new Water(Level: -0.35f, Hex(0x33445A), Chop: 0.30f);
        stage.Ground = (x, z) =>
        {
            float drifts = Noise(x * 0.10f + 8, z * 0.12f) * 0.7f - 0.1f + Noise(x * 0.4f, z * 0.4f) * 0.12f;
            float streamBed = 1.5f * SmoothStep(1.3f, -0.8f, ToBank(x, z));
            float hillsBehind = SmoothStep(-40, -130, z) * 7 * Noise(x * 0.02f, z * 0.02f + 8);
            return drifts - streamBed + hillsBehind;
        };
        Terrain.Add(stage, (x, z, _) =>
            Mix(Hex(0x8C93A8), Hex(0xF8F6FB), SmoothStep(-0.5f, 0.3f, ToBank(x, z))), middle: StreamCenter);
        stage.Footprints = new Footprints(stage, Hex(0xF6F4FA), lasts: 130,
            softness: (x, z) => SmoothStep(-0.1f, 0.4f, ToBank(x, z)));
    }

    static void RaiseHills(Stage stage)
    {
        Ridge.Add(stage, z: -170, height: 15, vary: 7, scale: 0.08f, Hex(0x8C90AE), top: Hex(0xC9C4D8));
        Ridge.Add(stage, z: -105, height: 5, vary: 2.5f, scale: 0.25f, Hex(0x77788F), top: Hex(0xA9A4B6));
    }

    /// <summary>Left: an old steep-roofed farmhouse, with room for the cranes in front of it.</summary>
    static void BuildFarmhouse(Stage stage)
    {
        var at = stage.OnGround(-19, -10);
        const float yaw = 26;
        var style = new HouseStyle
        {
            Width = 9,
            Depth = 7,
            Wall = 2.3f,
            Roof = 4.4f,
            Eaves = 0.8f,
            Snow = 0,                       // it gets an older, softer layer, see LaySnowOnRoof
            WallColor = Hex(0x5E4B40),
            RoofColor = Hex(0x6E5A48),
            TrimColor = Hex(0x3E3029),
            DoorColor = Hex(0x3A2C26),
            ChimneyColor = Hex(0x75675F),
            WindowGlow = 1.6f,
        };
        House.Add(stage, at, yaw, style, perches: null);
        stage.Solid.At(at, yaw, scale: 1, () => LaySnowOnRoof(stage.Solid, style));
        BareTree.Add(stage, stage.OnGround(-25, -3), height: 9, Hex(0x5A4B4C), perches: null, snow: 0.5f);
        // Cranes stand on open ground, never in trees.
        GroundPerches.Add(stage, stage.SideA, minX: -17, maxX: -5, minZ: -6.5f, maxZ: 9, count: 26, gap: 2.0f);
    }

    /// <summary>
    /// Weeks of snow. It has slid down here and there, so that the edge of the old roof shows, and the ends of the
    /// beam along the ridge stick out.
    /// </summary>
    static void LaySnowOnRoof(MeshBuilder mesh, HouseStyle style)
    {
        const float onBoards = 0.20f;       // meters above the slope of the bare roof, measured straight up
        float ridge = style.Wall + style.Roof;
        float steepness = style.Roof / (style.Depth / 2);
        float halfLength = style.Width / 2 + style.Eaves * 0.6f;

        // Seen from above: across runs from the left gable to the right one, down from the back eaves to the front.
        Vector3 Roof(float across, float down)
        {
            float x = (across * 2 - 1) * halfLength;
            float fromRidge = down * 2 - 1;                 // -1 at the back, 1 at the front
            float slidOff = 0.75f * SmoothStep(0.35f, 0.8f, Noise(x * 0.55f + 31, 2));
            // The power leaves the snow higher up where it was. Without it the whole slope would lie in folds.
            float z = fromRidge * (style.Depth / 2 + 0.45f - slidOff * MathF.Pow(MathF.Abs(fromRidge), 5));
            return new Vector3(x, ridge + onBoards - MathF.Abs(z) * steepness, z);
        }

        new SnowBlanket(Roof, thickness: 0.48f).AddTo(mesh, columns: 36, rows: 24);
        var end = new Vector3(halfLength + 0.35f, ridge + 0.22f, 0);
        mesh.Tube(end with { X = -end.X }, end, 0.17f, 0.17f, 6, style.TrimColor);
    }

    /// <summary>Right: larches and birch.</summary>
    static void PlantBareTrees(Stage stage)
    {
        (float X, float Z, float Height)[] trees =
        [
            (17f, -9f, 10f), (21f, -6f, 11f), (24.5f, -10f, 12f),
            (13.5f, -13f, 10f), (27f, -4f, 11f), (19f, -15f, 12f),
        ];
        foreach (var (x, z, height) in trees)
        {
            bool isBirch = stage.Rng.NextSingle() < 0.6f;
            BareTree.Add(stage, stage.OnGround(x, z), height, Hex(0x6B5650), perches: null, isBirch, snow: 0.5f);
        }
    }

    static void PlantForest(Stage stage)
    {
        for (int i = 0; i < 55; i++)        // behind the trees on the right
        {
            float z = stage.Between(-70, -18);
            float x = stage.Between(9, 42 - z * 0.6f);
            Conifer.Add(stage, stage.OnGround(x, z), stage.Between(7, 12), snow: 0.7f, green: DarkSpruce);
        }
        for (int i = 0; i < 30; i++)        // far away on the left
        {
            float z = stage.Between(-80, -40);
            float x = stage.Between(-70, -5);
            Conifer.Add(stage, stage.OnGround(x, z), stage.Between(6, 11), snow: 0.7f, green: DarkSpruce);
        }
        GroundPerches.Add(stage, stage.SideB, minX: 6, maxX: 18, minZ: -6.5f, maxZ: 9, count: 26, gap: 2.0f);
    }

    static void GrowReeds(Stage stage)
    {
        for (int i = 0; i < 75; i++)        // along both banks
        {
            float z = stage.Between(-32, 20);
            int bank = stage.Rng.Next(2) * 2 - 1;       // -1 left, 1 right
            float x = StreamCenter(z) + bank * stage.Between(2.6f, 3.8f);
            Reeds.Add(stage, new(x, 0, z), count: 26, height: 1.05f, Hex(0xC2A26C), spread: 0.6f);
        }
        for (int i = 0; i < 16; i++)        // loose tufts in the foreground
        {
            var spot = new Vector3(stage.Between(-20, 22), 0, stage.Between(8, 23));
            // Nothing between us and the two dancers, see Foxtrot.
            bool isDanceFloor = spot.X < -3 ? spot.Z is > 12 and < 17.5f : spot.X > 8 && spot.Z is > 8 and < 14;
            if (isDanceFloor) spot.Z += spot.X < 0 ? 6 : 8;
            Reeds.Add(stage, spot, count: 8, height: 0.5f, Hex(0xB59A6C), spread: 0.3f);
        }
    }

    /// <summary>
    /// Where the stream goes out of sight, all we see of it is a bank with the sun on it, a bright spot in the snow.
    /// The reeds tell that there is water.
    /// </summary>
    static void GrowReedsAtFarBend(Stage stage)
    {
        for (int i = 0; i < 9; i++)
        {
            float z = -55 - i * 1.3f;
            float x = StreamCenter(z) - stage.Between(2.8f, 4.2f);
            Reeds.Add(stage, new(x, 0, z), count: 20, height: 1.15f, Hex(0xC2A26C), spread: 0.8f, width: 0.08f);
        }
    }

    static void LeaveTracks(Stage stage) =>
        OldTrail.Add(stage, new(-3, 27), new(-15.5f, -5), bend: -1.4f, PrintShape.Dog, size: 0.21f, stride: 0.42f);

    static void LetItSnow(Stage stage) =>
        stage.Flakes = new Flakes(Count: 260, Size: 0.03f, Fall: new(0.25f, -0.3f, 0.05f), Hex(0xFFF6F0));

    static void InviteBirds(Stage stage)
    {
        stage.Residents = [(Cranes.RedCrownedCrane, 1)];
        stage.BirdCount = 12;
        stage.BirdSize = 0.75f;             // the tallest is as tall as you
        stage.Flight = new FlightPlan
        {
            MinHeight = 7.5f,
            MaxHeight = 9.5f,
            Depth = -5,
            Sway = 2,
            MinLoops = 1,
            MaxLoops = 1,
            LoopWidth = 13,
            MinRest = 13,
            MaxRest = 21,
            CloseVisitors = 2,
        };
    }
}
