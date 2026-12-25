using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A black-and-white cow with her nose in the grass, for the middle distance. From there one only sees the outline, so
/// that is where the work went: a straight back, a deep belly, a broad head with ears and horns, and four hooves.
/// In meters, with her head toward +Z.
/// </summary>
public static class Cow
{
    static readonly Vector3 White = Hex(0xEEEAE0);
    static readonly Vector3 Black = Hex(0x2A2726);
    static readonly Vector3 Muzzle = Hex(0xE3B7A6);
    static readonly Vector3 Udder = Hex(0xE2A79C);
    static readonly Vector3 Horn = Hex(0xD8CDB2);
    static readonly Vector3 Hoof = Hex(0x3B322C);

    /// <param name="yaw">Degrees; 0 faces the viewer.</param>
    public static void Add(Stage stage, Vector3 at, float yaw)
    {
        var mesh = stage.Solid;
        float pattern = stage.Between(0, 100);
        mesh.At(at, yaw, scale: 0.95f, () =>
        {
            AddBody(mesh, pattern);
            foreach (int side in new[] { -1, 1 })
            {
                AddHindLeg(mesh, side * 0.21f);
                AddFrontLeg(mesh, side * 0.18f);
            }
            AddHead(mesh);
            AddTail(mesh);
        });
    }

    /// <summary>Barrel and neck in one, so that there is no seam where they meet.</summary>
    static void AddBody(MeshBuilder mesh, float pattern)
    {
        // The same noise that makes our hills makes the map on a cow: land is black, sea is white. The colors of this
        // first skin are not colors yet but heights above the sea.
        var map = new MeshBuilder { Transform = mesh.Transform };
        map.AddLoft(
            [new(0, 1.16f, -1.02f), new(0, 1.10f, -0.88f), new(0, 1.04f, -0.45f), new(0, 1.00f, 0.10f),
                new(0, 1.05f, 0.62f), new(0, 1.02f, 0.96f), new(0, 0.84f, 1.22f), new(0, 0.70f, 1.32f)],
            [new(0.12f, 0.16f), new(0.28f, 0.33f), new(0.36f, 0.40f), new(0.39f, 0.44f),
                new(0.29f, 0.39f), new(0.17f, 0.27f), new(0.12f, 0.18f), new(0.09f, 0.13f)],
            sides: 16, Vector3.UnitX,
            (along, up) => new Vector3(Noise(along * 7 + pattern, up * 1.1f + pattern) - 0.48f));
        for (int corner = 0; corner < map.VertexCount; corner += 3)
            PaintHide(mesh, map, corner);
        mesh.Ball(new(0, 0.62f, -0.50f), new(0.17f, 0.15f, 0.20f), detail: 1, Udder);
    }

    /// <summary>
    /// One triangle of the hide. The graphics card blends the colors of three corners, so a triangle with one black
    /// and two white ones would be gray in between. A cow has no gray: cut that triangle along the shore.
    /// </summary>
    static void PaintHide(MeshBuilder mesh, MeshBuilder map, int first)
    {
        float HeightOf(int corner) => map.Colors[corner].X;
        bool IsLand(int corner) => HeightOf(corner) > 0;

        // Turn the triangle until its first corner is the odd one out. If there is none, any will do.
        int a = first;
        int b = first + 1;
        int c = first + 2;
        if (IsLand(a) == IsLand(b)) (a, b, c) = (c, a, b);
        else if (IsLand(a) == IsLand(c)) (a, b, c) = (b, c, a);

        var color = IsLand(a) ? Black : White;
        var otherColor = IsLand(b) ? Black : White;
        if (color == otherColor)
        {
            AddCorners(color, (a, a), (b, b), (c, c));
            return;
        }
        AddCorners(color, (a, a), (a, b), (a, c));
        AddCorners(otherColor, (a, b), (b, b), (c, c));
        AddCorners(otherColor, (a, b), (c, c), (a, c));

        // Every new corner lies on the line between two old ones, there where the height is 0.
        void AddCorners(Vector3 hide, params ReadOnlySpan<(int From, int To)> corners)
        {
            foreach (var (from, to) in corners)
            {
                float share = from == to ? 0 : HeightOf(from) / (HeightOf(from) - HeightOf(to));
                var position = Vector3.Lerp(map.Positions[from], map.Positions[to], share);
                var normal = Vector3.Normalize(Vector3.Lerp(map.Normals[from], map.Normals[to], share));
                mesh.Raw(position, normal, hide, extra: default);
            }
        }
    }

    /// <summary>From the thigh, which is part of the body, down over the hock, which points backward.</summary>
    static void AddHindLeg(MeshBuilder mesh, float x) =>
        AddLeg(mesh,
            [new(x * 0.8f, 1.05f, -0.70f), new(x, 0.78f, -0.72f), new(x, 0.46f, -0.86f), new(x, 0.08f, -0.80f)],
            [new(0.13f, 0.24f), new(0.12f, 0.19f), new(0.055f, 0.075f), new(0.05f, 0.055f)]);

    static void AddFrontLeg(MeshBuilder mesh, float x) =>
        AddLeg(mesh,
            [new(x * 0.8f, 0.98f, 0.62f), new(x, 0.70f, 0.62f), new(x, 0.40f, 0.64f), new(x, 0.08f, 0.62f)],
            [new(0.12f, 0.20f), new(0.10f, 0.13f), new(0.06f, 0.065f), new(0.05f, 0.05f)]);

    static void AddLeg(MeshBuilder mesh, Vector3[] bones, Vector2[] radii)
    {
        mesh.AddLoft(bones, radii, sides: 8, Vector3.UnitX, (_, _) => White);
        var ankle = bones[^1];
        mesh.Tube(ankle with { Y = -0.05f }, ankle with { Y = 0.10f }, 0.085f, 0.062f, 8, Hoof);
    }

    /// <summary>
    /// Deep in the cheeks, broad between the eyes, and hardly narrower at the blunt pink muzzle. It hangs down steeper
    /// than the neck, or neck and head would run together into a trunk.
    /// </summary>
    static void AddHead(MeshBuilder mesh)
    {
        var poll = new Vector3(0, 0.84f, 1.36f);        // the top of the head, between the horns
        var nose = new Vector3(0, 0.10f, 1.60f);
        Vector3 Down(float share) => Vector3.Lerp(poll, nose, share);
        mesh.AddLoft(
            [Down(0), Down(0.25f), Down(0.52f), Down(0.72f)],
            [new(0.10f, 0.10f), new(0.17f, 0.19f), new(0.13f, 0.155f), new(0.12f, 0.13f)],
            sides: 12, Vector3.UnitX, (_, _) => Black);
        mesh.AddLoft(
            [Down(0.70f), Down(0.82f), Down(0.94f), Down(1)],
            [new(0.122f, 0.132f), new(0.135f, 0.14f), new(0.13f, 0.13f), new(0.09f, 0.09f)],
            sides: 12, Vector3.UnitX, (_, _) => Muzzle);
        foreach (int side in new[] { -1, 1 })
        {
            var temple = Down(0.10f) + new Vector3(side * 0.11f, 0, 0);
            mesh.Ball(temple + new Vector3(side * 0.13f, -0.03f, -0.02f), new(0.14f, 0.055f, 0.035f), detail: 1, Black);
            var bend = temple + new Vector3(side * 0.08f, 0.10f, 0.05f);
            mesh.Tube(temple, bend, 0.036f, 0.026f, 6, Horn);
            mesh.Tube(bend, bend + new Vector3(-side * 0.02f, 0.07f, 0.04f), 0.026f, 0.004f, 6, Horn);
        }
    }

    static void AddTail(MeshBuilder mesh)
    {
        var root = new Vector3(0, 1.30f, -1.02f);
        var bend = new Vector3(0.02f, 1.12f, -1.14f);
        var end = new Vector3(0.05f, 0.62f, -1.12f);
        mesh.Tube(root, bend, 0.04f, 0.03f, 6, White);
        mesh.Tube(bend, end, 0.03f, 0.022f, 6, White);
        mesh.Ball(end - new Vector3(0, 0.10f, 0), new(0.055f, 0.15f, 0.055f), detail: 1, Black);
    }
}
