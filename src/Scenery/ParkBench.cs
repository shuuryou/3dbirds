using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>Wooden slats on cast-iron legs, for people. The back rest is for birds.</summary>
public static class ParkBench
{
    const float HalfLength = 1.05f;         // meters
    const float SeatHeight = 0.50f;

    static readonly Vector3 Iron = Hex(0x2A2F30);

    /// <param name="yaw">Degrees: 0 looks at the viewer, more turns it to the right.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, Vector3 wood, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1, () =>
        {
            for (int slat = 0; slat < 4; slat++)
            {
                var place = new Vector3(0, SeatHeight, 0.26f - slat * 0.14f);
                mesh.Box(place, new(HalfLength * 2, 0.045f, 0.115f), wood.Jitter(stage.Rng, 0.12f));
            }
            for (int slat = 0; slat < 3; slat++)
            {
                var place = new Vector3(0, SeatHeight + 0.18f + slat * 0.15f, -0.25f - slat * 0.045f);
                mesh.Box(place, new(HalfLength * 2, 0.115f, 0.045f), wood.Jitter(stage.Rng, 0.12f));
            }
            foreach (float x in new[] { -HalfLength + 0.16f, HalfLength - 0.16f })
            {
                mesh.Tube(new(x, 0, 0.30f), new(x, SeatHeight, 0.24f), 0.035f, 0.03f, 5, Iron);
                mesh.Tube(new(x, 0, -0.32f), new(x, SeatHeight, -0.20f), 0.035f, 0.03f, 5, Iron);
                mesh.Tube(new(x, SeatHeight, -0.20f), new(x, 1.0f, -0.37f), 0.03f, 0.025f, 5, Iron);
                mesh.Tube(new(x, SeatHeight + 0.22f, 0.30f), new(x, SeatHeight + 0.22f, -0.27f), 0.025f, 0.025f, 5,
                    Iron);
                mesh.Tube(new(x, SeatHeight, 0.28f), new(x, SeatHeight + 0.22f, 0.30f), 0.025f, 0.025f, 5, Iron);
            }
            if (perches == null) return;
            for (float x = -0.75f; x < 0.8f; x += 0.75f)
            {
                var top = new Vector3(x, SeatHeight + 0.54f, -0.34f);
                perches.Add(new Perch(mesh.ToWorld(top), mesh.ToWorldDir(new(0, 1, 0.6f))));
            }
        });
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 0.5f, 0), new(1.2f, 0.7f, 0.8f)));
    }
}
