using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A small tractor from the fifties that has not moved since. Faces +Z, with the ground at height 0.</summary>
public static class Tractor
{
    const float RearRadius = 0.78f;
    const float FrontRadius = 0.44f;

    static readonly Vector3 Rubber = Hex(0x2B2A2A);
    static readonly Vector3 Iron = Hex(0x55524E);

    /// <param name="yaw">Degrees: 0 drives toward the viewer, more turns it to the right.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, Vector3 paint, Vector3 wheels, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1.15f, () =>
        {
            AddBonnet(mesh, paint);
            AddDriversPlace(mesh, paint);
            foreach (int side in new[] { -1, 1 })
            {
                AddWheel(mesh, new(side * 0.80f, RearRadius, -0.75f), RearRadius, width: 0.34f, wheels);
                AddWheel(mesh, new(side * 0.62f, FrontRadius, 1.35f), FrontRadius, width: 0.20f, wheels);
            }
            mesh.Tube(new(-0.6f, FrontRadius, 1.35f), new(0.6f, FrontRadius, 1.35f), 0.05f, 0.05f, 6, Iron);
            mesh.Tube(new(-0.8f, RearRadius, -0.75f), new(0.8f, RearRadius, -0.75f), 0.13f, 0.13f, 8, Iron);
            AddPerches(mesh, perches);
        });
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 1, 0), new(1.7f, 1.4f, 1.7f)));
    }

    static void AddBonnet(MeshBuilder mesh, Vector3 paint)
    {
        mesh.Box(new(0, 0.80f, 0.55f), new(0.42f, 0.36f, 2.1f), Iron);                  // engine
        mesh.Box(new(0, 1.18f, 0.75f), new(0.62f, 0.44f, 1.55f), paint);
        mesh.Tube(new(0, 1.38f, -0.02f), new(0, 1.38f, 1.52f), 0.31f, 0.29f, 10, paint);
        mesh.Box(new(0, 1.12f, 1.54f), new(0.50f, 0.62f, 0.06f), paint * 0.6f);         // grille
        for (int bar = -2; bar <= 2; bar++)
            mesh.Box(new(bar * 0.09f, 1.12f, 1.58f), new(0.025f, 0.56f, 0.03f), Hex(0xCFC8B8));
        mesh.Tube(new(0.16f, 1.6f, 0.9f), new(0.16f, 2.35f, 0.9f), 0.045f, 0.045f, 7, Iron);    // exhaust
        foreach (int side in new[] { -1, 1 })
            mesh.Tube(new(side * 0.40f, 1.28f, 1.30f), new(side * 0.40f, 1.28f, 1.46f), 0.08f, 0.11f, 9, Hex(0xE8DFC2));
    }

    static void AddDriversPlace(MeshBuilder mesh, Vector3 paint)
    {
        mesh.Box(new(0, 0.85f, -0.75f), new(0.6f, 0.4f, 0.9f), Iron);
        mesh.Tube(new(0, 1.0f, -0.75f), new(0, 1.32f, -0.80f), 0.04f, 0.04f, 5, Iron);
        mesh.Ball(new(0, 1.36f, -0.80f), new(0.27f, 0.06f, 0.24f), detail: 1, Hex(0x6A5236));       // seat
        mesh.Tube(new(0, 1.35f, 0.0f), new(0, 1.66f, -0.22f), 0.025f, 0.025f, 5, Iron);
        mesh.Tube(new(0, 1.65f, -0.21f), new(0, 1.68f, -0.23f), 0.24f, 0.24f, 14, Rubber);         // steering wheel
        foreach (int side in new[] { -1, 1 })
            AddMudguard(mesh, side, paint);
    }

    /// <summary>A strip bent over the back wheel. Angles in radians, 0 is straight up.</summary>
    static void AddMudguard(MeshBuilder mesh, int side, Vector3 paint)
    {
        const int pieces = 8;
        const float radius = RearRadius + 0.10f;
        Vector3 PointAt(int step, float x)
        {
            float angle = -1.5f + step * 2.5f / pieces;
            return new Vector3(x, RearRadius + MathF.Cos(angle) * radius, -0.75f + MathF.Sin(angle) * radius);
        }

        float inner = side * 0.56f;
        float outer = side * 1.0f;
        for (int i = 0; i < pieces; i++)
            mesh.Quad(PointAt(i, inner), PointAt(i, outer), PointAt(i + 1, outer), PointAt(i + 1, inner), paint);
    }

    static void AddWheel(MeshBuilder mesh, Vector3 hub, float radius, float width, Vector3 color)
    {
        const int lugs = 18;
        var half = new Vector3(width / 2, 0, 0);
        var proud = new Vector3(0.015f, 0, 0);
        mesh.Tube(hub - half, hub + half, radius * 0.95f, radius * 0.95f, 20, Rubber);
        mesh.Tube(hub - half - proud, hub + half + proud, radius * 0.60f, radius * 0.60f, 16, color);
        mesh.Tube(hub - half - proud * 3, hub + half + proud * 3, radius * 0.18f, radius * 0.18f, 8, color * 0.7f);
        for (int i = 0; i < lugs; i++)
        {
            float angle = i * MathF.Tau / lugs;
            var place = Matrix4x4.CreateRotationX(angle) * Matrix4x4.CreateTranslation(hub);
            mesh.At(place, () => mesh.Box(new(0, radius * 0.95f, 0), new(width, radius * 0.10f, 0.06f), Rubber));
        }
    }

    static void AddPerches(MeshBuilder mesh, List<Perch>? perches)
    {
        if (perches == null) return;
        Vector3[] spots =
        [
            new(0, 1.69f, 0.35f), new(0, 1.68f, 1.25f), new(0, 1.42f, -0.80f), new(0.16f, 2.36f, 0.9f),
            new(-0.80f, RearRadius * 2 + 0.11f, -0.75f), new(0.80f, RearRadius * 2 + 0.11f, -0.75f),
        ];
        foreach (var spot in spots)
            perches.Add(new Perch(mesh.ToWorld(spot), Vector3.UnitY));
    }
}
