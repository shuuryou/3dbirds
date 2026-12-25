using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A wooden horse in the middle of a leap, where it has been since 1900. It faces +Z and hangs on a pole through its
/// back; the origin is the platform under it.
/// </summary>
static class CarouselHorse
{
    static readonly Vector3[] Coats = [Hex(0xF0E6D2), Hex(0x6A4630), Hex(0xC9A070), Hex(0x3A3034)];
    static readonly Vector3[] Saddles = [Hex(0xB82A30), Hex(0x2C5E94), Hex(0x2F7A4A)];
    static readonly Vector3 Gold = Hex(0xE0A83C);

    public static MeshBuilder Build(int number)
    {
        var coat = Coats[number % Coats.Length];
        var mane = number % 4 == 0 ? Hex(0xD8B070) : Hex(0xF0E6D2);
        var saddle = Saddles[number % Saddles.Length];
        var mesh = new MeshBuilder { Glow = 0.10f };
        mesh.AddLoft(
            [new(0, 0.86f, -0.55f), new(0, 0.92f, -0.42f), new(0, 0.90f, -0.05f), new(0, 0.94f, 0.30f),
                new(0, 1.16f, 0.52f), new(0, 1.42f, 0.62f), new(0, 1.50f, 0.66f)],
            [new(0.04f, 0.05f), new(0.19f, 0.20f), new(0.17f, 0.18f), new(0.17f, 0.21f),
                new(0.10f, 0.16f), new(0.075f, 0.11f), new(0.03f, 0.04f)],
            sides: 10, Vector3.UnitX, (_, _) => coat);
        mesh.AddLoft(                                                           // the head
            [new(0, 1.50f, 0.52f), new(0, 1.48f, 0.62f), new(0, 1.38f, 0.80f), new(0, 1.28f, 0.92f)],
            [new(0.05f, 0.06f), new(0.085f, 0.105f), new(0.060f, 0.070f), new(0.035f, 0.035f)],
            sides: 8, Vector3.UnitX, (_, _) => coat);
        foreach (int side in new[] { -1, 1 })
        {
            mesh.Tube(new(side * 0.05f, 1.55f, 0.55f), new(side * 0.06f, 1.68f, 0.54f), 0.030f, 0.004f, 4, coat);
            mesh.Ball(new(side * 0.075f, 1.46f, 0.68f), new(0.018f), detail: 0, Hex(0x18141A));
            // Front legs folded, hind legs stretched: the only gait that a carousel knows.
            AddLeg(mesh, coat, new(side * 0.10f, 0.82f, 0.32f),
                new(side * 0.11f, 0.66f, 0.64f), new(side * 0.11f, 0.42f, 0.50f));
            AddLeg(mesh, coat, new(side * 0.11f, 0.82f, -0.42f),
                new(side * 0.12f, 0.58f, -0.62f), new(side * 0.12f, 0.34f, -0.88f));
        }
        for (int i = 0; i < 5; i++)
        {
            float up = i / 4f;
            var root = Vector3.Lerp(new(0, 1.08f, 0.34f), new(0, 1.58f, 0.52f), up);
            mesh.Tube(root + new Vector3(0, 0, 0.07f), root + new Vector3(0, -0.06f, -0.13f), 0.055f, 0.012f, 5, mane);
        }
        mesh.Hose([new(0, 0.94f, -0.55f), new(0, 0.98f, -0.72f), new(0, 0.78f, -0.86f), new(0, 0.55f, -0.84f)],
            [0.04f, 0.075f, 0.06f, 0.01f], sides: 6, mane);
        mesh.Ball(new(0, 1.03f, -0.06f), new(0.185f, 0.075f, 0.23f), detail: 2, saddle);
        mesh.Ball(new(0, 1.09f, -0.24f), new(0.12f, 0.07f, 0.05f), detail: 1, Gold);
        mesh.Tube(new(0, 0.90f, 0.10f), new(0, 0.90f, 0.15f), 0.195f, 0.20f, 12, Gold, caps: false);
        return mesh;
    }

    static void AddLeg(MeshBuilder mesh, Vector3 coat, Vector3 hip, Vector3 knee, Vector3 hoof)
    {
        mesh.Tube(hip, knee, 0.085f, 0.045f, 6, coat, caps: false);
        mesh.Tube(knee, hoof, 0.048f, 0.032f, 6, coat, caps: false);
        mesh.Ball(knee, new(0.048f), detail: 1, coat);
        mesh.Tube(hoof, hoof + Vector3.Normalize(hoof - knee) * 0.08f, 0.040f, 0.048f, 6, Gold);
    }
}
