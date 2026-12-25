using System.Numerics;
using Birds3D.Engine;
using Raylib_cs;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Plane;

/// <summary>
/// A small red biplane that flies to the left, with a penguin at the controls. Penguins cannot fly. This one does not
/// see the problem. In meters, around the middle of the fuselage.
/// </summary>
sealed class Biplane : IDisposable
{
    const float TurnsPerSecond = 3.3f;      // of the propeller; the real speed would look like standing still
    const float NoseX = -3.35f;

    /// <summary>Where the rope is tied on.</summary>
    public static readonly Vector3 Hook = new(3.75f, 0.2f, 0);

    static readonly Vector3 Red = Hex(0xD2382C);
    static readonly Vector3 Cream = Hex(0xFBEBC8);
    static readonly Vector3 Metal = Hex(0x55595F);
    static readonly Vector3 Rubber = Hex(0x2B2A2C);
    static readonly Vector3 Wood = Hex(0x8A5A33);
    static readonly Vector3 PenguinBlack = Hex(0x23262E);
    static readonly Vector3 PenguinWhite = Hex(0xF7F7F2);
    static readonly Vector3 Beak = Hex(0xF08A24);
    static readonly Vector3 Glass = Hex(0xBFE3EE);
    static readonly Vector3 ScarfYellow = Hex(0xF6C52E);

    readonly FlexibleMesh _scarf = new();
    Mesh? _body;
    Mesh? _propeller;
    float _time;

    public void Update(float dt)
    {
        _time += dt;
        _scarf.Reshape(AddScarf);
    }

    public void Draw(Renderer renderer, Matrix4x4 transform)
    {
        var body = _body ??= Build(AddBody);
        var propeller = _propeller ??= Build(AddPropeller);
        renderer.Draw(body, transform);
        _scarf.Draw(renderer, transform);
        renderer.Draw(propeller, Matrix4x4.CreateRotationX(_time * TurnsPerSecond * MathF.Tau)
            * Matrix4x4.CreateTranslation(NoseX, 0, 0) * transform);
    }

    static Mesh Build(Action<MeshBuilder> add)
    {
        var mesh = new MeshBuilder();
        add(mesh);
        return mesh.Upload();
    }

    static void AddBody(MeshBuilder mesh)
    {
        AddFuselage(mesh);
        AddWing(mesh, new(-1.45f, 1.55f, 0), halfSpan: 4.7f);
        AddWing(mesh, new(-1.10f, -0.45f, 0), halfSpan: 4.3f);
        AddStruts(mesh);
        AddTail(mesh);
        AddWheels(mesh);
        AddPilot(mesh);
    }

    static void AddFuselage(MeshBuilder mesh)
    {
        Vector3[] spine =
        [
            new(-3.0f, 0, 0), new(-2.1f, 0, 0), new(-0.7f, 0, 0), new(0.9f, 0.03f, 0), new(2.4f, 0.13f, 0),
            new(3.7f, 0.22f, 0),
        ];
        Vector2[] radii =
            [new(0.50f, 0.54f), new(0.60f, 0.68f), new(0.58f, 0.68f), new(0.50f, 0.58f), new(0.28f, 0.36f),
                new(0.07f, 0.14f)];
        mesh.AddLoft(spine, radii, sides: 16, -Vector3.UnitZ, (_, up) => up < -0.3f ? Cream : Red);
        mesh.Tube(new(-3.25f, 0, 0), new(-2.95f, 0, 0), 0.40f, 0.53f, 16, Metal);
    }

    /// <summary>A flat loft from one tip to the other, rounded at both ends, with cream-colored tips.</summary>
    static void AddWing(MeshBuilder mesh, Vector3 middle, float halfSpan)
    {
        Vector3 At(float z) => middle + new Vector3(0, 0.035f * MathF.Abs(z), z);
        Vector3[] spine =
        [
            At(-halfSpan), At(-halfSpan + 0.45f), At(-halfSpan * 0.4f), At(0), At(halfSpan * 0.4f),
            At(halfSpan - 0.45f), At(halfSpan),
        ];
        var full = new Vector2(0.78f, 0.085f);
        var tip = new Vector2(0.34f, 0.02f);
        mesh.AddLoft(spine, [tip, full, full, full, full, full, tip], sides: 10, Vector3.UnitX,
            (along, _) => MathF.Abs(along - 0.5f) > 0.36f ? Cream : Red);
    }

    static void AddStruts(MeshBuilder mesh)
    {
        foreach (float z in (float[])[-3.2f, 3.2f])
        {
            mesh.Tube(new(-1.6f, -0.35f, z), new(-1.95f, 1.62f, z), 0.045f, 0.045f, 6, Wood);
            mesh.Tube(new(-0.6f, -0.35f, z), new(-0.95f, 1.62f, z), 0.045f, 0.045f, 6, Wood);
        }
        foreach (float z in (float[])[-0.36f, 0.36f])
        {
            mesh.Tube(new(-1.8f, 0.5f, z), new(-1.9f, 1.52f, z), 0.04f, 0.04f, 6, Metal);
            mesh.Tube(new(-0.9f, 0.5f, z), new(-1.0f, 1.52f, z), 0.04f, 0.04f, 6, Metal);
        }
    }

    static void AddTail(MeshBuilder mesh)
    {
        Vector3[] across = [new(3.25f, 0.28f, -1.5f), new(3.15f, 0.28f, -1.1f), new(3.1f, 0.28f, 0),
            new(3.15f, 0.28f, 1.1f), new(3.25f, 0.28f, 1.5f)];
        Vector2[] chords = [new(0.2f, 0.015f), new(0.46f, 0.05f), new(0.5f, 0.05f), new(0.46f, 0.05f),
            new(0.2f, 0.015f)];
        mesh.AddLoft(across, chords, sides: 8, Vector3.UnitX, (_, _) => Red);
        Vector3[] upward = [new(3.2f, 0.2f, 0), new(3.32f, 0.8f, 0), new(3.45f, 1.3f, 0), new(3.5f, 1.5f, 0)];
        mesh.AddLoft(upward, [new(0.55f, 0.05f), new(0.45f, 0.05f), new(0.32f, 0.045f), new(0.1f, 0.015f)],
            sides: 8, Vector3.UnitX, (along, _) => along > 0.45f ? Cream : Red);
    }

    static void AddWheels(MeshBuilder mesh)
    {
        foreach (float side in (float[])[-1, 1])
        {
            var hub = new Vector3(-2.0f, -1.40f, side * 0.80f);
            var halfAxle = new Vector3(0, 0, 0.1f);
            mesh.Tube(new(-2.3f, -0.5f, side * 0.35f), hub, 0.045f, 0.045f, 6, Metal);
            mesh.Tube(new(-1.5f, -0.5f, side * 0.35f), hub, 0.045f, 0.045f, 6, Metal);
            mesh.Tube(hub - halfAxle, hub + halfAxle, 0.38f, 0.38f, 16, Rubber);
            mesh.Tube(hub - halfAxle * 1.15f, hub + halfAxle * 1.15f, 0.17f, 0.17f, 12, Cream);
        }
    }

    /// <summary>As large as the seat allows, because from down here nobody could see a real one.</summary>
    static void AddPilot(MeshBuilder mesh)
    {
        const float seatX = 0.55f;
        var head = new Vector3(seatX - 0.05f, 1.27f, 0);
        mesh.Ball(new(seatX, 0.55f, 0), new(0.72f, 0.12f, 0.46f), detail: 2, Rubber);       // edge of the cockpit
        mesh.Quad(new(-0.12f, 0.58f, -0.4f), new(-0.12f, 0.58f, 0.4f), new(0.08f, 1.02f, 0.32f),
            new(0.08f, 1.02f, -0.32f), Glass);
        mesh.Ball(new(seatX, 0.72f, 0), new(0.36f, 0.50f, 0.38f), detail: 2, PenguinBlack);
        mesh.Ball(new(seatX - 0.09f, 0.72f, 0), new(0.31f, 0.44f, 0.31f), detail: 2, PenguinWhite);
        mesh.Ball(head, new(0.33f, 0.31f, 0.31f), detail: 2, PenguinBlack);
        foreach (float side in (float[])[-1, 1])
        {
            mesh.Ball(head + new Vector3(-0.09f, -0.05f, side * 0.15f), new(0.20f, 0.18f, 0.18f), detail: 2,
                PenguinWhite);
            var lens = head + new Vector3(-0.19f, 0.09f, side * 0.17f);
            mesh.Ball(lens, new(0.13f, 0.12f, 0.13f), detail: 2, Wood);
            mesh.Ball(lens + new Vector3(-0.04f, 0, side * 0.04f), new(0.11f, 0.09f, 0.11f), detail: 2, Glass);
        }
        mesh.Tube(head + new Vector3(-0.28f, -0.05f, 0), head + new Vector3(-0.66f, -0.11f, 0), 0.10f, 0, 8, Beak);
        mesh.Tube(new(seatX - 0.02f, 0.93f, 0), new(seatX - 0.03f, 1.06f, 0), 0.29f, 0.27f, 12, ScarfYellow);
    }

    static void AddPropeller(MeshBuilder mesh)
    {
        mesh.Tube(new(0.1f, 0, 0), new(-0.28f, 0, 0), 0.17f, 0, 10, Cream);
        mesh.Box(Vector3.Zero, new(0.06f, 2.7f, 0.20f), Wood);
        foreach (float end in (float[])[-1.22f, 1.22f])
            mesh.Box(new(0, end, 0), new(0.075f, 0.28f, 0.21f), ScarfYellow);
    }

    /// <summary>A long yellow ribbon in the wind of the propeller.</summary>
    void AddScarf(MeshBuilder mesh)
    {
        const int pieces = 9;
        const float pieceLength = 0.22f;
        const float width = 0.24f;
        for (int piece = 0; piece < pieces; piece++)
        {
            var (low, high) = EdgesAt(piece);
            var (nextLow, nextHigh) = EdgesAt(piece + 1);
            mesh.Quad(low, nextLow, nextHigh, high, ScarfYellow);
        }

        (Vector3 Low, Vector3 High) EdgesAt(int piece)
        {
            float loose = piece / (float)pieces;
            float up = 0.98f + 0.18f * loose + 0.16f * loose * MathF.Sin(piece * 0.9f - _time * 13);
            float across = 0.2f + 0.22f * loose * MathF.Sin(piece * 0.7f - _time * 9.5f);
            var middle = new Vector3(0.72f + piece * pieceLength, up, across);
            var half = new Vector3(0, width / 2, 0.03f);
            return (middle - half, middle + half);
        }
    }

    public void Dispose()
    {
        if (_body is { } body) Raylib.UnloadMesh(body);
        if (_propeller is { } propeller) Raylib.UnloadMesh(propeller);
        _body = null;
        _propeller = null;
        _scarf.Dispose();
    }
}
