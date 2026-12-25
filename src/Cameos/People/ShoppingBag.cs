using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.People;

/// <summary>A cloth bag, with the reason for the whole expedition sticking out of it.</summary>
static class ShoppingBag
{
    const float HandleLength = 0.15f;       // meters
    const float SackHeight = 0.24f;

    static readonly Vector3 Cloth = Hex(0x3F86A8);
    static readonly Vector3 Stripe = Hex(0xEFE6D2);
    static readonly Vector3 Crust = Hex(0xDB9A4E);

    /// <summary>Where a hand goes in, seen from the hand that holds it.</summary>
    public static readonly Vector3 Mouth = new(0, -HandleLength + 0.02f, 0);

    /// <param name="hand">The middle of the hand that holds it.</param>
    /// <param name="swing">Radians, forward and back.</param>
    public static void Add(MeshBuilder mesh, Vector3 hand, float swing)
    {
        // It hangs from the hand, so that is the point around which it swings.
        var hanging = Matrix4x4.CreateRotationX(swing) * Matrix4x4.CreateTranslation(hand);
        mesh.At(hanging, () =>
        {
            AddHandles(mesh);
            const float top = -HandleLength;
            const float bottom = top - SackHeight;
            mesh.AddLoft([new(0, bottom, 0), new(0, bottom + 0.03f, 0), new(0, bottom + 0.13f, 0), new(0, top, 0)],
                [new(0.045f, 0.100f), new(0.075f, 0.140f), new(0.082f, 0.148f), new(0.058f, 0.128f)],
                sides: 14, sideways: Vector3.UnitX, (along, _) => along is > 0.45f and < 0.62f ? Stripe : Cloth);
            AddLoaf(mesh, new(0.004f, top - 0.10f, 0.02f), new(0.01f, top + 0.19f, 0.13f), radius: 0.036f);
            AddLoaf(mesh, new(-0.004f, top - 0.10f, -0.05f), new(-0.02f, top + 0.12f, -0.06f), radius: 0.040f);
        });
    }

    static void AddHandles(MeshBuilder mesh)
    {
        foreach (int side in new[] { -1, 1 })
        {
            foreach (float z in new[] { -0.075f, 0.075f })
                mesh.Tube(default, new(side * 0.045f, -HandleLength, z), 0.008f, 0.008f, 5, Stripe, caps: false);
        }
    }

    /// <summary>A long loaf, golden brown, with pale cuts across the crust.</summary>
    static void AddLoaf(MeshBuilder mesh, Vector3 from, Vector3 to, float radius) =>
        mesh.AddLoft([from, Vector3.Lerp(from, to, 0.5f), Vector3.Lerp(from, to, 0.9f), to],
            [new(radius), new(radius), new(radius * 0.8f), new(radius * 0.15f)], sides: 9, Vector3.UnitX,
            (along, _) => along * 7 % 1 < 0.28f ? Crust * 1.22f : Crust);
}
