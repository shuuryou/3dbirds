using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A machine that sells cold drinks to nobody, all night long. It is a <see cref="Movable"/>, because one never knows.
/// The lit parts are a mesh of their own, so that they can flicker while the tin box around them does not. Faces +Z.
/// </summary>
public sealed class VendingMachine : Movable
{
    public const float Height = Scale * 2.5f;           // meters: 1.9
    public const float HalfDepth = Scale * Depth / 2;

    // The box and its lights were drawn at two and a half meters, and are built a little smaller. Everything private
    // below is in that larger measure.
    const float Scale = 0.76f;
    const float Depth = 1.1f;
    const float Front = Depth / 2;
    const float HalfWidth = 0.75f;

    static readonly Vector3 Slot = new(0.53f, 1.42f, Front + 0.03f);
    static readonly Vector3 Flap = new(-0.14f, 0.36f, Front + 0.04f);

    /// <summary>From the middle of its foot, in meters.</summary>
    public static readonly Vector3 CoinSlot = Slot * Scale;
    public static readonly Vector3 Hatch = Flap * Scale;

    /// <summary>One can, in meters.</summary>
    public const float CanRadius = Scale * 0.075f;
    public const float CanHeight = Scale * 0.29f;

    static readonly Vector3 Red = Hex(0xC23A2E);
    static readonly Vector3 Chrome = Hex(0xC4C2BE);
    static readonly Vector3 LightColor = Hex(0xBFE6FF);

    readonly Stage _stage;
    readonly int _lamp;                     // its number on Stage.Lamps
    readonly Movable _lights;

    /// <summary>How brightly it is lit, 0..1.</summary>
    public float Power { get; set; } = 1;

    VendingMachine(Stage stage, Matrix4x4 place) : base(BuildBox(), place)
    {
        _stage = stage;
        _lights = new Movable(BuildLights(), place);
        _lamp = stage.Lamps.Count;
        stage.Lamps.Add(new Lamp(default, LightColor, 9, Reach: 9));
        stage.Movables.Add(this);
        stage.Movables.Add(_lights);
        MoveLights();
    }

    /// <param name="yaw">Degrees: 0 faces the viewer, more turns it to the right.</param>
    public static void Add(Stage stage, Vector3 at, float yaw)
    {
        var place = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateTranslation(at);
        _ = new VendingMachine(stage, place);
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, Height / 2, 0), new(0.9f, 1.3f, 0.9f)));
    }

    /// <summary>To be called when it has been moved or its Power has changed.</summary>
    public void MoveLights()
    {
        _lights.Place = Place;
        _lights.Tint = new Vector4(new Vector3(0.10f + 0.90f * Power), 1);
        var inFront = Vector3.Transform(new Vector3(0, 1.15f, HalfDepth + 0.8f), Place);
        _stage.Lamps[_lamp] = _stage.Lamps[_lamp] with { Position = inFront, Dimmer = _ => Power };
    }

    static MeshBuilder BuildBox()
    {
        var mesh = new MeshBuilder();
        mesh.At(Matrix4x4.CreateScale(Scale), () => AddBox(mesh));
        return mesh;
    }

    static void AddBox(MeshBuilder mesh)
    {
        mesh.Box(new(0, 0.10f, 0), new(1.38f, 0.20f, 0.98f), Hex(0x2A2728));
        mesh.Box(new(0, 1.22f, 0), new(HalfWidth * 2, 2.06f, Depth), Red);
        // A rounded top, as they all had around 1955.
        mesh.AddLoft([new(-HalfWidth, 2.24f, 0), new(0, 2.24f, 0), new(HalfWidth, 2.24f, 0)],
            [new(Front, 0.26f), new(Front, 0.26f), new(Front, 0.26f)], sides: 20, Vector3.UnitZ,
            (_, _) => Red);
        foreach (int side in new[] { -1, 1 })
            mesh.Tube(new(side * 0.72f, 0.2f, Front), new(side * 0.72f, 2.25f, Front), 0.035f, 0.035f, 6, Chrome);
        mesh.Box(new(0, 2.16f, Front + 0.01f), new(1.4f, 0.05f, 0.04f), Chrome);
        // Coin slot, the button that gives the money back (it does not), and the hatch.
        mesh.Box(Slot - new Vector3(0, 0, 0.02f), new(0.20f, 0.34f, 0.04f), Chrome);
        mesh.Box(Slot + new Vector3(0, 0.05f, 0), new(0.025f, 0.12f, 0.03f), Hex(0x151515));
        mesh.Tube(Slot + new Vector3(0, -0.10f, 0), Slot + new Vector3(0, -0.10f, 0.04f), 0.035f, 0.035f, 8, Red);
        mesh.Box(Flap, new(0.74f, 0.30f, 0.06f), Chrome);
        mesh.Box(Flap + new Vector3(0, 0, 0.02f), new(0.64f, 0.21f, 0.06f), Hex(0x1C1A1C));
        AddBack(mesh);
    }

    /// <summary>The side that one is not supposed to see: a grille, some pipes, and dust.</summary>
    static void AddBack(MeshBuilder mesh)
    {
        const float back = -Front - 0.02f;
        mesh.Box(new(0, 1.2f, back), new(1.2f, 1.7f, 0.03f), Hex(0x4A4543));
        for (int bar = 0; bar < 9; bar++)
            mesh.Box(new(0, 0.55f + bar * 0.09f, back - 0.03f), new(1.0f, 0.03f, 0.03f), Hex(0x26231F));
        for (int bend = 0; bend < 6; bend++)
            mesh.Tube(new(-0.45f, 1.42f + bend * 0.10f, back - 0.03f), new(0.45f, 1.42f + bend * 0.10f, back - 0.03f),
                0.018f,
                0.018f, 4, Hex(0x9A6A48));
    }

    static MeshBuilder BuildLights()
    {
        var mesh = new MeshBuilder { Glow = 0.95f };
        mesh.At(Matrix4x4.CreateScale(Scale), () => AddLights(mesh));
        return mesh;
    }

    static void AddLights(MeshBuilder mesh)
    {
        const float front = Front + 0.015f;
        mesh.Box(new(-0.14f, 1.36f, front), new(1.02f, 1.40f, 0.03f), Hex(0xCFEFFF));
        Vector3[] flavors = [Hex(0xE8A21E), Hex(0x3BA45A), Hex(0xD2402E), Hex(0x7A4FB0)];
        mesh.Glow = 0.45f;
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 4; column++)
            {
                var foot = new Vector3(-0.52f + column * 0.25f, 0.78f + row * 0.44f, front + 0.04f);
                var color = flavors[(column + row) % flavors.Length];
                mesh.Tube(foot, foot + new Vector3(0, 0.26f, 0), 0.075f, 0.075f, 8, color);
                mesh.Tube(foot + new Vector3(0, 0.26f, 0), foot + new Vector3(0, 0.29f, 0), 0.075f, 0.05f, 8, Chrome);
            }
        }
        // One button per flavor, the last of which means "sold out", as ever.
        mesh.Glow = 1.2f;
        for (int button = 0; button < 4; button++)
        {
            var at = new Vector3(0.53f, 2.0f - button * 0.11f, front);
            mesh.Box(at, new(0.16f, 0.07f, 0.04f), button == 3 ? Hex(0xFF5A3C) : Hex(0xFFF2C8));
        }
    }
}
