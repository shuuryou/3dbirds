using System.Numerics;
using System.Runtime.InteropServices;
using Birds3D.TimeOfDay;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>Builds non-indexed triangles on the CPU. Upload copies the vertex streams to a raylib mesh.</summary>
public sealed class MeshBuilder
{
    /// <summary>Squared distance below which a tube axis is undefined.</summary>
    const float ShortestTubeSquared = 1e-10f;

    public readonly List<Vector3> Positions = [];

    /// <summary>
    /// Zero selects a face normal computed in the shader. Explicit vertex normals support smooth shading.
    /// </summary>
    public readonly List<Vector3> Normals = [];

    public readonly List<Vector3> Colors = [];

    /// <summary>
    /// Texture coordinates encode sway and glow for scenery or part ID and follow weight for birds.
    /// </summary>
    public readonly List<Vector2> Extras = [];

    /// <summary>Two more slots for bird poses and footprint metadata. See PosedMesh.</summary>
    public readonly List<Vector4> Tangents = [];
    public readonly List<Vector2> MoreExtras = [];

    /// <summary>The fourth byte of the color of every corner, see <see cref="Switchboard"/>.</summary>
    readonly List<byte> _switches = [];

    Matrix4x4 _normalTransform = Matrix4x4.Identity;

    /// <summary>Local transform for subsequent primitives. Cache its inverse transpose once per change.</summary>
    public Matrix4x4 Transform
    {
        get;
        set
        {
            field = value;
            _normalTransform = Matrix4x4.Invert(value, out var inverse)
                ? Matrix4x4.Transpose(inverse) : Matrix4x4.Identity;
        }
    } = Matrix4x4.Identity;

    internal Vector3 ToWorldNormal(Vector3 normal) =>
        normal == Vector3.Zero ? Vector3.Zero : Vector3.Normalize(Vector3.TransformNormal(normal, _normalTransform));

    /// <summary>How much the wind moves the shapes added next; 0 is rigid.</summary>
    public float Sway;

    /// <summary>How much light the shapes added next give off themselves, such as lit windows.</summary>
    public float Glow;

    /// <summary>
    /// Optional switch controlling emission. A null switch leaves the configured glow unchanged.
    /// </summary>
    public LightSwitch? Switch;

    /// <summary>
    /// True for the pane of a window: when its <see cref="Switch"/> is off it turns into dark glass, whatever color it
    /// was given for the light behind it.
    /// </summary>
    public bool IsPane;

    /// <summary>
    /// Answers for a triangle of a <see cref="Blob"/>, by its middle and the direction it faces, whether nobody will
    /// ever see it. Filled by <see cref="Stage.WithoutHiddenSides"/>.
    /// </summary>
    public Func<Vector3, Vector3, bool>? IsHidden;

    // Only outward-wound opaque primitives qualify for one-sided scenery batches.
    internal readonly List<(int First, int End)> Outward = [];

    void MarkOutward(int first, Vector3 radii)
    {
        if (first < VertexCount && radii.X * radii.Y * radii.Z * Transform.GetDeterminant() > 0)
            Outward.Add((first, VertexCount));
    }

    public int VertexCount => Positions.Count;

    /// <summary>Reserve the main scenery streams together to avoid copying large arrays during growth.</summary>
    internal void ReserveTriangles(int count)
    {
        int vertices = checked(count * 3);
        Positions.EnsureCapacity(vertices);
        Normals.EnsureCapacity(vertices);
        Colors.EnsureCapacity(vertices);
        Extras.EnsureCapacity(vertices);
        _switches.EnsureCapacity(vertices);
    }

    /// <summary>Forgets all triangles but keeps the memory, for a mesh that is built again every frame.</summary>
    public void Clear()
    {
        Positions.Clear();
        Normals.Clear();
        Colors.Clear();
        Extras.Clear();
        Tangents.Clear();
        MoreExtras.Clear();
        _switches.Clear();
        Outward.Clear();
    }

    /// <summary>Runs <paramref name="build"/> with an extra local transform applied.</summary>
    public void At(Matrix4x4 local, Action build)
    {
        var outer = Transform;
        // System.Numerics reads left to right: first the local transform, then the one already in force.
        Transform = local * outer;
        build();
        Transform = outer;
    }

    /// <summary>Builds something around its own origin, then scales it, turns it about +Y and moves it.</summary>
    /// <param name="yawDegrees">
    /// What faced us at 0 looks to the right of the picture at 90, and to the left at -90. So a house on the left
    /// with a yaw of 50 and a house on the right with -50 both look at the middle.
    /// </param>
    public void At(Vector3 position, float yawDegrees, float scale, Action build)
    {
        var turn = Matrix4x4.CreateRotationY(yawDegrees * MathF.PI / 180f);
        At(Matrix4x4.CreateScale(scale) * turn * Matrix4x4.CreateTranslation(position), build);
    }

    public Vector3 ToWorld(Vector3 local) => Vector3.Transform(local, Transform);

    /// <summary>For directions: turned like a position, but never moved.</summary>
    public Vector3 ToWorldDir(Vector3 local) => Vector3.Normalize(Vector3.TransformNormal(local, Transform));

    /// <summary>Adds one vertex exactly as given, ignoring <see cref="Transform"/>.</summary>
    public void Raw(Vector3 position, Vector3 normal, Vector3 color, Vector2 extra)
    {
        Positions.Add(position);
        Normals.Add(normal);
        Colors.Add(color);
        Extras.Add(extra);
        _switches.Add(SwitchCode(Switch, IsPane));
    }

    /// <summary>Puts everything that is in here already on one switch.</summary>
    public void PutOnSwitch(LightSwitch lightSwitch) =>
        CollectionsMarshal.AsSpan(_switches).Fill(SwitchCode(lightSwitch, isPane: false));

    static byte SwitchCode(LightSwitch? lightSwitch, bool isPane)
    {
        if (lightSwitch == null) return Switchboard.NoSwitch;
        return (byte)(lightSwitch.Number + (isPane ? Switchboard.Pane : 0));
    }

    void AddVertex(Vector3 local, Vector3 color) => Raw(ToWorld(local), Vector3.Zero, color, new Vector2(Sway, Glow));

    public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 color) => Tri(a, b, c, color, color, color);

    /// <summary>A triangle with a color per corner; the graphics card blends them across the surface.</summary>
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 colorA, Vector3 colorB, Vector3 colorC)
    {
        AddVertex(a, colorA);
        AddVertex(b, colorB);
        AddVertex(c, colorC);
    }

    /// <summary>Four corners in order around the edge. Graphics cards only know triangles, so it becomes two.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 color)
    {
        Tri(a, b, c, color);
        Tri(a, c, d, color);
    }

    public void Box(Vector3 center, Vector3 size, Vector3 color)
    {
        var half = size / 2;

        // Corners are numbered 0..7; each bit of the number picks one side: 1 = +X, 2 = +Y, 4 = +Z.
        Vector3 Corner(int number) => center + new Vector3(
            (number & 1) == 0 ? -half.X : half.X,
            (number & 2) == 0 ? -half.Y : half.Y,
            (number & 4) == 0 ? -half.Z : half.Z);

        Quad(Corner(0), Corner(1), Corner(3), Corner(2), color); // back
        Quad(Corner(4), Corner(5), Corner(7), Corner(6), color); // front
        Quad(Corner(0), Corner(1), Corner(5), Corner(4), color); // bottom
        Quad(Corner(2), Corner(3), Corner(7), Corner(6), color); // top
        Quad(Corner(0), Corner(2), Corner(6), Corner(4), color); // left
        Quad(Corner(1), Corner(3), Corner(7), Corner(5), color); // right
    }

    /// <summary>A tapered cylinder between two points; an end radius of zero gives a cone.</summary>
    public void Tube(Vector3 start, Vector3 end, float startRadius, float endRadius, int sides, Vector3 color,
        bool caps = true, Vector3? endColor = null)
    {
        var axis = end - start;
        if (axis.LengthSquared() < ShortestTubeSquared) return;
        axis = Vector3.Normalize(axis);

        var (across, around) = CircleAround(axis);
        var farColor = endColor ?? color;

        for (int i = 0; i < sides; i++)
        {
            float angle = i * MathF.Tau / sides;
            float nextAngle = (i + 1) * MathF.Tau / sides;
            var rim = across * MathF.Cos(angle) + around * MathF.Sin(angle);
            var nextRim = across * MathF.Cos(nextAngle) + around * MathF.Sin(nextAngle);

            var startA = start + rim * startRadius;
            var startB = start + nextRim * startRadius;
            var endA = end + rim * endRadius;
            var endB = end + nextRim * endRadius;

            Tri(startA, startB, endB, color, color, farColor);
            if (endRadius > 0) Tri(startA, endB, endA, color, farColor, farColor);
            if (caps && startRadius > 0) Tri(start, startA, startB, color);
            if (caps && endRadius > 0) Tri(end, endA, endB, farColor);
        }
    }

    /// <summary>
    /// Two directions at right angles to an axis and to each other. They span the circle around it: cosine times the
    /// first plus sine times the second is a point on its rim, and a tube has its edges there.
    /// </summary>
    /// <param name="axis">Length 1.</param>
    public static (Vector3 Across, Vector3 Around) CircleAround(Vector3 axis)
    {
        // The helper must not be parallel to the axis.
        var helper = MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
        var across = Vector3.Normalize(Vector3.Cross(axis, helper));
        return (across, Vector3.Cross(axis, across));
    }

    /// <summary>
    /// A bent tube with a smooth surface, such as an arm or a neck: a curve through the points of a path, with a
    /// radius at each. Unlike the other shapes it is not faceted, because it stores its own normals: on a round tube
    /// they simply point away from the middle.
    /// </summary>
    /// <param name="helper">Any direction that the path never takes; +X if left out.</param>
    public void Hose(Vector3[] path, float[] radii, int sides, Vector3 color, Vector3? helper = null)
    {
        const int stepsPerPoint = 4;
        int steps = (path.Length - 1) * stepsPerPoint;

        void AddRimVertex(int step, int side)
        {
            float place = step / (float)stepsPerPoint;
            var center = Mathematics.PointOnCurve(path, place);
            var axis = Mathematics.PointOnCurve(path, place + 0.1f) - Mathematics.PointOnCurve(path, place - 0.1f);
            var across = Vector3.Normalize(Vector3.Cross(axis, helper ?? Vector3.UnitX));
            var around = Vector3.Normalize(Vector3.Cross(axis, across));
            float angle = side * MathF.Tau / sides;
            var outward = across * MathF.Cos(angle) + around * MathF.Sin(angle);
            float radius = Mathematics.Sample(radii, step / (float)steps);
            Raw(ToWorld(center + outward * radius), ToWorldNormal(outward), color, new Vector2(Sway, Glow));
        }

        for (int step = 0; step < steps; step++)
        {
            for (int side = 0; side < sides; side++)
            {
                AddRimVertex(step, side);
                AddRimVertex(step + 1, side);
                AddRimVertex(step + 1, side + 1);
                AddRimVertex(step, side);
                AddRimVertex(step + 1, side + 1);
                AddRimVertex(step, side + 1);
            }
        }
    }

    /// <summary>
    /// A lumpy ball: foliage, rocks, snow heaps. <paramref name="color"/> is asked once per triangle, with the
    /// direction of that triangle seen from the center.
    /// </summary>
    public void Blob(Vector3 center, Vector3 radii, int detail, float lumpiness, int seed,
        Func<Vector3, Vector3> color)
    {
        Vector3 Surface(Vector3 direction)
        {
            float bump = lumpiness * (Hash(direction, seed) * 2f - 1f);
            return center + direction * radii * (1f + bump);
        }

        int first = VertexCount;
        foreach (var (a, b, c) in IcoSphere.Triangles(detail))
        {
            var middle = Vector3.Normalize(a + b + c);
            // Ask for the color in any case: it may take a random number, and the next triangle counts on that.
            var shade = color(middle);
            if (FacesNobody(Surface(a), Surface(b), Surface(c), middle)) continue;
            Tri(Surface(a), Surface(b), Surface(c), shade);
        }
        if (IsHidden == null && MathF.Abs(lumpiness) < 1) MarkOutward(first, radii);
    }

    /// <param name="outward">Roughly the way out, because a triangle by itself does not know which side that
    /// is.</param>
    bool FacesNobody(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
    {
        if (IsHidden == null) return false;
        var normal = Vector3.Cross(b - a, c - a);
        if (Vector3.Dot(normal, outward) < 0) normal = -normal;
        return IsHidden(ToWorld((a + b + c) / 3), ToWorldNormal(normal));
    }

    /// <summary>A perfectly smooth egg: a ball that is stretched differently in each direction.</summary>
    public void Ball(Vector3 center, Vector3 radii, int detail, Vector3 color)
    {
        // About six triangles share every corner, so first the corners, and then the triangles between them.
        var ball = IcoSphere.Indexed(detail);
        Span<(Vector3 Position, Vector3 Normal)> corners = ball.Corners.Length <= 256
            ? stackalloc (Vector3, Vector3)[ball.Corners.Length]
            : new (Vector3, Vector3)[ball.Corners.Length];
        for (int i = 0; i < corners.Length; i++)
        {
            var direction = ball.Corners[i];
            // Stretching a ball turns its normals the other way: a flattened ball faces up almost everywhere.
            corners[i] = (ToWorld(center + direction * radii), ToWorldNormal(direction / radii));
        }
        var extra = new Vector2(Sway, Glow);
        int first = VertexCount;
        foreach (int number in ball.Order)
            Raw(corners[number].Position, corners[number].Normal, color, extra);
        MarkOutward(first, radii);
    }

    /// <summary>
    /// A repeatable "random" number in 0..1 for a direction. Triangles that share a corner get the same answer for it,
    /// so a lumpy ball has no cracks. The large primes only serve to scramble the bits.
    /// </summary>
    static float Hash(Vector3 direction, int seed)
    {
        int x = (int)MathF.Round(direction.X * 512);
        int y = (int)MathF.Round(direction.Y * 512);
        int z = (int)MathF.Round(direction.Z * 512);
        uint hash = (uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791 ^ seed * 2654435);
        hash ^= hash >> 13;
        hash *= 0x5bd1e995;
        hash ^= hash >> 15;
        return (hash & 0xffff) / 65535f;
    }

    /// <summary>
    /// Copies the triangles to the graphics card and returns a handle to them. Needs an open window, because the
    /// window owns the connection to the card. Whoever calls this must call Raylib.UnloadMesh once, before the
    /// window closes: the garbage collector knows nothing about memory on the card.
    /// </summary>
    /// <param name="willChange">True for a mesh that gets new positions later, see <see cref="FlexibleMesh"/>.</param>
    public Mesh Upload(bool willChange = false)
    {
        var mesh = new Mesh(VertexCount, VertexCount / 3);
        mesh.AllocVertices();
        mesh.AllocNormals();
        mesh.AllocColors();
        mesh.AllocTexCoords();

        var positions = mesh.VerticesAs<Vector3>();
        var normals = mesh.NormalsAs<Vector3>();
        var colors = mesh.ColorsAs<Color>();
        var extras = mesh.TexCoordsAs<Vector2>();
        for (int i = 0; i < VertexCount; i++)
        {
            positions[i] = Positions[i];
            normals[i] = Normals[i];
            colors[i] = PackedColor(i);
            extras[i] = Extras[i];
        }
        if (Tangents.Count > 0) FillExtraSlots(ref mesh);

        // A mesh that will not be changed afterward can go into the fastest memory the driver has.
        Raylib.UploadMesh(ref mesh, willChange);
        FreeCopies(ref mesh);
        return mesh;
    }

    /// <summary>
    /// <see cref="Upload"/> for triangles that nobody needs in ordinary memory afterward. The builder is empty then.
    /// </summary>
    public Mesh MoveToCard()
    {
        var mesh = Upload();
        Clear();
        TrimExcess();
        return mesh;
    }

    /// <summary>A list that has grown keeps room for more. This gives back what is not in use.</summary>
    public void TrimExcess()
    {
        Positions.TrimExcess();
        Normals.TrimExcess();
        Colors.TrimExcess();
        Extras.TrimExcess();
        Tangents.TrimExcess();
        MoreExtras.TrimExcess();
        _switches.TrimExcess();
        Outward.TrimExcess();
    }

    /// <summary>
    /// Release CPU vertex buffers after upload. Null the pointers to prevent double frees in UnloadMesh.
    /// Indexed meshes retain their indices because raylib uses that pointer to choose the draw call.
    /// </summary>
    internal static unsafe void FreeCopies(ref Mesh mesh)
    {
        Raylib.MemFree(mesh.Vertices);
        Raylib.MemFree(mesh.Normals);
        Raylib.MemFree(mesh.Colors);
        Raylib.MemFree(mesh.TexCoords);
        Raylib.MemFree(mesh.Tangents);
        Raylib.MemFree(mesh.TexCoords2);
        mesh.Vertices = null;
        mesh.Normals = null;
        mesh.Colors = null;
        mesh.TexCoords = null;
        mesh.Tangents = null;
        mesh.TexCoords2 = null;
    }

    void FillExtraSlots(ref Mesh mesh)
    {
        mesh.AllocTangents();
        mesh.AllocTexCoords2();
        var tangents = mesh.TangentsAs<Vector4>();
        var moreExtras = mesh.TexCoords2As<Vector2>();
        for (int i = 0; i < VertexCount; i++)
        {
            tangents[i] = Tangents[i];
            moreExtras[i] = MoreExtras[i];
        }
    }

    internal Color PackedColor(int i) => ToBytes(Colors[i], _switches[i]);

    static Color ToBytes(Vector3 color, byte lightSwitch)
    {
        var rounded = Vector3.Clamp(color, Vector3.Zero, Vector3.One) * 255f + new Vector3(0.5f);
        return new Color((byte)rounded.X, (byte)rounded.Y, (byte)rounded.Z, lightSwitch);
    }
}
