using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Farmyard;

/// <summary>
/// A cockerel that cannot decide where the wind comes from. All of it is cut from one sheet of iron, so it is a
/// drawing rather than a body: flat outlines in the plane of X and Y, with the bill toward +X.
/// </summary>
static class WeatherVane
{
    const float PoleHeight = 1.1f;          // meters

    static readonly Vector3 Iron = Hex(0x33302E);

    /// <summary>Around the body, from under the tail over the back, the neck and the head to the belly.</summary>
    static readonly Vector2[] Bird =
    [
        new(-0.30f, 0.34f), new(-0.12f, 0.36f), new(0.04f, 0.44f), new(0.10f, 0.60f), new(0.15f, 0.70f),
        new(0.24f, 0.72f), new(0.30f, 0.66f), new(0.29f, 0.58f), new(0.31f, 0.44f), new(0.28f, 0.30f),
        new(0.16f, 0.19f), new(0, 0.15f), new(-0.18f, 0.20f),
    ];

    /// <summary>From here a straight line reaches every point of that outline without crossing it.</summary>
    static readonly Vector2 Heart = new(0.14f, 0.40f);

    public static void Mount(Stage stage, Vector3 at)
    {
        var top = at + new Vector3(0, PoleHeight, 0);
        stage.Solid.Tube(at, top, 0.03f, 0.03f, 5, Iron);

        var vane = new MeshBuilder();
        AddArrow(vane);
        AddCockerel(vane);
        var place = Matrix4x4.CreateTranslation(top);
        stage.Props.Add(new Prop(vane, time =>
        {
            float swing = 0.5f * MathF.Sin(time * 0.23f) + 0.22f * MathF.Sin(time * 0.9f);
            return Matrix4x4.CreateRotationY(0.4f + swing) * place;
        }));
    }

    static void AddArrow(MeshBuilder mesh)
    {
        mesh.Tube(new(-0.6f, 0, 0), new(0.55f, 0, 0), 0.02f, 0.02f, 4, Iron);
        mesh.Tri(new(0.75f, 0, 0), new(0.5f, 0.10f, 0), new(0.5f, -0.10f, 0), Iron);
    }

    static void AddCockerel(MeshBuilder mesh)
    {
        // A fan of triangles around the heart fills the outline.
        for (int i = 0; i < Bird.Length; i++)
            AddTriangle(mesh, Heart, Bird[i], Bird[(i + 1) % Bird.Length]);
        AddTriangle(mesh, new(0.29f, 0.69f), new(0.43f, 0.63f), new(0.29f, 0.61f));             // bill
        AddTriangle(mesh, new(0.24f, 0.60f), new(0.32f, 0.61f), new(0.30f, 0.49f));             // wattle
        AddTriangle(mesh, new(0.11f, 0.64f), new(0.19f, 0.71f), new(0.07f, 0.80f));             // comb, three teeth
        AddTriangle(mesh, new(0.14f, 0.69f), new(0.25f, 0.71f), new(0.17f, 0.87f));
        AddTriangle(mesh, new(0.21f, 0.71f), new(0.29f, 0.68f), new(0.28f, 0.84f));
        AddTriangle(mesh, new(-0.05f, 0.20f), new(0.12f, 0.20f), new(0.03f, 0));                // the one leg he needs

        // The tail: long sickles that rise from the back and fall over behind.
        AddSickle(mesh, new(-0.05f, 0.30f), new(-0.24f, 0.92f), new(-0.56f, 0.70f));
        AddSickle(mesh, new(-0.10f, 0.28f), new(-0.42f, 0.78f), new(-0.66f, 0.46f));
        AddSickle(mesh, new(-0.14f, 0.25f), new(-0.46f, 0.52f), new(-0.62f, 0.24f));
    }

    static void AddTriangle(MeshBuilder mesh, Vector2 a, Vector2 b, Vector2 c) =>
        mesh.Tri(new(a, 0), new(b, 0), new(c, 0), Iron);

    /// <summary>
    /// A curved feather that ends in a point. The curve is a Bézier: it leaves the root in the direction of
    /// <paramref name="pull"/> and arrives at the tip coming from there, without ever touching it.
    /// </summary>
    static void AddSickle(MeshBuilder mesh, Vector2 root, Vector2 pull, Vector2 tip)
    {
        const int pieces = 8;
        const float halfWidth = 0.065f;

        (Vector2 Outer, Vector2 Inner) EdgesAt(float share)
        {
            var middle = Vector2.Lerp(Vector2.Lerp(root, pull, share), Vector2.Lerp(pull, tip, share), share);
            var forward = Vector2.Normalize(Vector2.Lerp(pull - root, tip - pull, share));
            var aside = new Vector2(forward.Y, -forward.X) * halfWidth * MathF.Sqrt(1 - share);
            return (middle + aside, middle - aside);
        }

        for (int piece = 0; piece < pieces; piece++)
        {
            var here = EdgesAt(piece / (float)pieces);
            var next = EdgesAt((piece + 1f) / pieces);
            AddTriangle(mesh, here.Outer, next.Outer, next.Inner);
            AddTriangle(mesh, here.Outer, next.Inner, here.Inner);
        }
    }
}
