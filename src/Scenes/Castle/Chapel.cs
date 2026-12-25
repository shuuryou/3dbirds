using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Castle;

/// <summary>
/// The right side: a chapel without a roof. The moon stands behind its windows and draws them on the grass, all the
/// way to our feet. Nobody painted that light; it is simply where the shadow is not.
/// </summary>
static class Chapel
{
    static readonly Vector3 PaleStone = Hex(0x868C9A);

    public static void Add(Stage stage)
    {
        BuildWindowWall(stage);
        BuildGable(stage);
        RaisePillars(stage);
    }

    static void BuildWindowWall(Stage stage)
    {
        var from = new Vector3(5.8f, 0, -5.6f);
        var to = new Vector3(18.4f, 0, -7.0f);
        var wall = WallPlan.Straight(from, to, along =>
            // Crumbled down in steps on the left, and the foot of a gable on the right.
            1.6f + 6.2f * SmoothStep(0.2f, 2.6f, along) + 1.5f * SmoothStep(3, 7, along)
            - 1.6f * SmoothStep(8, 12.6f, along) + 1.3f * (Noise(along * 1.1f, 3) - 0.5f)) with
        {
            Color = PaleStone,
            Openings =
            [
                new GothicOpening(Center: 2.9f, Sill: 2.04f, HalfWidth: 0.95f, Spring: 4.1f, HasTracery: true),
                new GothicOpening(Center: 6.3f, Sill: 1.7f, HalfWidth: 1.30f, Spring: 4.8f, HasTracery: true),
                new GothicOpening(Center: 9.8f, Sill: 2.04f, HalfWidth: 0.95f, Spring: 4.1f),
            ],
        };
        RuinedWall.Add(stage, wall, stage.SideB);
        foreach (float along in new[] { 4.55f, 8.15f })
            AddButtress(stage, wall, along);
        Ivy.Add(stage, wall, 0, 2.2f, height: 5.5f, leaves: 420);
        Ivy.Add(stage, wall, 10.6f, 12.6f, height: 7.5f, leaves: 620);
        stage.Obstacles.Add(new Obstacle(new(12.2f, 3.8f, -6.3f), new(6.4f, 5, 1.1f)));
    }

    /// <summary>A pillar that leans against the wall, in two steps with a slanting top, to hold a roof that is gone.
    /// </summary>
    static void AddButtress(Stage stage, WallPlan wall, float along)
    {
        var mesh = stage.Solid;
        foreach (var (width, depth, height) in new[] { (0.75f, 1.05f, 2.6f), (0.62f, 0.62f, 5.2f) })
        {
            Vector3 At(int side, float up, float outward) => wall.Place(along + side * width / 2, up, outward);
            var color = (PaleStone * 0.96f).Jitter(stage.Rng, 0.1f);
            mesh.Quad(At(-1, -0.6f, depth), At(1, -0.6f, depth), At(1, height, depth), At(-1, height, depth), color);
            mesh.Quad(At(-1, height, depth), At(1, height, depth), At(1, height + 0.7f, 0), At(-1, height + 0.7f, 0),
                color * 1.1f);
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Quad(At(side, -0.6f, 0), At(side, -0.6f, depth), At(side, height, depth), At(side, height, 0),
                    color);
                mesh.Tri(At(side, height, 0), At(side, height, depth), At(side, height + 0.7f, 0), color);
            }
        }
    }

    /// <summary>The end wall runs toward us on the right, and steps down as it comes.</summary>
    static void BuildGable(Stage stage)
    {
        // It starts inside the end of the other wall, so that the corner is shut.
        var from = new Vector3(18.3f, 0, -7.2f);
        var to = new Vector3(20.3f, 0, 3.0f);
        var wall = WallPlan.Straight(from, to, along =>
            8.2f - 6.6f * SmoothStep(1, 10, along) + 1.3f * (Noise(along * 1.0f, 14) - 0.5f)) with
        {
            Color = PaleStone,
            Openings = [new GothicOpening(Center: 4.6f, Sill: -1, HalfWidth: 1.0f, Spring: 1.7f)],
        };
        RuinedWall.Add(stage, wall, stage.SideB);
        stage.Obstacles.Add(new Obstacle(new(19.3f, 2.5f, -2.6f), new(1.2f, 4, 4.5f)));
    }

    /// <summary>What held up the vault: a row of round pillars, broken off at different heights.</summary>
    static void RaisePillars(Stage stage)
    {
        (float X, float Z, float Height)[] pillars = [(7.2f, -0.6f, 1.5f), (11.2f, -1.0f, 3.4f), (15.2f, -1.4f, 0.9f)];
        foreach (var (x, z, height) in pillars)
        {
            var foot = stage.OnGround(x, z);
            var mesh = stage.Solid;
            mesh.Box(foot + new Vector3(0, 0.12f, 0), new(1.35f, 0.5f, 1.35f), PaleStone * 0.92f);
            const float drum = 0.55f;
            int drums = (int)(height / drum);
            var top = foot + new Vector3(0, 0.37f, 0);
            for (int i = 0; i < drums; i++)
            {
                // Each drum is a little out of line with the one below.
                var shift = new Vector3(stage.Between(-0.03f, 0.03f), 0, stage.Between(-0.03f, 0.03f));
                var next = top + new Vector3(0, drum, 0);
                mesh.Tube(top + shift, next + shift, 0.46f, 0.45f, 12, PaleStone.Jitter(stage.Rng, 0.12f));
                top = next;
            }
            stage.SideB.Add(new Perch(top, Vector3.UnitY));
            stage.Obstacles.Add(new Obstacle(foot + new Vector3(0, height / 2, 0), new(0.7f, height * 0.7f, 0.7f)));
        }
    }
}
