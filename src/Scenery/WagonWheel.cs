using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A wheel that came off a wagon a long time ago. The wagon went on without it, as far as three wheels go. By now the
/// sand has nearly half of it.
/// </summary>
public static class WagonWheel
{
    const int Spokes = 12;
    const int Pieces = 24;                  // of the rim; as straight little boxes nobody can tell them from a curve
    const int LostSpoke = 2;
    const int BrokenSpoke = 9;

    static readonly Vector3 Wood = Hex(0xB59A7E);
    static readonly Vector3 DarkWood = Hex(0x917660);
    static readonly Vector3 Rust = Hex(0x6E3C28);

    /// <param name="at">On the ground.</param>
    /// <param name="radius">In meters; the front wheel of an ox wagon has about 0.6.</param>
    /// <param name="yaw">Degrees; at 0 one looks straight at it.</param>
    /// <param name="lean">Degrees that its top has tipped away from us.</param>
    /// <param name="sunk">Meters of it that are below the ground.</param>
    public static void Add(Stage stage, Vector3 at, float radius, float yaw, float lean, float sunk)
    {
        const float toRadians = MathF.PI / 180;
        var mesh = stage.Solid;
        // It leans about the place where it goes into the ground.
        var place = Matrix4x4.CreateScale(radius)
            * Matrix4x4.CreateTranslation(0, radius - sunk, 0)
            * Matrix4x4.CreateRotationX(-lean * toRadians)
            * Matrix4x4.CreateRotationY(yaw * toRadians)
            * Matrix4x4.CreateTranslation(at);
        mesh.At(place, () =>
        {
            AddRim(mesh);
            AddSpokes(mesh);
            AddHub(mesh);
        });
        // The wind blows the sand against its foot.
        mesh.Ball(at - new Vector3(0, 0.05f, 0), new(radius * 0.95f, 0.12f, 0.30f), detail: 2, Hex(0x9C5F48));
    }

    // ---- Everything from here on is for a wheel with a radius of 1 around the origin -------------------------

    /// <summary>Wood on the inside, and a hoop of iron around it that holds everything together.</summary>
    static void AddRim(MeshBuilder mesh)
    {
        const float turn = MathF.Tau / Pieces;
        float length = 2 * MathF.Tan(turn / 2);
        for (int i = 0; i < Pieces; i++)
        {
            var color = i % 4 == 0 ? DarkWood : Wood;      // where two pieces of the rim meet
            mesh.At(Matrix4x4.CreateRotationZ(i * turn), () =>
            {
                mesh.Box(new(0, 0.90f, 0), new(length * 0.95f, 0.13f, 0.11f), color);
                mesh.Box(new(0, 0.98f, 0), new(length, 0.035f, 0.14f), Rust);
            });
        }
    }

    static void AddSpokes(MeshBuilder mesh)
    {
        for (int i = 0; i < Spokes; i++)
        {
            if (i == LostSpoke) continue;
            float end = i == BrokenSpoke ? 0.52f : 0.86f;
            mesh.At(Matrix4x4.CreateRotationZ((i + 0.5f) * MathF.Tau / Spokes), () =>
                mesh.Tube(new(0, 0.12f, 0), new(0, end, 0), 0.042f, 0.034f, 6, i % 2 == 0 ? Wood : DarkWood));
        }
    }

    static void AddHub(MeshBuilder mesh)
    {
        mesh.Tube(new(0, 0, -0.17f), new(0, 0, 0.20f), 0.17f, 0.14f, 14, DarkWood);
        mesh.Tube(new(0, 0, 0.10f), new(0, 0, 0.14f), 0.168f, 0.166f, 14, Rust);
        mesh.Tube(new(0, 0, 0.20f), new(0, 0, 0.205f), 0.06f, 0.06f, 10, Hex(0x2A1C18));     // where the axle was
    }
}
