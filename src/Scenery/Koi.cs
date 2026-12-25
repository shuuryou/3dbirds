using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// An ornamental carp, on its rounds. Our water is not transparent, so a fish below the surface could not be seen; this
/// one swims so high that its back is just out of it, which is what koi do when they think that somebody has bread.
/// </summary>
public static class Koi
{
    static readonly Vector3 White = Hex(0xF4EEE4);
    static readonly Vector3 Red = Hex(0xE0532A);
    static readonly Vector3 Gold = Hex(0xF0A030);
    static readonly Vector3 Ink = Hex(0x2C2C34);

    /// <summary>The breeds that everybody knows, as (body, patches).</summary>
    static readonly (Vector3 Body, Vector3 Patches)[] Breeds = [(White, Red), (Gold, Gold), (White, Ink), (Red, White)];

    /// <param name="center">It swims in a circle around this point, as (x, z).</param>
    /// <param name="radius">In meters; below zero it goes the other way around.</param>
    /// <param name="breed">0 white and red, 1 gold, 2 white and black, 3 red and white.</param>
    public static void Add(Stage stage, Vector2 center, float radius, float length, float speed, int breed)
    {
        if (stage.Water is not { } water) throw new InvalidOperationException("A koi needs water.");
        float start = stage.Between(0, MathF.Tau);
        float seed = stage.Between(0, 50);
        var body = BuildBody(length, Breeds[breed], seed);
        var tail = BuildTail(length, Breeds[breed].Body);
        var middle = new Vector3(center.X, water.Level, center.Y);

        Matrix4x4 Place(float time)
        {
            // It is in no hurry, and now and then in even less.
            float meters = speed * (time + 1.6f * MathF.Sin(time * 0.31f + seed));
            float angle = start + meters / radius;
            float facing = MathF.Atan2(-MathF.Sin(angle), MathF.Cos(angle)) + (radius < 0 ? MathF.PI : 0);
            float wag = 0.09f * MathF.Sin(time * 3.4f + seed);
            return Matrix4x4.CreateRotationY(facing + wag)
                * Matrix4x4.CreateTranslation(middle + OnCircle(angle, MathF.Abs(radius)));
        }

        stage.Props.Add(new Prop(body, Place));
        stage.Props.Add(new Prop(tail, time =>
            Matrix4x4.CreateRotationY(0.55f * MathF.Sin(time * 3.4f + seed - 1.2f))
            * Matrix4x4.CreateTranslation(0, 0, -length * 0.42f) * Place(time)));
    }

    static MeshBuilder BuildBody(float length, (Vector3 Body, Vector3 Patches) breed, float seed)
    {
        var mesh = new MeshBuilder();
        Vector3[] spine =
            [new(0, 0, -0.44f), new(0, 0, -0.25f), new(0, 0, 0.05f), new(0, 0, 0.32f), new(0, -0.005f, 0.5f)];
        // Wide and very flat: only the top of it shows.
        Vector2[] radii =
            [new(0.022f, 0.012f), new(0.07f, 0.03f), new(0.125f, 0.045f), new(0.10f, 0.04f), new(0.03f, 0.01f)];
        mesh.Transform = Matrix4x4.CreateScale(length);
        mesh.AddLoft(spine, radii, sides: 10, Vector3.UnitX, (along, _) =>
            Noise(along * 5.5f + seed, seed) > 0.50f ? breed.Patches : breed.Body);
        foreach (int side in new[] { -1, 1 })
        {
            mesh.Tri(new(side * 0.09f, 0.012f, 0.24f), new(side * 0.26f, 0.012f, 0.13f),
                new(side * 0.10f, 0.012f, 0.12f),
                breed.Body);
        }
        return mesh;
    }

    static MeshBuilder BuildTail(float length, Vector3 color)
    {
        var mesh = new MeshBuilder { Transform = Matrix4x4.CreateScale(length) };
        var root = new Vector3(0, 0.012f, 0.02f);
        mesh.Tri(root, new(-0.10f, 0.012f, -0.24f), new(0, 0.012f, -0.13f), color);
        mesh.Tri(root, new(0.10f, 0.012f, -0.24f), new(0, 0.012f, -0.13f), color);
        return mesh;
    }
}
