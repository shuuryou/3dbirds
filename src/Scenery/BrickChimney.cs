using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The stack at the end of a roof where the flues of the whole house come out, each with a clay pot of its own.
/// </summary>
public static class BrickChimney
{
    const float PotHeight = 0.75f;
    const float PotGap = 0.74f;

    static readonly Vector3 Clay = Hex(0xB0603C);
    static readonly Vector3 Stone = Hex(0x6E6A68);

    /// <param name="foot">Where it stands on the roof.</param>
    /// <param name="height">Up to the capstone.</param>
    /// <param name="smoking">The pot under which somebody is cooking, counted from the left; -1 for none.</param>
    public static void Add(Stage stage, Vector3 foot, int pots, float height, List<Perch>? perches, int smoking = -1)
    {
        var mesh = stage.Solid;
        float width = pots * PotGap + 0.35f;
        const float depth = 1.05f;
        Brickwork.AddBlock(stage, foot, new(width, height, depth), Brickwork.Red);
        // Two courses that stick out a little each, then a slab: it throws the rain clear of the wall.
        Brickwork.AddBlock(stage, foot + new Vector3(0, height - 0.55f, 0), new(width + 0.16f, 0.34f, depth + 0.16f),
            Brickwork.Red * 0.85f);
        var slab = foot + new Vector3(0, height, 0);
        mesh.Box(slab, new(width + 0.36f, 0.14f, depth + 0.36f), Stone);

        for (int i = 0; i < pots; i++)
        {
            var pot = slab + new Vector3((i - (pots - 1) / 2f) * PotGap, 0.07f, 0);
            var clay = Clay.Jitter(stage.Rng, 0.18f);
            float tall = PotHeight * stage.Between(0.85f, 1.15f);
            var rim = pot + new Vector3(0, tall, 0);
            mesh.Tube(pot, rim, 0.25f, 0.19f, 12, clay);
            mesh.Tube(rim - new Vector3(0, 0.10f, 0), rim, 0.25f, 0.25f, 12, clay * 1.1f);
            mesh.Tube(rim, rim + new Vector3(0, 0.01f, 0), 0.16f, 0.16f, 12, Hex(0x120E0D));
            if (i == smoking) stage.Smoke.Add(new SmokeSource(rim, 1.1f, new(0.8f, 0.2f, -0.2f)));
            // Nobody sits on a chimney that is in use. The others are the warmest seats in town.
            else perches?.Add(new Perch(rim + new Vector3(0, 0.01f, 0), Vector3.UnitY));
        }
        stage.Obstacles.Add(new Obstacle(foot + new Vector3(0, height / 2, 0),
            new(width / 2 + 0.3f, height * 0.62f, depth / 2 + 0.3f)));
        if (perches == null) return;
        foreach (int side in new[] { -1, 1 })
            perches.Add(new Perch(slab + new Vector3(side * (width / 2 + 0.02f), 0.07f, 0.35f), Vector3.UnitY));
    }
}
