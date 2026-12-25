using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Motel;

/// <summary>
/// The young moon and the evening star. The lit side of the moon always points to the sun, also when the sun has
/// already set; whoever knows that can never draw a moon the wrong way around.
/// </summary>
static class EveningSky
{
    const float Distance = 470;             // meters: behind the last mountain, and that is all that counts

    static readonly Vector3 MoonLight = Hex(0xFFF3D8);

    /// <param name="moon">Its direction as (X, Y) on a plane one meter in front of the eye.</param>
    /// <param name="star">The same for Venus.</param>
    public static void Add(Stage stage, Vector2 moon, Vector2 star)
    {
        Vector3 InTheSky(Vector2 direction) =>
            stage.View.Eye + new Vector3(direction, -1) * Distance;

        var sun = new Vector2(stage.Look.SunDirection.X, stage.Look.SunDirection.Y) / -stage.Look.SunDirection.Z;
        AddCrescent(stage.Solid, InTheSky(moon), towardSun: Vector2.Normalize(sun - moon));
        stage.Solid.Glow = 2.5f;
        stage.Solid.Ball(InTheSky(star), new(0.75f), detail: 1, Vector3.One);
        stage.Solid.Glow = 0;
    }

    /// <summary>
    /// Half of the edge of the moon, and beside it the line between day and night. That line is a circle around the
    /// moon too, but we see it at an angle, and so it looks like a flat ellipse.
    /// </summary>
    static void AddCrescent(MeshBuilder mesh, Vector3 middle, Vector2 towardSun)
    {
        const float radius = 6.6f;
        const float flatness = 0.72f;       // 1 is a new moon, 0 a half moon
        const int steps = 28;
        var outward = new Vector3(towardSun, 0);
        var along = new Vector3(-towardSun.Y, towardSun.X, 0);

        Vector3 Edge(int step, float width)
        {
            float angle = (step / (float)steps - 0.5f) * MathF.PI;
            return middle + (outward * (MathF.Cos(angle) * width) + along * MathF.Sin(angle)) * radius;
        }

        mesh.Glow = 1.9f;
        for (int step = 0; step < steps; step++)
            mesh.Quad(Edge(step, 1), Edge(step + 1, 1), Edge(step + 1, flatness), Edge(step, flatness), MoonLight);
        mesh.Glow = 0;
    }
}
