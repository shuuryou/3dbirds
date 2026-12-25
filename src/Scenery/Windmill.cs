using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A Dutch thatched mill with turning sails, facing +Z. The mill belongs to the scenery that never moves; the sails
/// are a separate mesh, a <see cref="Prop"/>, because anything that moves by itself needs its own transform.
/// </summary>
public sealed class Windmill
{
    const int RailingPosts = 16;
    const float RailingRadius = 3.4f;
    const float RailingFloor = 2.6f;

    /// <summary>In meters, from the hub to the tip. Even the lowest tip passes above the heads of the birds on the
    /// railing.</summary>
    const float SailLength = 5.55f;

    static readonly Vector3 HubPosition = new(0, 9.4f, 2.75f);
    static readonly Vector3 Thatch = Hex(0x6E5B45);
    static readonly Vector3 WhitePaint = Hex(0xEDE6D8);
    static readonly Vector3 WindowLight = Hex(0xFF8C34);

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly List<Perch>? _perches;

    Windmill(Stage stage, List<Perch>? perches)
    {
        _stage = stage;
        _mesh = stage.Solid;
        _perches = perches;
    }

    /// <param name="yaw">Degrees: 0 faces the viewer, more turns it to the right.</param>
    /// <param name="perches">Receives the railing and the cap; leave null for a mill in the distance.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, List<Perch>? perches)
    {
        var mill = new Windmill(stage, perches);
        stage.Solid.At(at, yaw, scale: 1, mill.Build);
    }

    void Build()
    {
        AddBase();
        AddRailing();
        AddTower();
        AddWindowsAndDoor();
        _mesh.Tube(new(0, 9.1f, 1.2f), HubPosition, 0.18f, 0.16f, 6, Hex(0x4A3A30));      // axle
        AddCapPerches();
        _stage.Obstacles.Add(new Obstacle(_mesh.ToWorld(new(0, 5, 0)), new(3.4f, 6.5f, 3.4f)));
        AddSails();
    }

    void AddBase()
    {
        _mesh.Tube(new(0, -0.5f, 0), new(0, 2.4f, 0), 2.7f, 2.5f, 8, Hex(0x9A5F4A));
        _mesh.Tube(new(0, 2.4f, 0), new(0, RailingFloor, 0), 3.5f, 3.5f, 16, Hex(0x7A6650));
    }

    void AddRailing()
    {
        var up = new Vector3(0, 0.8f, 0);
        for (int i = 0; i < RailingPosts; i++)
        {
            var post = OnCircle(i * MathF.Tau / RailingPosts, RailingRadius, RailingFloor);
            var nextPost = OnCircle((i + 1) * MathF.Tau / RailingPosts, RailingRadius, RailingFloor);
            _mesh.Tube(post, post + up, 0.05f, 0.05f, 4, WhitePaint);
            _mesh.Tube(post + up, nextPost + up, 0.045f, 0.045f, 4, WhitePaint, caps: false);
            if (_perches == null) continue;

            var outward = _mesh.ToWorldDir(post with { Y = 0.5f });
            _perches.Add(new Perch(_mesh.ToWorld(post + up * 1.06f), outward));
            _perches.Add(new Perch(_mesh.ToWorld((post + nextPost) / 2 + up * 1.06f), outward));
        }
    }

    void AddTower()
    {
        _mesh.Tube(new(0, RailingFloor, 0), new(0, 8.2f, 0), 2.35f, 1.45f, 8, Thatch, caps: true, Thatch * 1.12f);
        _mesh.Tube(new(0, 8.2f, 0), new(0, 8.45f, 0), 1.6f, 1.6f, 8, WhitePaint);
        _mesh.Blob(new(0, 8.75f, 0), new(1.5f, 1.15f, 1.9f), detail: 2, lumpiness: 0.02f, seed: 1,
            direction => Thatch * (0.85f + 0.2f * direction.Y));
    }

    /// <summary>
    /// The mill has eight sides, and a corner points forward. The door and the lower window have a flat side each; the
    /// upper window sits astride the corner, and is deep enough to cover it.
    /// </summary>
    void AddWindowsAndDoor()
    {
        const float toFlatSide = 22.5f;     // degrees
        _mesh.Glow = 1.1f;
        _mesh.Box(new(0, 5.2f, 1.90f), new(0.55f, 0.7f, 0.32f), WindowLight);
        _mesh.At(Vector3.Zero, toFlatSide, scale: 1, () =>
            _mesh.Box(new(0, 1.2f, 2.35f), new(0.6f, 0.8f, 0.16f), WindowLight));
        _mesh.Glow = 0;
        _mesh.At(Vector3.Zero, -toFlatSide, scale: 1, () =>
            _mesh.Box(new(0, 0.95f, 2.40f), new(1.0f, 1.9f, 0.2f), Hex(0x2F5B48)));
    }

    /// <summary>Five places along the rounded top, from back to front.</summary>
    void AddCapPerches()
    {
        if (_perches == null) return;
        for (int i = 0; i < 5; i++)
        {
            float height = 9.86f - MathF.Abs(i - 2) * 0.10f - (i is 0 or 4 ? 0.12f : 0);
            _perches.Add(new Perch(_mesh.ToWorld(new(0, height, (i - 2) * 0.48f)), Vector3.UnitY));
        }
    }

    void AddSails()
    {
        var sails = new MeshBuilder();
        for (int i = 0; i < 4; i++)
            sails.At(Matrix4x4.CreateRotationZ(i * MathF.PI / 2), () => AddSail(sails));

        // Read a transform from left to right: spin around the hub, move the hub onto the mill, place the mill.
        var hub = Matrix4x4.CreateTranslation(HubPosition) * _mesh.Transform;
        float startAngle = _stage.Between(0, 1.5f);
        float radiansPerSecond = _stage.Between(0.42f, 0.55f);
        _stage.Props.Add(new Prop(sails,
            time => Matrix4x4.CreateRotationZ(-(startAngle + time * radiansPerSecond)) * hub));
    }

    /// <summary>One sail pointing straight up from the hub: a spar, a lattice and the cloth.</summary>
    static void AddSail(MeshBuilder mesh)
    {
        var lattice = Hex(0x6B5442);
        const int bars = 12;
        const float first = 1.2f;           // meters from the hub
        const float last = SailLength - 0.1f;
        mesh.Tube(default, new(0, SailLength, 0), 0.10f, 0.05f, 4, Hex(0x5A4636));
        for (int bar = 0; bar < bars; bar++)
        {
            float y = float.Lerp(first, last, bar / (bars - 1f));
            mesh.Box(new(0.42f, y, 0), new(0.95f, 0.045f, 0.045f), lattice);
        }
        foreach (float x in new[] { 0.45f, 0.88f })
            mesh.Box(new(x, (first + last) / 2, 0), new(0.045f, last - first, 0.045f), lattice);
        mesh.Quad(
            new(0.08f, 1.2f, 0.03f), new(0.88f, 1.2f, 0.03f), new(0.88f, 4.7f, 0.03f), new(0.08f, 4.7f, 0.03f),
            Hex(0xC9B08A));
    }
}
