using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Snowballs stacked around a candle, as children all over Finland build them on dark afternoons. The light comes
/// through the gaps and a little through the snow itself.
/// </summary>
public static class SnowLantern
{
    const float BallRadius = 0.15f;         // meters

    static readonly Vector3 Snow = Hex(0xF6E8E2);
    static readonly Vector3 Candle = Hex(0xFF7C34);

    /// <param name="power">Of its light, see <see cref="Lamp"/>; 0 for one that only glows.</param>
    public static void Add(Stage stage, Vector3 at, float scale = 1, float power = 5)
    {
        var mesh = stage.Solid;
        int[] ballsPerRing = [8, 6, 4];
        mesh.At(at, yawDegrees: stage.Between(0, 360), scale, () =>
        {
            for (int ring = 0; ring < ballsPerRing.Length; ring++)
            {
                int balls = ballsPerRing[ring];
                float radius = balls * BallRadius * 2.12f / MathF.Tau;
                float height = BallRadius * (0.75f + 1.55f * ring);
                mesh.Glow = 0.20f;
                for (int i = 0; i < balls; i++)
                {
                    var spot = OnCircle((i + ring % 2 * 0.5f) * MathF.Tau / balls, radius, height);
                    mesh.Ball(spot, new(BallRadius * stage.Between(0.92f, 1.06f)), detail: 1,
                        Mix(Snow, Candle, 0.12f));
                }
            }
            mesh.Glow = 0.16f;
            mesh.Ball(new(0, BallRadius * 5.35f, 0), new(BallRadius), detail: 1, Snow);
            mesh.Glow = 2.0f;
            mesh.Ball(new(0, 0.30f, 0), new(0.21f, 0.34f, 0.21f), detail: 1, Candle);
            mesh.Glow = 0;
        });
        if (power <= 0) return;
        stage.Lamps.Add(new Lamp(at + new Vector3(0, 0.45f * scale, 0), Candle, power, Reach: 6, Halo: 0.8f * scale,
            Flicker: 0.10f));
    }
}
