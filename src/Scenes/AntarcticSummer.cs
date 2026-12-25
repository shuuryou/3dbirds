using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Penguins;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Antarctica;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// The edge of Antarctica on the best day of the year. No wind, no haze, and no way to tell whether the mountains are
/// ten kilometers away or a hundred.
/// </summary>
public sealed class AntarcticSummer : Scene
{
    public override string Id => "antarctic-summer";
    public override string Name => "Antarctica, a still summer day";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new FirstFlight(Shore.Ramp)];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        ShapeGround(stage);
        RaiseMountains(stage);
        FloatIce(stage);
        Shore.RaiseCrags(stage);
        Shore.RaiseSkerry(stage);
        BuildStation(stage);
        LeaveTraces(stage);
        Shore.Ramp.Add(stage);
        Colony.Add(stage, Shore.Colony);
        Whale.Add(stage, new(1.5f, 0, -62));
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 5.6f, 36), Target = new(0, 5.0f, 0) };
        stage.Look = new Look
        {
            SunDirection = new(-0.72f, 0.50f, 0.18f),       // from the left, so that every berg has a shadow side
            SunColor = Hex(0xFFF3DE),
            SunPower = 2.7f,
            Zenith = Hex(0x1450A8),
            Horizon = Hex(0xA9CCEA),
            Glow = Hex(0xFFF0D8),
            GlowPower = 0.12f,
            AmbientSky = Hex(0x7FA8DC),
            AmbientGround = Hex(0x8FA6C0),
            AmbientPower = 0.62f,
            Exposure = 0.62f,
            Fog = 0.0007f,                                  // air without dust or moisture
            Clouds = 0.22f,
        };
    }

    static void ShapeGround(Stage stage)
    {
        stage.Water = new Water(Level: 0, Hex(0x0B2A3C), Chop: 0.10f, ReflectsWorld: true);
        stage.Ground = Shore.Ground;
        // Snow is so smooth that the light on it changes slowly, and its slopes darken by themselves as they turn away
        // from the sun. A shadow of the ground on the ground would only show the teeth of the grid along that edge.
        stage.WithoutShadows(() => Terrain.Add(stage, (x, z, _) => Shore.GroundColor(x, z), skipBelow: -1.2f));
        stage.Footprints = new Footprints(stage, Hex(0xE2E9F5), lasts: 150, Shore.SnowDepth);
    }

    static void RaiseMountains(Stage stage) => stage.WithoutShadows(() =>
    {
        // Two ranges with a gap in between, where the sky comes down to the sea.
        SnowyRange.Add(stage, left: -330, right: 20, z: -250, depth: 130, u =>
            18 + 62 * MathF.Exp(-MathF.Pow((u - 0.40f) / 0.20f, 2))
            + 40 * MathF.Exp(-MathF.Pow((u - 0.75f) / 0.10f, 2)));
        SnowyRange.Add(stage, left: 30, right: 330, z: -215, depth: 120, u =>
            8 + 66 * SmoothStep(0, 0.42f, u) - 18 * SmoothStep(0.45f, 0.65f, u));
        SnowyRange.Add(stage, left: -160, right: 200, z: -420, depth: 90, u => 34 + 12 * MathF.Sin(u * 21),
            columns: 70);
    });

    static void FloatIce(Stage stage)
    {
        Icebergs.AddArch(stage, at: new(17, -30), size: 1.05f);
        Icebergs.AddTable(stage, at: new(-34, -118), half: new(38, 15), height: 13, cell: 1.15f);
        Icebergs.AddGlacierFront(stage, left: 34, right: 150, z: -172, height: 15, cell: 1.9f);
        BrashIce.Add(stage, middle: new(3, 4), spread: new(9, 7), count: 60, largest: 1.1f);
        BrashIce.Add(stage, middle: new(-2, -22), spread: new(16, 9), count: 80, largest: 2.2f);
        BrashIce.Add(stage, middle: new(20, -75), spread: new(60, 25), count: 110, largest: 4.5f);
        BrashIce.Add(stage, middle: new(7, 14), spread: new(5, 3), count: 26, largest: 0.7f);
    }

    /// <summary>A red hut, a stove that is on, and nobody at home but a pennant.</summary>
    static void BuildStation(Stage stage)
    {
        var spot = stage.OnGround(Shore.Hut.X, Shore.Hut.Y);
        House.Add(stage, spot, yaw: -20, new HouseStyle
        {
            Width = 5.2f,
            Depth = 3.6f,
            Wall = 2.0f,
            Roof = 1.3f,
            Eaves = 0.3f,
            Snow = 0.12f,
            Planks = true,
            WindowGlow = 0,
            WindowColor = Hex(0x3E5A74),
            WallColor = Hex(0xB02A1E),
            RoofColor = Hex(0x2A2B30),
            TrimColor = Hex(0xF2EEE4),
            DoorColor = Hex(0x23303A),
        }, stage.SideA);
        RaisePennant(stage, stage.OnGround(-11.4f, -7.4f));
    }

    static void RaisePennant(Stage stage, Vector3 foot)
    {
        var top = foot + new Vector3(0, 5.2f, 0);
        stage.Solid.Tube(foot, top, 0.045f, 0.035f, 6, Hex(0xE8E4DA));
        var cloth = new MeshBuilder { Sway = 0.8f };
        cloth.Tri(Vector3.Zero, new(0, -0.62f, 0), new(0.55f, -1.25f, 0.1f), Hex(0xE2902A));
        // There is no wind at all, so it hangs, and only now and then remembers what it is for.
        stage.Props.Add(new Prop(cloth, time =>
            Matrix4x4.CreateRotationY(-0.4f + 0.35f * MathF.Sin(time * 0.5f)) * Matrix4x4.CreateTranslation(top)));
    }

    /// <summary>Old ones of people, and fresh ones of penguins.</summary>
    static void LeaveTraces(Stage stage)
    {
        OldBoat.Add(stage, stage.OnGround(7.0f, 22.4f) - new Vector3(0, 0.34f, 0), yaw: 58);
        OldTrail.Add(stage, new(0.5f, 23.6f), new(-8.6f, 18.9f), bend: 0.9f, PrintShape.Boot, size: 0.32f,
            stride: 0.62f);
        OldTrail.Add(stage, new(-14, 21.4f), new(-6.6f, 21.0f), bend: -0.7f, PrintShape.Webbed, size: 0.12f,
            stride: 0.13f);
        OldTrail.Add(stage, new(-2.0f, 23.2f), new(-5.2f, 21.6f), bend: 0.3f, PrintShape.Webbed, size: 0.12f,
            stride: 0.13f);
    }

    static void InviteBirds(Stage stage)
    {
        stage.Residents = [(Petrels.SnowPetrel, 3), (Petrels.CapePetrel, 2)];
        stage.BirdCount = 32;
        stage.BirdSize = 0.5f;              // or a petrel would hide half the hut
        // The sun is off to the side, and the breast of a petrel that passes close to us would be black.
        VisitorLight.Add(stage, Hex(0xF4F8FF));
        stage.Flight = new FlightPlan { MinHeight = 6.5f, MaxHeight = 9, Depth = 2, Sway = 2.5f,
            CloseVisitors = 4 };
    }
}
