using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A wooden tank on legs. The mains cannot push water to the top of a tall house, so a pump lifts it once and gravity
/// does the rest. It is a barrel: staves held together by hoops, and it only stays tight while it is wet.
/// </summary>
public static class WaterTower
{
    const int Staves = 26;
    const int LegCount = 6;

    static readonly Vector3 Cedar = Hex(0x8C5E40);
    static readonly Vector3 Iron = Hex(0x33363B);
    static readonly Vector3 RoofColor = Hex(0x3F6A60);         // copper that has been out in the rain for a while

    /// <param name="legs">Meters from the roof to the bottom of the tank.</param>
    public static void Add(Stage stage, Vector3 foot, float legs, float radius, float tank, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        Vector3 Around(float angle, float distance, float y) => foot + OnCircle(angle, distance, y);
        float top = legs + tank;

        AddLegs(mesh, Around, legs, radius * 0.80f);
        AddPlatform(mesh, foot, legs, radius);
        for (int i = 0; i < Staves; i++)
        {
            // Every stave is a flat board; together they make a barrel, a little narrower at the top.
            float angle = i * MathF.Tau / Staves;
            float next = (i + 1) * MathF.Tau / Staves;
            var wood = Cedar.Jitter(stage.Rng, 0.22f);
            float narrow = radius * 0.95f;
            mesh.Tri(Around(angle, radius, legs), Around(next, radius, legs), Around(next, narrow, top),
                wood * 0.75f, wood * 0.75f, wood);
            mesh.Tri(Around(angle, radius, legs), Around(next, narrow, top), Around(angle, narrow, top),
                wood * 0.75f, wood, wood);
        }
        // The pressure is greatest at the bottom, and so are the hoops closest together there.
        foreach (float share in new[] { 0.04f, 0.13f, 0.23f, 0.35f, 0.50f, 0.68f, 0.90f })
            AddRing(mesh, foot + new Vector3(0, legs + tank * share, 0), radius * (1.012f - 0.05f * share), 0.028f);

        AddRoof(mesh, Around, foot, top, radius, perches);
        AddLadder(mesh, foot, legs, top, radius);
        stage.Obstacles.Add(new Obstacle(foot + new Vector3(0, legs + tank * 0.55f, 0),
            new(radius * 1.25f, tank * 0.80f, radius * 1.25f)));

        if (perches == null) return;
        for (int i = 0; i < 12; i++)            // along the edge of the platform, on the side that we can see
        {
            float angle = MathF.PI * (i + 0.5f) / 12;
            var outward = OnCircle(angle, 1);
            perches.Add(new Perch(Around(angle, radius * 1.20f, legs + 0.04f), outward, Facing: outward));
        }
    }

    static void AddLegs(MeshBuilder mesh, Func<float, float, float, Vector3> around, float height, float distance)
    {
        float middle = height * 0.5f;
        for (int i = 0; i < LegCount; i++)
        {
            float angle = (i + 0.5f) * MathF.Tau / LegCount;
            float next = (i + 1.5f) * MathF.Tau / LegCount;
            mesh.Tube(around(angle, distance * 1.06f, 0), around(angle, distance, height), 0.11f, 0.10f, 6, Iron);
            mesh.Tube(around(angle, distance * 1.06f, 0), around(angle, distance * 1.06f, 0.10f), 0.24f, 0.24f, 8,
                Iron);
            mesh.Tube(around(angle, distance * 1.03f, middle), around(next, distance * 1.03f, middle), 0.05f, 0.05f, 4,
                Iron);
            // A square of four bars folds flat; with a diagonal in it, it cannot.
            mesh.Tube(around(angle, distance * 1.05f, 0.2f), around(next, distance * 1.03f, middle), 0.022f, 0.022f, 3,
                Iron, caps: false);
            mesh.Tube(around(next, distance * 1.03f, middle), around(angle, distance, height), 0.022f, 0.022f, 3, Iron,
                caps: false);
        }
        mesh.Tube(around(0, 0, 0), around(0, 0, height), 0.13f, 0.13f, 8, Iron);      // the water comes down here
    }

    static void AddPlatform(MeshBuilder mesh, Vector3 foot, float height, float radius)
    {
        var bottom = foot + new Vector3(0, height - 0.16f, 0);
        mesh.Tube(bottom, bottom + new Vector3(0, 0.18f, 0), radius * 1.24f, radius * 1.24f, 24, Cedar * 0.62f);
        for (int i = -3; i <= 3; i++)           // the beams that carry it
        {
            float x = i * radius * 0.33f;
            float reach = MathF.Sqrt(MathF.Max(radius * radius * 1.35f - x * x, 0));
            mesh.Box(bottom + new Vector3(x, -0.12f, 0), new(0.14f, 0.24f, reach * 2), Cedar * 0.5f);
        }
    }

    static void AddRoof(MeshBuilder mesh, Func<float, float, float, Vector3> around, Vector3 foot, float top,
        float radius, List<Perch>? perches)
    {
        const int sides = 14;
        float eaves = radius * 1.12f;
        float peak = top + radius * 0.62f;
        for (int i = 0; i < sides; i++)
        {
            float angle = i * MathF.Tau / sides;
            float next = (i + 1) * MathF.Tau / sides;
            var sheet = RoofColor * (i % 2 == 0 ? 1 : 0.86f);
            mesh.Tri(around(angle, eaves, top - 0.10f), around(next, eaves, top - 0.10f), around(0, 0, peak), sheet);
            mesh.Tube(around(angle, eaves, top - 0.08f), around(0, 0, peak), 0.035f, 0.025f, 3, RoofColor * 1.15f,
                caps: false);
        }
        mesh.Tube(around(0, 0, peak - 0.2f), around(0, 0, peak + 0.30f), 0.20f, 0.20f, 8, Iron);
        mesh.Tube(around(0, 0, peak + 0.30f), around(0, 0, peak + 0.48f), 0.30f, 0, 8, Iron, caps: false);
        perches?.Add(new Perch(foot + new Vector3(0, peak + 0.46f, 0), Vector3.UnitY));
        if (perches == null) return;
        for (int i = 0; i < 6; i++)
        {
            float angle = MathF.PI * (i + 0.5f) / 6;
            var outward = OnCircle(angle, 1);
            // Halfway down the slope the roof is halfway down in height as well.
            const float down = 0.93f;
            float y = float.Lerp(peak, top - 0.10f, down) + 0.03f;
            perches.Add(new Perch(around(angle, eaves * down, y), outward, Facing: outward));
        }
    }

    static void AddRing(MeshBuilder mesh, Vector3 center, float radius, float thickness)
    {
        for (int i = 0; i < Staves; i++)
        {
            var from = center + OnCircle(i * MathF.Tau / Staves, radius);
            var to = center + OnCircle((i + 1) * MathF.Tau / Staves, radius);
            mesh.Tube(from, to, thickness, thickness, 4, Iron, caps: false);
        }
    }

    static void AddLadder(MeshBuilder mesh, Vector3 foot, float legs, float top, float radius)
    {
        const float angle = 0.62f;              // radians; on the right, turned a little toward us
        var outward = OnCircle(angle, 1);
        var across = new Vector3(-outward.Z, 0, outward.X) * 0.21f;
        var bottom = foot + outward * radius * 1.32f;
        var end = bottom + new Vector3(0, top + 0.25f, 0);
        mesh.Tube(bottom - across, end - across, 0.028f, 0.028f, 4, Iron);
        mesh.Tube(bottom + across, end + across, 0.028f, 0.028f, 4, Iron);
        // Short struts hold it: one pair at the edge of the platform, the others on the tank, which narrows upward.
        foreach (float share in new[] { 0, 0.36f, 0.72f, 0.97f })
        {
            var strut = bottom + new Vector3(0, float.Lerp(legs, top, share), 0);
            float gap = share == 0 ? radius * 0.12f : radius * (0.34f + 0.05f * share);
            mesh.Tube(strut - across, strut - across - outward * gap, 0.022f, 0.022f, 4, Iron);
            mesh.Tube(strut + across, strut + across - outward * gap, 0.022f, 0.022f, 4, Iron);
        }
        for (float y = 0.3f; y < top + 0.2f; y += 0.32f)
        {
            var rung = bottom + new Vector3(0, y, 0);
            mesh.Tube(rung - across, rung + across, 0.018f, 0.018f, 3, Iron, caps: false);
        }
    }
}
