using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Scenery;

/// <summary>Wild flowers: a thin stem with a few petals around a heart, nodding in the wind.</summary>
public static class Flowers
{
    const int Petals = 5;

    static readonly Vector3 Stem = Paint.Hex(0x5E7A3C);

    /// <param name="spread">Radius of the patch in meters.</param>
    /// <param name="size">Radius of one flower in meters.</param>
    /// <param name="cup">0 is flat as a daisy, 1 stands up like a poppy.</param>
    public static void Add(Stage stage, Vector3 at, int count, float height, float size, Vector3 petals,
        Vector3 heart, float spread, float cup)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = stage.Between(0, MathF.Tau);
            float distance = MathF.Sqrt(stage.Rng.NextSingle()) * spread;
            var foot = stage.OnGround(at.X + MathF.Cos(angle) * distance, at.Z + MathF.Sin(angle) * distance);
            var lean = new Vector3(stage.Between(-0.15f, 0.15f), 1, stage.Between(-0.1f, 0.15f));
            var top = foot + lean * height * stage.Between(0.7f, 1.1f);
            AddFlower(stage, foot, top, size * stage.Between(0.8f, 1.2f), petals, heart, cup);
        }
    }

    static void AddFlower(Stage stage, Vector3 foot, Vector3 top, float size, Vector3 petals, Vector3 heart, float cup)
    {
        var mesh = stage.Solid;
        var halfWidth = new Vector3(0.012f, 0, 0);
        mesh.Tri(foot - halfWidth, foot + halfWidth, top, Stem);

        // Tilted toward the viewer a little, or we would only see the edge.
        float turn = stage.Between(0, MathF.Tau);
        var shade = petals.Jitter(stage.Rng, 0.12f);
        Vector3 Rim(float step) =>
            OnCircle(turn + step * MathF.Tau / Petals, size) + new Vector3(0, cup * size * 0.8f, 0);

        mesh.At(Matrix4x4.CreateRotationX(0.75f) * Matrix4x4.CreateTranslation(top), () =>
        {
            for (int i = 0; i < Petals; i++)
            {
                mesh.Tri(default, Rim(i), Rim(i + 0.55f), shade * 0.8f, shade, shade);
                mesh.Tri(default, Rim(i + 0.55f), Rim(i + 1), shade * 0.8f, shade, shade * 0.92f);
            }
            var middle = new Vector3(0, size * (0.12f + 0.2f * cup), 0);
            mesh.Tri(middle + OnCircle(0, size * 0.32f), middle + OnCircle(2.1f, size * 0.32f),
                middle + OnCircle(4.2f, size * 0.32f), heart);
        });
    }
}
