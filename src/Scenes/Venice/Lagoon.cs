using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Venice;

/// <summary>
/// What goes on out there: the edge of the city on the horizon, a water bus, sails, and timber dolphins.
/// </summary>
static class Lagoon
{
    static readonly Vector3[] Plaster =
        [Hex(0xE3B27C), Hex(0xD98E6A), Hex(0xE8C9A0), Hex(0xCF7F5E), Hex(0xEAD9BC), Hex(0xD9A07E)];
    static readonly Vector3 Tiles = Hex(0xB9704E);
    static readonly Vector3 Timber = Hex(0x6B5442);

    /// <summary>
    /// A strip of houses, so far off that each is a colored box with a lid. A few towers keep it from being a hedge.
    /// </summary>
    public static void RaiseHorizon(Stage stage, float waterLevel)
    {
        const float z = -250;
        for (float x = -210; x < 215;)
        {
            float width = stage.Between(6, 13);
            float height = stage.Between(6, 12);
            var foot = new Vector3(x + width / 2, waterLevel, z + stage.Between(-8, 8));
            var color = Plaster[stage.Rng.Next(Plaster.Length)].Jitter(stage.Rng, 0.10f);
            stage.Solid.Box(foot + new Vector3(0, height / 2, 0), new(width, height, 9), color);
            stage.Solid.Box(foot + new Vector3(0, height + 0.7f, 0), new(width + 0.8f, 1.6f, 9), Tiles);
            x += width + (stage.Rng.Next(5) == 0 ? stage.Between(3, 10) : 0);
        }
        foreach (var (x, height) in new[] { (22f, 34f), (118f, 40f), (150f, 27f), (-60f, 36f) })
        {
            var foot = new Vector3(x, waterLevel, z - 10);
            stage.Solid.Box(foot + new Vector3(0, height * 0.45f, 0), new(5, height * 0.9f, 5), Hex(0xC98467));
            stage.Solid.Tube(foot + new Vector3(0, height * 0.9f, 0), foot + new Vector3(0, height * 1.15f, 0),
                3.4f, 0.1f, 4, Hex(0xE8E0D0));
        }
    }

    // ---- Traffic ------------------------------------------------------------------------------------------

    /// <summary>
    /// The number 1 to wherever it goes, half full. It takes two minutes from one side to the other, and pulls
    /// a white line behind it.
    /// </summary>
    public static void RunWaterBus(Stage stage, float waterLevel)
    {
        var mesh = new MeshBuilder();
        var cream = Hex(0xF2EDE0);
        var hull = Hex(0x2D3B44);
        mesh.Box(new(0, 0.55f, 0), new(17, 1.1f, 3.6f), hull);
        mesh.Tri(new(8.5f, 1.1f, -1.8f), new(8.5f, 1.1f, 1.8f), new(11, 1.25f, 0), hull);
        mesh.Quad(new(8.5f, 0, 1.8f), new(8.5f, 1.1f, 1.8f), new(11, 1.25f, 0), new(10, 0, 0), hull);
        mesh.Box(new(0, 1.2f, 0), new(17.4f, 0.22f, 3.8f), cream);
        mesh.Box(new(-1, 3.25f, 0), new(14, 0.20f, 3.8f), cream);
        mesh.Box(new(3, 2.2f, 0), new(4.6f, 2.0f, 3.0f), cream);
        mesh.Box(new(3, 2.4f, 0), new(4.7f, 0.9f, 3.1f), Hex(0x4A5F6A));
        for (float x = -7.5f; x < 1; x += 1.7f)
            mesh.Box(new(x, 2.2f, 0), new(0.14f, 2.0f, 3.4f), cream);
        mesh.Box(new(5.6f, 3.9f, 0), new(2.2f, 1.3f, 2.0f), cream);
        mesh.Box(new(5.9f, 4.0f, 0), new(2.0f, 0.6f, 2.1f), Hex(0x3A4C56));
        for (int i = 0; i < 9; i++)         // passengers: a colored coat with a head on it
        {
            var at = new Vector3(-7 + i * 0.9f, 1.3f, i % 2 * 1.4f - 0.3f);
            mesh.Box(at + new Vector3(0, 0.55f, 0), new(0.45f, 1.1f, 0.3f), Plaster[i % 6] * (i % 3 == 0 ? 0.6f : 1));
            mesh.Ball(at + new Vector3(0, 1.28f, 0), new(0.16f, 0.19f, 0.16f), detail: 1, Hex(0xE0B594));
        }
        for (int i = 0; i < 9; i++)         // the wake
        {
            float back = -8.5f - i * 3.2f;
            float half = 1.3f + i * 0.35f;
            var foam = Hex(0xE6F2F0);
            mesh.Quad(new(back, 0.05f, half), new(back - 3.0f + i * 0.2f, 0.05f, half + 0.3f),
                new(back - 3.0f + i * 0.2f, 0.05f, half - 0.35f + i * 0.03f), new(back, 0.05f, half - 0.5f), foam);
        }
        stage.Props.Add(new Prop(mesh, time =>
        {
            const float speed = 1.9f;       // meters per second
            const float start = 23;         // when the scene opens it is just crossing the gap between the houses
            // On the right it leaves the picture, wake and all, even on a very wide screen. On the left the next round
            // begins behind the houses.
            const float reach = 140;
            float x = (time * speed + start + reach) % (2 * reach) - reach;
            return Matrix4x4.CreateTranslation(x, waterLevel + 0.06f * MathF.Sin(time * 1.1f), -88);
        }));
    }

    /// <summary>White triangles that lean away from the wind and hardly move at all.</summary>
    public static void SetSails(Stage stage, float waterLevel)
    {
        const float speed = 0.35f;          // meters per second, to the left
        // Behind the houses on the left they turn into the next boats, which come out behind the houses on the right.
        const float left = -60;
        const float right = 200;
        foreach (var (x, z, size) in new[] { (66f, -170f, 1.5f), (30f, -205f, 1.7f), (88f, -190f, 1.6f) })
        {
            var mesh = new MeshBuilder();
            var sail = Hex(0xFBF7EC);
            mesh.Box(new(0, 0.4f, 0), new(6, 0.8f, 1.6f), Hex(0xE9E2D2));
            mesh.Tri(new(0.1f, 1.2f, 0), new(-3.0f, 1.2f, 0), new(0.1f, 9.5f, 0), sail);
            mesh.Tri(new(0.4f, 1.0f, 0), new(3.2f, 1.0f, 0), new(0.3f, 8.0f, 0), sail * 0.95f);
            stage.Props.Add(new Prop(mesh, time =>
            {
                float sailed = (right - x + speed * time) % (right - left);
                return Matrix4x4.CreateRotationX(0.12f + 0.03f * MathF.Sin(time * 0.8f + x))
                    * Matrix4x4.CreateScale(size)
                    * Matrix4x4.CreateTranslation(right - sailed, waterLevel, z);
            }));
        }
    }

    /// <summary>
    /// Three rough trunks that lean together and are bound with iron. They mark the channel, and every one of them
    /// belongs to a gull.
    /// </summary>
    public static void DriveDolphin(Stage stage, Vector3 at, float height, List<Flocking.Perch>? perches)
    {
        for (int i = 0; i < 3; i++)
        {
            float angle = i * MathF.Tau / 3 + 0.5f;
            var foot = at + OnCircle(angle, 0.52f, -1.4f);
            var top = at + OnCircle(angle, 0.17f, height + (i == 0 ? 0.45f : 0));
            stage.Solid.Tube(foot, top, 0.21f, 0.17f, 8, Timber.Jitter(stage.Rng, 0.1f));
            stage.Solid.Tube(foot, Vector3.Lerp(foot, top, 0.52f), 0.225f, 0.20f, 8, Hex(0x3F4A3A));       // weed
            if (i == 0) perches?.Add(new Flocking.Perch(top, Vector3.UnitY) { IsPrized = true });
        }
        stage.Solid.Tube(at + new Vector3(0, height * 0.72f, 0), at + new Vector3(0, height * 0.72f + 0.16f, 0),
            0.46f, 0.43f, 10, Hex(0x3A3836));
    }
}
