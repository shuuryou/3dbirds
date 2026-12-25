using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Castle;

/// <summary>The left side: the round tower with a bite out of it, and what is left of the wall with the
/// gate.</summary>
static class Keep
{
    const float Radius = 3.5f;

    public static readonly Vector3 TowerSpot = new(-14.3f, 0, -4.2f);

    static readonly Vector3 WallFrom = new(-11.2f, 0.2f, -4.6f);
    static readonly Vector3 WallTo = new(-3.4f, 0, -7.0f);

    /// <summary>The way the wall with the gate looks: toward us, and a little to the right.</summary>
    public static Vector3 WallFacing =>
        Vector3.Normalize(Vector3.Cross(Vector3.UnitY, WallFrom - WallTo with { Y = WallFrom.Y }));

    /// <summary>At the foot of that wall, between the tower and the gate, where there is no door.</summary>
    public static Vector3 BlindSpot => Vector3.Lerp(WallFrom, WallTo, 0.23f) + WallFacing * 0.12f;

    public static void Add(Stage stage)
    {
        var at = stage.OnGround(TowerSpot.X, TowerSpot.Z);
        var tower = WallPlan.Round(at, Radius, TowerTop) with
        {
            Thickness = 0.9f,
            InnerShade = 0.45f,
            Openings =
            [
                new GothicOpening(Around(128), Sill: 5.6f, HalfWidth: 0.42f, Spring: 7.0f),
                new GothicOpening(Around(75), Sill: -1, HalfWidth: 0.75f, Spring: 1.5f),
                // Opposite each other, so that the moon looks through the tower.
                new GothicOpening(Around(262), Sill: 5.56f, HalfWidth: 0.55f, Spring: 7.0f),
            ],
        };
        RuinedWall.Add(stage, tower, stage.SideA);
        Ivy.Add(stage, tower, Around(85), Around(190), height: 9.5f, leaves: 1500);
        Ivy.Add(stage, tower, Around(5), Around(60), height: 3.2f, leaves: 300);
        ClimbInside(stage, at);
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 4.5f, 0), new Vector3(4, 7, 4)));
        BuildGate(stage);
    }

    /// <summary>From an angle in degrees to meters along the wall: 0 is on the right, 90 toward us.</summary>
    static float Around(float degrees) => degrees * MathF.PI / 180 * Radius;

    /// <summary>Whole at the back left, with its battlements; and gone at the front right, down to the first
    /// floor.</summary>
    static float TowerTop(float along)
    {
        float degrees = along / Radius * 180 / MathF.PI;
        float fromBreak = MathF.Abs(MathF.IEEERemainder(degrees - 48, 360));
        float ragged = 1.5f * (Noise(along * 0.9f, 5) - 0.5f);
        float height = 3.4f + 8.6f * SmoothStep(16, 74, fromBreak) + ragged * SmoothStep(110, 60, fromBreak);
        bool isBetweenBattlements = along % 1.9f < 0.8f;
        return height > 11 && !isBetweenBattlements ? height + 0.9f : height;
    }

    /// <summary>What is left of the spiral stairs: steps that stick out of the wall and lead nowhere.</summary>
    static void ClimbInside(Stage stage, Vector3 at)
    {
        const int steps = 22;
        for (int i = 0; i < steps; i++)
        {
            float angle = (185 + i * 8.5f) * MathF.PI / 180;
            var place = Matrix4x4.CreateTranslation(Radius - 1.25f, 2.2f + i * 0.34f, 0)
                * Matrix4x4.CreateRotationY(-angle) * Matrix4x4.CreateTranslation(at);
            stage.Solid.At(place, () => stage.Solid.Box(Vector3.Zero, new(1.0f, 0.18f, 0.50f), Hex(0x8A909C)));
        }
    }

    static void BuildGate(Stage stage)
    {
        var wall = WallPlan.Straight(WallFrom, WallTo, along =>
            5.4f - 0.9f * SmoothStep(1, 4, along) - 3.6f * SmoothStep(6.3f, 8.1f, along)
            + 1.0f * (Noise(along * 1.3f, 9) - 0.5f)) with
        {
            Openings = [new GothicOpening(Center: 4.7f, Sill: -1, HalfWidth: 1.15f, Spring: 1.7f)],
        };
        RuinedWall.Add(stage, wall, stage.SideA);
        Ivy.Add(stage, wall, -0.3f, 0.9f, height: 4.5f, leaves: 200);
        Ivy.Add(stage, wall, 6.1f, 8.1f, height: 2.6f, leaves: 260);
        stage.Obstacles.Add(new Obstacle(new(-9, 2.2f, -5), new(3, 3, 1)));
    }
}
