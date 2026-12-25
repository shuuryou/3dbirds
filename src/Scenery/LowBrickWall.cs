using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A low brick wall between any two points, with a coping of bricks on their side. It follows the ground.
/// </summary>
public static class LowBrickWall
{
    const float PieceLength = 2.6f;         // meters; each piece is level, so a slope becomes steps
    const float Thickness = 0.26f;

    /// <param name="from">The left end, seen from the side where the bricks are; the other side stays plain.</param>
    public static void Add(Stage stage, Vector2 from, Vector2 to, float height, Vector3 brick, Vector3 mortar)
    {
        var along = Vector2.Normalize(to - from);
        float yaw = MathF.Atan2(-along.Y, along.X) * 180 / MathF.PI;
        float length = Vector2.Distance(from, to);
        int pieces = Math.Max(1, (int)MathF.Round(length / PieceLength));
        float width = length / pieces;
        for (int i = 0; i < pieces; i++)
        {
            var middle = Vector2.Lerp(from, to, (i + 0.5f) / pieces);
            const float below = 0.4f;
            var foot = stage.OnGround(middle.X, middle.Y) - new Vector3(0, below, 0);
            stage.Solid.At(foot, yaw, scale: 1, () =>
            {
                Brickwork.AddBlock(stage, Vector3.Zero, new(width, height + below, Thickness), brick, sides: false,
                    mortar);
                const int copings = 9;
                for (int stone = 0; stone < copings; stone++)
                {
                    float x = ((stone + 0.5f) / copings - 0.5f) * width;
                    stage.Solid.Box(new(x, height + below + 0.05f, 0), new(width / copings - 0.02f, 0.11f,
                        Thickness + 0.10f), (brick * 0.92f).Jitter(stage.Rng, 0.14f));
                }
            });
        }
    }
}
