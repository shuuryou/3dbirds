using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Scenery;

/// <summary>
/// Geraniums in a box or a pot: a heap of loose triangles, green ones below and red ones on top. The eye does the rest.
/// Works inside <see cref="MeshBuilder.At(Vector3, float, float, Action)"/>, so it can hang on a turned house.
/// </summary>
public static class FlowerBox
{
    static readonly Vector3 Clay = Paint.Hex(0xB5623C);

    /// <param name="at">Middle of the bottom of the box.</param>
    public static void Add(Stage stage, Vector3 at, float width, Vector3 petals, Vector3 leaves)
    {
        stage.Solid.Box(at + new Vector3(0, 0.09f, 0), new(width, 0.18f, 0.20f), Clay);
        AddPlants(stage, at + new Vector3(0, 0.20f, 0), new(width / 2, 0.16f, 0.14f), (int)(width * 26), petals,
            leaves);
    }

    /// <param name="at">On the ground.</param>
    /// <param name="size">Radius of the pot in meters.</param>
    public static void AddPot(Stage stage, Vector3 at, float size, Vector3 petals, Vector3 leaves)
    {
        Vector3 Up(float share) => at + new Vector3(0, share * size, 0);
        stage.Solid.Tube(at, Up(1.5f), size * 0.68f, size, 12, Clay);
        stage.Solid.Tube(Up(1.35f), Up(1.62f), size * 1.10f, size * 1.12f, 12, Clay * 1.06f);
        AddPlants(stage, Up(2.1f), new Vector3(1.25f, 0.95f, 1.25f) * size, (int)(size * 330), petals, leaves);
    }

    static void AddPlants(Stage stage, Vector3 middle, Vector3 radii, int count, Vector3 petals, Vector3 leaves)
    {
        var mesh = stage.Solid;
        mesh.Sway = 0.35f;
        for (int i = 0; i < count; i++)
        {
            bool isFlower = i % 5 < 2;
            var direction = Vector3.Normalize(new Vector3(
                stage.Between(-1, 1), stage.Between(isFlower ? -0.1f : -0.5f, 1), stage.Between(-0.6f, 1)));
            var place = middle + direction * radii * stage.Between(isFlower ? 0.9f : 0.6f, isFlower ? 1.15f : 1);
            var color = (isFlower ? petals : leaves).Jitter(stage.Rng, 0.22f);
            AddTuft(stage, place, isFlower ? 0.062f : 0.095f, color);
        }
        mesh.Sway = 0;
    }

    /// <summary>A little kite, turned at random.</summary>
    static void AddTuft(Stage stage, Vector3 at, float size, Vector3 color)
    {
        float turn = stage.Between(0, MathF.Tau);
        var across = new Vector3(MathF.Cos(turn), MathF.Sin(turn), stage.Between(-0.5f, 0.5f)) * size;
        var along = new Vector3(-MathF.Sin(turn), MathF.Cos(turn), stage.Between(-0.5f, 0.5f)) * size;
        stage.Solid.Quad(at - across, at - along, at + across, at + along, color);
    }
}
