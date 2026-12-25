using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A gas lantern on a cast-iron post, lit. It adds a real <see cref="Lamp"/> to the stage, of which there can only be
/// a few, so use it nearby and make do with glowing dots in the distance.
/// </summary>
public static class StreetLamp
{
    const int Sides = 6;

    static readonly Vector3 Iron = Hex(0x26332F);
    static readonly Vector3 Flame = Hex(0xFFD08A);
    static readonly Vector3 LightColor = Hex(0xFFB866);

    /// <param name="height">Meters, up to the glass.</param>
    public static void Add(Stage stage, Vector3 at, float height, List<Perch>? perches, float power = 26)
    {
        stage.Solid.At(Matrix4x4.CreateTranslation(at), () =>
        {
            AddPost(stage.Solid, height);
            AddLantern(stage.Solid, height);
        });
        var glass = at + new Vector3(0, height + 0.32f, 0);
        stage.Lamps.Add(new Lamp(glass, LightColor, power, Halo: 1.5f));
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, height / 2, 0), new(0.35f, height * 0.62f, 0.35f)));

        if (perches == null) return;
        perches.Add(new Perch(at + new Vector3(0, height + 1.06f, 0), Vector3.UnitY));
        foreach (int side in new[] { -1, 1 })
            perches.Add(new Perch(at + new Vector3(side * 0.48f, height - 0.52f, 0), Vector3.UnitY));
    }

    static void AddPost(MeshBuilder mesh, float height)
    {
        Vector3 Up(float y) => new(0, y, 0);
        mesh.Tube(Up(-0.1f), Up(0.25f), 0.22f, 0.20f, 8, Iron);
        mesh.Tube(Up(0.25f), Up(0.95f), 0.13f, 0.10f, 8, Iron);
        mesh.Tube(Up(0.95f), Up(1.05f), 0.14f, 0.14f, 8, Iron);
        mesh.Tube(Up(1.05f), Up(height), 0.065f, 0.05f, 8, Iron);
        // The bar on which the lamplighter leaned his ladder. Pigeons have found another use for it.
        float bar = height - 0.55f;
        mesh.Tube(new(-0.62f, bar, 0), new(0.62f, bar, 0), 0.03f, 0.03f, 5, Iron);
        foreach (int side in new[] { -1, 1 })
            mesh.Tube(new(side * 0.40f, bar, 0), new(0, bar - 0.38f, 0), 0.018f, 0.018f, 4, Iron);
    }

    /// <summary>Glass that widens upward, in an iron frame, with a hat on.</summary>
    static void AddLantern(MeshBuilder mesh, float height)
    {
        const float narrow = 0.15f;
        const float wide = 0.27f;
        float bottom = height + 0.06f;
        float top = height + 0.62f;
        mesh.Tube(new(0, height - 0.03f, 0), new(0, bottom, 0), 0.06f, narrow, Sides, Iron);
        mesh.Glow = 2.4f;
        mesh.Tube(new(0, bottom, 0), new(0, top, 0), narrow, wide, Sides, Flame, caps: false);
        mesh.Glow = 0;
        for (int i = 0; i < Sides; i++)
        {
            float angle = i * MathF.Tau / Sides;
            mesh.Tube(OnCircle(angle, narrow, bottom), OnCircle(angle, wide, top), 0.016f, 0.016f, 3, Iron);
        }
        mesh.Tube(new(0, top, 0), new(0, top + 0.26f, 0), wide + 0.07f, 0.09f, Sides, Iron);
        mesh.Tube(new(0, top + 0.26f, 0), new(0, height + 1.06f, 0), 0.10f, 0.05f, Sides, Iron);
    }
}
