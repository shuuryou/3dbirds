using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Rooftops;

/// <summary>
/// The brick box where the stairs come out on the roof, with an iron door, a lamp over it, and the aerials of the whole
/// house on top.
/// </summary>
static class StairHouse
{
    const float Width = 5.6f;
    const float Height = 3.1f;
    const float Depth = 3.6f;

    static readonly Vector3 Iron = Hex(0x2E3338);

    /// <param name="foot">Middle of the front wall, on the roof.</param>
    public static void Add(Stage stage, Vector3 foot, List<Perch> perches)
    {
        var mesh = stage.Solid;
        Brickwork.AddBlock(stage, foot - new Vector3(0, 0, Depth / 2), new(Width, Height, Depth), Hex(0x7E4636));
        mesh.Box(foot + new Vector3(0, Height + 0.08f, -Depth / 2), new(Width + 0.35f, 0.18f, Depth + 0.35f),
            Hex(0x5E5C5D));
        HangDoor(stage, foot + new Vector3(-1.1f, 0, 0));
        RunDrainpipe(mesh, foot + new Vector3(Width / 2 - 0.35f, 0, 0.12f));
        stage.Obstacles.Add(new Obstacle(foot + new Vector3(0, Height * 0.45f, -Depth / 2),
            new(Width * 0.58f, Height * 0.75f, Depth * 0.62f)));

        float top = Height + 0.17f;
        for (float x = -Width / 2 + 0.3f; x < Width / 2; x += 0.95f)
            perches.Add(new Perch(foot + new Vector3(x, top, 0.05f), Vector3.UnitY, Facing: Vector3.UnitZ));
        Aerial.Add(stage, foot + new Vector3(-2.0f, top, -1.2f), boomHeight: 2.5f, yaw: 14, length: 3.0f, perches);
        Aerial.Add(stage, foot + new Vector3(0.4f, top, -2.4f), boomHeight: 4.0f, yaw: 20, length: 3.4f, perches);
        Aerial.Add(stage, foot + new Vector3(2.2f, top, -1.0f), boomHeight: 3.1f, yaw: 8, length: 2.7f, perches);
    }

    static void HangDoor(Stage stage, Vector3 sill)
    {
        var mesh = stage.Solid;
        var green = Hex(0x3F5E52);
        mesh.Box(sill + new Vector3(0, 0.08f, 0.28f), new(1.5f, 0.16f, 0.62f), Hex(0x5E5C5D));
        mesh.Box(sill + new Vector3(0, 1.22f, 0.02f), new(1.26f, 2.24f, 0.10f), Iron);
        mesh.Box(sill + new Vector3(0, 1.20f, 0.05f), new(1.06f, 2.08f, 0.10f), green);
        foreach (float y in new[] { 0.70f, 1.62f })
            mesh.Box(sill + new Vector3(0, y, 0.11f), new(0.80f, 0.72f, 0.02f), green * 0.8f);
        mesh.Tube(sill + new Vector3(0.40f, 1.12f, 0.12f), sill + new Vector3(0.40f, 1.32f, 0.12f), 0.03f, 0.03f, 5,
            Hex(0xB9A06A));

        // A bulb under a tin hat. It has been on since 1974.
        var lamp = sill + new Vector3(0, 2.72f, 0.42f);
        mesh.Tube(sill + new Vector3(0, 2.86f, 0), lamp + new Vector3(0, 0.14f, 0), 0.025f, 0.025f, 4, Iron);
        mesh.Tube(lamp + new Vector3(0, 0.02f, 0), lamp + new Vector3(0, 0.18f, 0), 0.26f, 0.07f, 10, green);
        mesh.Glow = 3;
        mesh.Ball(lamp, new(0.085f), detail: 1, Hex(0xFFDFA0));
        mesh.Glow = 0;
        var shine = lamp + new Vector3(0, -0.05f, 0.25f);
        stage.Lamps.Add(new Lamp(shine, Hex(0xFFBE74), Power: 15, Reach: 10, Halo: 0.9f));
    }

    static void RunDrainpipe(MeshBuilder mesh, Vector3 foot)
    {
        mesh.Tube(foot, foot + new Vector3(0, Height, 0), 0.07f, 0.07f, 7, Iron);
        for (float y = 0.4f; y < Height; y += 0.9f)
            mesh.Tube(foot + new Vector3(0, y, 0), foot + new Vector3(0, y + 0.08f, 0), 0.10f, 0.10f, 7, Iron);
    }
}
