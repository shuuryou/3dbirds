using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The stone lantern of a Japanese garden. From the ground up: a foot, a post, a table, a box for the light, a wide cap
/// against the rain, and a jewel on top. Every part is six-sided and stands on its own; nothing holds them together but
/// their weight.
/// </summary>
public static class StoneLantern
{
    public const float FootHeight = 0.17f;  // in lantern units, as everything below; a scale of 1.7 makes it 1.9 m high
    const int Corners = 6;

    /// <summary>In lantern units: the outline of the cap from its edge to its top, as (radius, height).</summary>
    static readonly Vector2[] CapOutline =
        [new(0.44f, 0.02f), new(0.47f, 0.06f), new(0.34f, 0.13f), new(0.21f, 0.20f), new(0.10f, 0.25f)];

    public static readonly Vector3 Granite = Hex(0x9C9A92);
    public static readonly Vector3 Moss = Hex(0x74873F);

    /// <param name="post">Length of the post in meters: 0 is a lantern that sits on the ground.</param>
    public static void Add(Stage stage, Vector3 at, float post, float scale, float yaw = 0)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale, () =>
        {
            AddFoot(mesh);
            float table = FootHeight + post / scale;
            mesh.Tube(new(0, 0.15f, 0), new(0, table, 0), 0.13f, 0.115f, 10, Granite * 0.95f);
            float ring = table * 0.56f;
            if (post > 0) mesh.Tube(new(0, ring, 0), new(0, ring + 0.05f, 0), 0.15f, 0.15f, 10, Granite);
            mesh.At(Matrix4x4.CreateTranslation(0, table, 0), () => AddLightBox(mesh, Hex(0x2A2A2C)));
        });
    }

    public static void AddFoot(MeshBuilder mesh)
    {
        AddRing(mesh, new(0.36f, -0.1f), new(0.34f, 0.10f), Granite * 0.9f);
        AddRing(mesh, new(0.34f, 0.10f), new(0.20f, FootHeight), Granite);
    }

    /// <summary>
    /// Everything from the table upward, around the origin. The windows are real holes, with a dark core behind them;
    /// something may be sitting in there.
    /// </summary>
    /// <param name="core">Color of the dark inside, or null to leave it out.</param>
    public static void AddLightBox(MeshBuilder mesh, Vector3? core, bool hasJewel = true)
    {
        AddRing(mesh, new(0.17f, 0), new(0.33f, 0.09f), Granite);
        AddRing(mesh, new(0.33f, 0.09f), new(0.33f, 0.14f), Granite * 1.05f);
        AddRing(mesh, new(0.33f, 0.14f), new(0, 0.145f), Granite * 0.9f);
        for (int corner = 0; corner < Corners; corner++)
        {
            var foot = OnCircle(corner * MathF.Tau / Corners, 0.245f, 0.14f);
            mesh.Tube(foot, foot + new Vector3(0, 0.33f, 0), 0.036f, 0.036f, 4, Granite * 0.95f);
        }
        AddRing(mesh, new(0.27f, 0.42f), new(0.27f, 0.48f), Granite * 0.9f);
        if (core is { } dark) mesh.Tube(new(0, 0.14f, 0), new(0, 0.45f, 0), 0.19f, 0.19f, 8, dark);
        mesh.At(Matrix4x4.CreateTranslation(0, 0.46f, 0), () => AddCap(mesh));
        if (!hasJewel) return;
        mesh.Ball(new(0, 0.78f, 0), new(0.085f, 0.09f, 0.085f), detail: 1, Granite);
        mesh.Tube(new(0, 0.84f, 0), new(0, 0.93f, 0), 0.05f, 0.005f, 6, Granite, caps: false);
    }

    /// <summary>Two hundred years of rain have made it green on top.</summary>
    static void AddCap(MeshBuilder mesh)
    {
        AddRing(mesh, new(0.20f, 0), CapOutline[0], Granite * 0.75f);
        for (int i = 0; i < CapOutline.Length - 1; i++)
        {
            float green = i == 0 ? 0 : 0.75f - 0.12f * i;
            AddRing(mesh, CapOutline[i], CapOutline[i + 1], Mix(Granite, Moss, green));
        }
        AddRing(mesh, CapOutline[^1], new(0, 0.26f), Mix(Granite, Moss, 0.4f));
    }

    /// <summary>How high the cap is at a distance from its middle, above the table. For whoever wants to sit on it.
    /// </summary>
    public static float CapHeight(float fromMiddle)
    {
        const float capFoot = 0.46f;
        for (int i = CapOutline.Length - 1; i > 0; i--)
        {
            var (inner, outer) = (CapOutline[i], CapOutline[i - 1]);
            if (fromMiddle > outer.X) continue;
            float share = Math.Clamp((fromMiddle - inner.X) / (outer.X - inner.X), 0, 1);
            return capFoot + float.Lerp(inner.Y, outer.Y, share);
        }
        return capFoot;
    }

    /// <summary>A six-sided band between two outlines, each given as (radius, height).</summary>
    static void AddRing(MeshBuilder mesh, Vector2 from, Vector2 to, Vector3 color)
    {
        for (int corner = 0; corner < Corners; corner++)
        {
            float angle = corner * MathF.Tau / Corners;
            float next = (corner + 1) * MathF.Tau / Corners;
            float shade = 0.95f + 0.05f * (corner % 3);
            mesh.Quad(OnCircle(angle, from.X, from.Y), OnCircle(next, from.X, from.Y), OnCircle(next, to.X, to.Y),
                OnCircle(angle, to.X, to.Y), color * shade);
        }
    }
}
