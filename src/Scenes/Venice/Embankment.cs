using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Venice;

/// <summary>
/// A piece of Venice that one can stand on: a paved platform with straight ends, whose sides may run at a slant. The
/// city in the scene is four of these with water in between. In meters.
/// </summary>
/// <param name="Left">X of the left edge at a given Z.</param>
/// <param name="Front">Z of the edge toward us.</param>
sealed record Embankment(Func<float, float> Left, Func<float, float> Right, float Front, float Back)
{
    const float RowDepth = 0.52f;
    const float StoneLength = 1.05f;
    const float Joint = 0.022f;
    const float EdgeWidth = 0.55f;
    const float FurthestPaving = -16;       // beyond this one sees no stones, only a floor

    static readonly Vector3 Trachyte = Hex(0xA9A49C);
    static readonly Vector3 WhiteStone = Hex(0xEDE6D8);
    static readonly Vector3 WetBrick = Hex(0x8E6350);
    static readonly Vector3 Weed = Hex(0x4E6A44);

    public void Build(Stage stage, float waterLevel)
    {
        const float step = 2;
        for (float z = Front; z > Back; z -= step)
        {
            float far = MathF.Max(z - step, Back);
            stage.Solid.Quad(new(Left(z), -0.02f, z), new(Right(z), -0.02f, z), new(Right(far), -0.02f, far),
                new(Left(far), -0.02f, far), Trachyte * (z > FurthestPaving ? 0.62f : 0.95f));
            AddWall(stage, new(Left(z), 0, z), new(Left(far), 0, far), waterLevel);
            AddWall(stage, new(Right(z), 0, z), new(Right(far), 0, far), waterLevel);
        }
        AddWall(stage, new(Left(Front), 0, Front), new(Right(Front), 0, Front), waterLevel);
        AddWall(stage, new(Left(Back), 0, Back), new(Right(Back), 0, Back), waterLevel);
        LayStones(stage);
    }

    /// <summary>
    /// White stone along the edge, brick below it, and a green line that shows how high the last tide came.
    /// </summary>
    static void AddWall(Stage stage, Vector3 from, Vector3 to, float waterLevel)
    {
        const float underWater = 0.6f;
        float length = Vector3.Distance(from, to);
        bool isNearby = MathF.Abs(from.X) < 32 && from.Z > -30;
        int blocks = isNearby ? Math.Max(1, (int)(length / 1.6f)) : 1;
        for (int i = 0; i < blocks; i++)
        {
            var start = Vector3.Lerp(from, to, i / (float)blocks);
            var end = Vector3.Lerp(from, to, (i + 1f) / blocks);
            void Band(float top, float bottom, Vector3 color) =>
                stage.Solid.Quad(start with { Y = top }, end with { Y = top }, end with { Y = bottom },
                    start with { Y = bottom }, color.Jitter(stage.Rng, 0.08f));
            Band(0.03f, -0.30f, WhiteStone);
            Band(-0.30f, waterLevel + 0.26f, WetBrick);
            Band(waterLevel + 0.26f, waterLevel - underWater, Weed);
        }
    }

    /// <summary>Rows of gray stones, each row shifted by half a stone, with white ones along the front.</summary>
    void LayStones(Stage stage)
    {
        const float height = 0.005f;
        int row = 0;
        for (float z = Front; z > MathF.Max(Back, FurthestPaving); row++)
        {
            bool isEdge = row == 0;
            float depth = isEdge ? EdgeWidth : RowDepth;
            float reach = (36 - z) * 0.66f + 1.5f;          // no further than the camera sees
            float left = MathF.Max(Left(z), -reach);
            float right = MathF.Min(Right(z), reach);
            // The sides run at a slant, so at the far edge of the row they are somewhere else.
            float farLeft = MathF.Max(Left(z - depth), -reach);
            float farRight = MathF.Min(Right(z - depth), reach);
            for (float x = left - row % 2 * StoneLength / 2; x < right; x += StoneLength)
            {
                float from = MathF.Max(x + Joint, left);
                float to = MathF.Min(x + StoneLength - Joint, right);
                if (to - from < 0.05f) continue;
                var color = (isEdge ? WhiteStone : Trachyte).Jitter(stage.Rng, isEdge ? 0.05f : 0.10f);
                // The first and the last stone are cut along the edge of the quay, and so is any other in its way.
                float farFrom = from <= left ? farLeft : Math.Clamp(from, farLeft, farRight);
                float farTo = to >= right ? farRight : Math.Clamp(to, farLeft, farRight);
                stage.Solid.Quad(new(from, height, z - Joint), new(to, height, z - Joint),
                    new(farTo, height, z - depth + Joint), new(farFrom, height, z - depth + Joint), color);
            }
            z -= depth;
        }
    }
}
