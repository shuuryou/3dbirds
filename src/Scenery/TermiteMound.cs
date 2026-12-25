using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A castle of spit and earth, built by blind architects, with chimneys for the ventilation. It is a cloth made of a
/// formula, see <see cref="Surface"/>: a cone, with ridges that wander as they climb.
/// </summary>
public static class TermiteMound
{
    static readonly Vector3 Earth = Hex(0xA0623C);
    static readonly Vector3 DarkEarth = Hex(0x6E3F28);

    /// <param name="towers">Side chimneys around the tallest one.</param>
    public static void Add(Stage stage, Vector3 at, float height, int towers = 3)
    {
        AddTower(stage, at, height, height * 0.30f, lean: stage.Between(-0.12f, 0.12f));
        for (int i = 0; i < towers; i++)
        {
            float angle = i * MathF.Tau / towers + stage.Between(-0.5f, 0.5f);
            float share = stage.Between(0.38f, 0.72f);
            var foot = at + OnCircle(angle, height * 0.20f);
            AddTower(stage, foot, height * share, height * 0.19f, lean: MathF.Cos(angle) * 0.10f);
        }
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, height * 0.4f, 0),
            new Vector3(0.35f, 0.62f, 0.35f) * height));
    }

    static void AddTower(Stage stage, Vector3 foot, float height, float radius, float lean)
    {
        float seed = stage.Between(0, 100);
        stage.Solid.AddSurface(columns: 18, rows: 12, (u, v) =>
        {
            float angle = -u * MathF.Tau;                                   // this way round, the outside is outside
            float narrowing = 0.16f + 0.84f * MathF.Pow(1 - v, 1.5f);
            float closed = MathF.Sqrt(MathF.Max(1 - v * v * v * v, 0));     // round at the top
            float ridges = 1 + 0.16f * MathF.Sin(angle * 5 + v * 3 + seed)
                + 0.22f * (Noise(MathF.Cos(angle) * 2 + seed, MathF.Sin(angle) * 2 + v * 5) - 0.5f);
            var around = OnCircle(angle, radius * narrowing * closed * ridges);
            return foot + around + new Vector3(lean * v * v * height, v * height - 0.1f, 0);
        }, (u, v, _) => Mix(DarkEarth, Earth, 0.35f + 0.5f * v + 0.3f * (Noise(u * 14, v * 9 + seed) - 0.5f)));
    }
}
