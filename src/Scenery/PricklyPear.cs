using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A cactus made of flat pads, each of which grows from the edge of another. That is all there is to it, so a method
/// that calls itself builds the whole plant.
/// </summary>
public static class PricklyPear
{
    static readonly Vector3 Pad = Hex(0x7A9A62);
    static readonly Vector3 Fruit = Hex(0xC2336B);

    /// <param name="size">Height of the first pads in meters.</param>
    /// <param name="generations">How often a pad grows on a pad.</param>
    public static void Add(Stage stage, Vector3 at, float size, int stems = 4, int generations = 3)
    {
        for (int i = 0; i < stems; i++)
        {
            var foot = at + new Vector3(stage.Between(-1, 1) * size * 1.1f, 0, stage.Between(-0.5f, 0.5f) * size);
            var up = Vector3.Normalize(new Vector3(stage.Between(-0.5f, 0.5f), 1, stage.Between(-0.2f, 0.4f)));
            AddPad(stage, foot, up, size, generations);
        }
    }

    static void AddPad(Stage stage, Vector3 foot, Vector3 up, float size, int generationsLeft)
    {
        // Each pad faces its own way, but mostly toward us, where we can see its shape.
        float turn = stage.Between(-0.9f, 0.9f);
        var facing = Vector3.Normalize(Vector3.Cross(new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn)), up));
        var across = Vector3.Cross(up, facing);
        // The rows of a matrix are where the X, Y and Z axes end up, and the last one is the origin.
        var place = new Matrix4x4(
            across.X, across.Y, across.Z, 0,
            up.X, up.Y, up.Z, 0,
            facing.X, facing.Y, facing.Z, 0,
            foot.X, foot.Y, foot.Z, 1);
        var color = Pad.Jitter(stage.Rng, 0.14f);
        stage.Solid.At(place, () =>
            stage.Solid.Ball(new(0, size * 0.48f, 0), new(size * 0.37f, size * 0.5f, size * 0.07f), detail: 1, color));

        int buds = generationsLeft > 0 ? 1 + stage.Rng.Next(2) : 2;
        for (int i = 0; i < buds; i++)
        {
            float angle = stage.Between(-0.95f, 0.95f);
            var outward = up * MathF.Cos(angle) + across * MathF.Sin(angle);
            var edge = foot + up * size * 0.48f + across * (MathF.Sin(angle) * size * 0.35f)
                + up * (MathF.Cos(angle) * size * 0.46f);
            if (generationsLeft > 0) AddPad(stage, edge, outward, size * 0.86f, generationsLeft - 1);
            else stage.Solid.Ball(edge + outward * size * 0.07f, new(size * 0.075f), detail: 0, Fruit);
        }
    }
}
