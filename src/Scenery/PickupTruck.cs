using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A pick-up from around 1950, all round corners, with more rust than paint and a spare tire in the back. No make: only
/// what they all had in common. Faces +Z, about five meters long.
/// </summary>
public static class PickupTruck
{
    const float WheelRadius = 0.40f;
    const float BedFloor = 0.78f;
    const float BedTop = 1.24f;
    const float BedFront = -0.62f;          // Z
    const float BedBack = -2.45f;
    const float HalfBed = 0.78f;

    static readonly Vector3 Rubber = Hex(0x262425);
    static readonly Vector3 Chrome = Hex(0xC9C6BE);
    static readonly Vector3 Glass = Hex(0x2C3A48);
    static readonly Vector3 Rust = Hex(0x8A4B2C);
    static readonly Vector3 Planks = Hex(0x7A5A3E);

    /// <param name="yaw">Degrees: 0 drives toward the viewer, more turns it to the right.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, Vector3 paint, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1.12f, () =>
        {
            AddFront(mesh, paint);
            AddCab(mesh, paint);
            AddBed(mesh, paint);
            foreach (int side in new[] { -1, 1 })
            {
                AddFender(mesh, new(side * 0.80f, 0.66f, 1.55f), paint, side > 0 ? Rust : paint * 0.92f);
                AddFender(mesh, new(side * 0.90f, 0.62f, -1.55f), paint, paint * 0.92f);
                AddWheel(mesh, new(side * 0.84f, WheelRadius, 1.55f), side);
                AddWheel(mesh, new(side * 0.92f, WheelRadius, -1.55f), side);
                mesh.Box(new(side * 0.90f, 0.46f, 0.0f), new(0.30f, 0.06f, 1.7f), Rubber);          // running board
            }
            AddPerches(mesh, perches);
        });
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 0.9f, 0), new(2.0f, 1.3f, 2.6f)));
    }

    static void AddFront(MeshBuilder mesh, Vector3 paint)
    {
        // The bonnet: high and narrow, and round like a loaf.
        mesh.AddLoft([new(0, 1.02f, 0.45f), new(0, 1.04f, 1.2f), new(0, 0.98f, 1.95f), new(0, 0.92f, 2.22f)],
            [new(0.66f, 0.40f), new(0.62f, 0.38f), new(0.52f, 0.33f), new(0.40f, 0.22f)],
            sides: 16, Vector3.UnitX, (_, up) => up > 0.93f ? paint * 1.15f : paint);
        mesh.Box(new(0, 0.62f, 1.2f), new(1.2f, 0.4f, 1.7f), paint * 0.6f);
        mesh.Box(new(0, 0.80f, 2.12f), new(0.98f, 0.46f, 0.14f), paint * 0.45f);
        for (int bar = 0; bar < 5; bar++)
            mesh.Tube(new(-0.48f, 0.63f + bar * 0.09f, 2.21f), new(0.48f, 0.63f + bar * 0.09f, 2.21f), 0.025f, 0.025f,
                5, Chrome);
        mesh.Tube(new(-0.98f, 0.44f, 2.36f), new(0.98f, 0.44f, 2.36f), 0.085f, 0.085f, 8, Chrome);
        foreach (int side in new[] { -1, 1 })
        {
            var lamp = new Vector3(side * 0.74f, 0.92f, 2.10f);
            mesh.Tube(lamp - new Vector3(0, 0, 0.26f), lamp, 0.10f, 0.165f, 12, paint);
            mesh.Tube(lamp, lamp + new Vector3(0, 0, 0.03f), 0.165f, 0.165f, 12, Chrome);
            mesh.Ball(lamp + new Vector3(0, 0, 0.02f), new(0.14f, 0.14f, 0.05f), detail: 1, Hex(0xE8E2CC));
        }
    }

    static void AddFender(MeshBuilder mesh, Vector3 middle, Vector3 paint, Vector3 patch)
    {
        mesh.AddLoft(
            [middle + new Vector3(0, -0.26f, -0.80f), middle + new Vector3(0, 0.08f, -0.52f),
                middle + new Vector3(0, 0.20f, 0),
                middle + new Vector3(0, 0.10f, 0.42f), middle + new Vector3(0, -0.12f, 0.66f)],
            [new(0.14f, 0.05f), new(0.20f, 0.13f), new(0.23f, 0.16f), new(0.22f, 0.16f), new(0.16f, 0.09f)],
            sides: 10, Vector3.UnitX, (along, _) => along < 0.25f ? patch : paint);
    }

    static void AddWheel(MeshBuilder mesh, Vector3 hub, int side)
    {
        var half = new Vector3(0.11f, 0, 0);
        mesh.Tube(hub - half, hub + half, WheelRadius, WheelRadius, 18, Rubber);
        var outside = hub + half * side;
        var step = new Vector3(0.012f * side, 0, 0);
        mesh.Tube(outside, outside + step, 0.27f, 0.27f, 14, Hex(0xD8CFBC));
        mesh.Tube(outside + step, outside + step * 4, 0.15f, 0.10f, 12, Chrome);
    }

    /// <summary>The lower half is a box. The upper half leans in on all sides and is mostly windows.</summary>
    static void AddCab(MeshBuilder mesh, Vector3 paint)
    {
        mesh.Box(new(0, 0.86f, -0.02f), new(1.50f, 0.76f, 1.12f), paint);
        const float sill = 1.22f;
        const float roof = 1.80f;

        // The four corners at a height, from back left, counterclockwise as seen from above.
        static Vector3[] Corners(float share, float outside) =>
        [
            new(-0.74f + 0.10f * share - outside, float.Lerp(sill, roof, share), -0.56f + 0.05f * share - outside),
            new(-0.74f + 0.10f * share - outside, float.Lerp(sill, roof, share), 0.52f - 0.24f * share + outside),
            new(0.74f - 0.10f * share + outside, float.Lerp(sill, roof, share), 0.52f - 0.24f * share + outside),
            new(0.74f - 0.10f * share + outside, float.Lerp(sill, roof, share), -0.56f + 0.05f * share - outside),
        ];

        AddWalls(mesh, Corners(0, 0), Corners(1, 0), paint, margin: 0);
        AddWalls(mesh, Corners(0.10f, 0.012f), Corners(0.84f, 0.012f), Glass, margin: 0.10f);
        mesh.Ball(new(0, roof - 0.02f, -0.12f), new(0.70f, 0.13f, 0.50f), detail: 2, paint);
        mesh.Tube(new(0, 1.24f, 0.55f), new(0, 1.74f, 0.33f), 0.022f, 0.022f, 4, paint);          // split windscreen
        foreach (int side in new[] { -1, 1 })
        {
            mesh.Box(new(side * 0.755f, 1.05f, -0.22f), new(0.03f, 0.03f, 0.16f), Chrome);        // door handle
            mesh.Tube(new(side * 0.76f, 1.22f, 0.40f), new(side * 0.98f, 1.40f, 0.46f), 0.015f, 0.015f, 4, Chrome);
            mesh.Tube(new(side * 0.98f, 1.40f, 0.45f), new(side * 0.98f, 1.40f, 0.48f), 0.09f, 0.09f, 10, Chrome);
        }
    }

    /// <param name="margin">Share of the width that is left out at either end, for the frame around a window.</param>
    static void AddWalls(MeshBuilder mesh, Vector3[] low, Vector3[] high, Vector3 color, float margin)
    {
        for (int i = 0; i < 4; i++)
        {
            int next = (i + 1) % 4;
            mesh.Quad(
                Vector3.Lerp(low[i], low[next], margin), Vector3.Lerp(low[i], low[next], 1 - margin),
                Vector3.Lerp(high[i], high[next], 1 - margin), Vector3.Lerp(high[i], high[next], margin), color);
        }
    }

    static void AddBed(MeshBuilder mesh, Vector3 paint)
    {
        float length = BedFront - BedBack;
        float middle = (BedFront + BedBack) / 2;
        float height = BedTop - BedFloor;
        mesh.Box(new(0, BedFloor - 0.05f, middle), new(HalfBed * 2, 0.10f, length), Planks);
        foreach (int side in new[] { -1, 1 })
        {
            mesh.Box(new(side * HalfBed, BedFloor + height / 2, middle), new(0.06f, height, length), paint);
            mesh.Tube(new(side * HalfBed, BedTop, BedFront), new(side * HalfBed, BedTop, BedBack), 0.045f, 0.045f, 6,
                paint * 0.9f);
        }
        mesh.Box(new(0, BedFloor + height / 2, BedFront), new(HalfBed * 2, height, 0.05f), paint);
        mesh.Box(new(0, BedFloor + height / 2, BedBack), new(HalfBed * 2, height, 0.05f), Rust);
        mesh.Tube(new(-0.2f, 1.30f, -1.05f), new(-0.2f, 1.42f, -0.85f), 0.36f, 0.36f, 14, Rubber);       // spare tire
        mesh.Box(new(0.36f, 1.02f, -1.9f), new(0.55f, 0.45f, 0.6f), Hex(0xA5834F));
    }

    static void AddPerches(MeshBuilder mesh, List<Perch>? perches)
    {
        if (perches == null) return;
        void Sit(float x, float y, float z, Vector3 outward) =>
            perches.Add(new Perch(mesh.ToWorld(new(x, y, z)), mesh.ToWorldDir(outward)));

        foreach (int side in new[] { -1, 1 })
        {
            Sit(side * 0.32f, 1.875f, -0.1f, new(side * 0.5f, 1, 0.3f));
            for (float z = -2.2f; z < -0.8f; z += 0.65f)
                Sit(side * HalfBed, BedTop + 0.045f, z, new(side, 0.6f, 0));
        }
        Sit(0, 1.43f, 1.15f, Vector3.UnitY);
        Sit(0.1f, 1.34f, 1.80f, new(0, 1, 0.6f));
    }
}
