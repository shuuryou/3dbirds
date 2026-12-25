using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>Doing its very best. The birds sit on it.</summary>
public static class Scarecrow
{
    static readonly Vector3 Straw = Hex(0xE0BF6A);
    static readonly Vector3 Pole = Hex(0x85735F);

    /// <param name="yaw">Degrees: 0 frightens the viewer, more turns it to the right.</param>
    /// <param name="perches">Receives its arms and its hat.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, Vector3 coat, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 0.80f, () =>
        {
            mesh.Tube(default, new(0, 2.0f, 0), 0.05f, 0.05f, 5, Pole);
            mesh.Tube(new(-1.0f, 1.78f, 0), new(1.0f, 1.84f, 0), 0.045f, 0.045f, 5, Pole);
            mesh.Tube(new(0, 1.95f, 0), new(0, 0.95f, 0), 0.24f, 0.36f, 7, coat);
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Tube(new(side * 0.15f, 1.82f, 0), new(side * 0.88f, 1.76f, 0), 0.15f, 0.13f, 6, coat);
                mesh.Tube(new(side * 0.86f, 1.76f, 0), new(side * 1.08f, 1.70f, 0), 0.05f, 0.12f, 5, Straw);
            }
            mesh.Ball(new(0, 2.20f, 0), new(0.20f, 0.23f, 0.20f), detail: 1, Hex(0xD8BC8C));
            AddHat(mesh);

            if (perches == null) return;
            foreach (float x in new[] { -0.75f, -0.4f, 0.45f, 0.8f })
                perches.Add(new Perch(mesh.ToWorld(new(x, 1.945f - MathF.Abs(x) * 0.055f, 0)), Vector3.UnitY));
            perches.Add(new Perch(mesh.ToWorld(new(0.04f, 2.58f, 0)), Vector3.UnitY));
        });
    }

    static void AddHat(MeshBuilder mesh)
    {
        mesh.Tube(new(0, 2.30f, 0), new(0, 2.33f, 0), 0.44f, 0.42f, 12, Straw);
        mesh.Tube(new(0, 2.33f, 0), new(0.04f, 2.58f, 0), 0.22f, 0.14f, 9, Straw);
        mesh.Tube(new(0, 2.335f, 0), new(0.01f, 2.39f, 0), 0.225f, 0.21f, 9, Hex(0xA8413A));
    }
}
