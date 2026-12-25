using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A canoe, the same at both ends, with its length along Z and the surface of the water at Y = 0. The hull is one
/// formula, used twice: once for the painted outside and once, a finger's breadth smaller, for the ribs inside.
/// Draw the hull with <see cref="SurfaceKind.Glossy"/>.
/// </summary>
public static class Canoe
{
    const float HalfLength = 2.55f;         // meters
    const float HalfWidth = 0.50f;
    const int Sections = 26;
    const int Around = 12;

    static readonly Vector3 Ash = Hex(0xC79A62);
    static readonly Vector3 Cedar = Hex(0xA9713F);

    /// <param name="along">-1 at one end, 1 at the other.</param>
    static float RimHeight(float along) => 0.30f + 0.36f * MathF.Pow(MathF.Abs(along), 3.2f);

    /// <param name="around">-1 is the left rim, 0 the keel, 1 the right rim.</param>
    static Vector3 Hull(float along, float around, float shrink)
    {
        float width = HalfWidth * MathF.Pow(MathF.Max(1 - along * along, 0), 0.62f) * shrink;
        float keel = -0.14f + 0.22f * MathF.Pow(MathF.Abs(along), 7) + (1 - shrink) * 0.4f;
        // A high power gives a flat bottom and upright sides.
        float up = MathF.Pow(MathF.Abs(around), 2.6f);
        float flare = MathF.Sin(MathF.Abs(around) * MathF.PI / 2) * MathF.Sign(around);
        // The ends curl back a little above the water.
        float length = HalfLength * (1 + 0.04f * MathF.Sin(up * MathF.PI));
        return new Vector3(width * flare, float.Lerp(keel, RimHeight(along), up), along * length);
    }

    public static MeshBuilder BuildHull(Vector3 paint)
    {
        var mesh = new MeshBuilder();
        mesh.AddSurface(Around, Sections, (u, v) => Hull(1 - v * 2, u * 2 - 1, shrink: 1), (_, _, _) => paint);
        return mesh;
    }

    /// <summary>Everything that is bare wood: the inside, the rims, two seats, a yoke, and the paddle.</summary>
    public static MeshBuilder BuildWood()
    {
        var mesh = new MeshBuilder();
        mesh.AddSurface(Around, Sections, (u, v) => Hull(v * 2 - 1, u * 2 - 1, shrink: 0.95f),
            (_, v, _) => (int)(v * Sections) % 2 == 0 ? Cedar : Cedar * 0.82f);
        for (int i = 0; i < Sections; i++)
        {
            float from = i * 2f / Sections - 1;
            float to = (i + 1) * 2f / Sections - 1;
            foreach (int side in new[] { -1, 1 })
                mesh.Tube(Hull(from, side, 1), Hull(to, side, 1), 0.028f, 0.028f, 5, Ash, caps: false);
        }
        foreach (float along in new[] { -0.55f, 0, 0.50f })
        {
            float depth = along == 0 ? 0.08f : 0.24f;
            var rib = Hull(along, 0.93f, 1);
            // A canoe is narrower toward its ends and its keel, so the far edge of a seat decides how wide it can be.
            float farEdge = MathF.Abs(along) + depth / 2 / HalfLength;
            float halfWidth = Hull(farEdge, 0.86f, shrink: 0.95f).X;
            mesh.Box(rib with { X = 0 }, new Vector3(halfWidth * 2, 0.035f, depth), Ash);
        }
        // The paddle leans on the yoke, ready to go.
        var grip = new Vector3(0.30f, 0.36f, -0.75f);
        var blade = new Vector3(-0.10f, 0.42f, 0.55f);
        var end = new Vector3(-0.28f, 0.36f, 1.15f);
        mesh.Tube(grip, blade, 0.020f, 0.020f, 6, Ash);
        mesh.Tube(blade, end, 0.03f, 0.085f, 6, Ash * 1.1f);
        return mesh;
    }

    /// <param name="yaw">In degrees.</param>
    /// <param name="at">On the surface of the water.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, Vector3 paint)
    {
        var place = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateTranslation(at);
        Matrix4x4 Float(float time)
        {
            // An empty canoe weighs nothing, and shows it.
            var nod = Matrix4x4.CreateFromYawPitchRoll(0.03f * MathF.Sin(time * 0.31f), 0.006f * MathF.Sin(time * 0.9f),
                0.035f * MathF.Sin(time * 0.7f));
            return nod * Matrix4x4.CreateTranslation(0, 0.012f * MathF.Sin(time * 1.1f), 0) * place;
        }
        stage.Props.Add(new Prop(BuildHull(paint), Float, SurfaceKind.Glossy));
        stage.Props.Add(new Prop(BuildWood(), Float));
    }
}
