using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Faroes;

/// <summary>
/// A piece of cliff that the sea forgot to take: broad shoulders, and a peak that stands to one side.
/// </summary>
/// <param name="Center">(X, Z) in meters.</param>
/// <param name="Radii">Of the foot, along X and Z.</param>
/// <param name="Shoulder">Height of the flat part.</param>
/// <param name="Peak">How much higher the peak is.</param>
/// <param name="PeakAt">Where it stands, seen from the center.</param>
/// <param name="Column">Thickness of the columns.</param>
sealed record SeaStack(Vector2 Center, Vector2 Radii, float Shoulder, float Peak, Vector2 PeakAt, float Column)
{
    const float SeaLevel = Coast.SeaLevel;

    /// <summary>0 in the middle, 1 at the waterline.</summary>
    float Outward(float x, float z)
    {
        var place = (new Vector2(x, z) - Center) / Radii;
        float angle = MathF.Atan2(place.Y, place.X);
        // Noise runs along a line, and a rock is round. Walking around on a circle through the noise joins the ends.
        float ragged = Noise(MathF.Cos(angle) * 1.7f + Center.X, MathF.Sin(angle) * 1.7f + 20) - 0.5f;
        return place.Length() * (1 - 0.28f * ragged);
    }

    /// <summary>The shape without the columns, in meters above zero.</summary>
    float Surface(float x, float z)
    {
        float outward = Outward(x, z);
        float height = Shoulder - SeaLevel;
        float terraces = 0.20f * SmoothStep(0.42f, 0.84f, outward);
        float walls = 0.80f * SmoothStep(0.80f, 1.03f, outward);
        float fromPeak = ((new Vector2(x, z) - Center - PeakAt) / Radii).Length();
        float peak = Peak * (0.6f * SmoothStep(0.56f, 0.42f, fromPeak) + 0.4f * SmoothStep(0.36f, 0.22f, fromPeak));
        return Shoulder - height * (terraces + walls) + peak * SmoothStep(1, 0.6f, outward);
    }

    float? ColumnTop(float x, float z)
    {
        float outward = Outward(x, z);
        float chance = Noise(x * 9.7f, z * 9.7f);                   // the same for the same column, every time
        if (outward > 1.22f) return null;
        if (outward > 1.0f) return chance > 0.45f ? SeaLevel - 0.6f + 1.7f * chance : null;    // broken stumps
        // Heights in steps, so that here and there a few columns make a ledge together.
        float wanted = Surface(x, z) + (chance - 0.5f) * 1.3f * Column;
        float step = 0.45f * Column;
        return MathF.Round(wanted / step) * step;
    }

    /// <param name="perches">Receives the tops of the columns that a bird would choose, and that we can see.</param>
    public void Add(Stage stage, Vector3 grass, List<Perch>? perches = null)
    {
        var columns = new BasaltColumns(Column, ColumnTop, SeaLevel - 1.5f)
        {
            WetBelow = SeaLevel + 1.6f,
            Whitened = perches == null ? 0.5f : 0.85f,
            Cover = top => IsGrassy(top) ? grass.Jitter(stage.Rng, 0.15f) : null,
        };
        var tops = columns.AddTo(stage, Center.X - Radii.X * 1.3f, Center.X + Radii.X * 1.3f,
            Center.Y - Radii.Y * 1.3f, Center.Y + Radii.Y * 1.3f);
        AddSurf(stage);
        if (perches == null) return;

        foreach (var top in tops.Where(IsGrassy))
        {
            for (int i = 0; i < 3; i++)
            {
                var foot = top + OnCircle(stage.Between(0, MathF.Tau), stage.Between(0.2f, 0.5f) * Column);
                Turf.AddTuft(stage, foot, blades: 8, stage.Between(0.16f, 0.32f), grass);
            }
        }
        foreach (var top in tops)
        {
            bool isHighEnough = top.Y > SeaLevel + 5;
            bool isInView = top.Z > Center.Y - 1.5f || top.Y > Shoulder + 0.5f;
            // Everybody wants to sit at the top. Offer only a few places there, or the ledges stay empty.
            bool isOnPeak = top.Y > Shoulder + 1.2f;
            if (!isHighEnough || !isInView || isOnPeak && stage.Rng.NextSingle() > 0.4f) continue;
            var outward = new Vector3(top.X - Center.X, 2, top.Z - Center.Y);
            perches.Add(new Perch(top, Vector3.Normalize(outward)));
        }
        // A stack is not part of the ground: birds fly around it, not over it.
        float toShoulder = (Shoulder - SeaLevel) / 2;
        var middle = new Vector3(Center.X, SeaLevel + toShoulder, Center.Y);
        stage.Obstacles.Add(new Obstacle(middle, new(Radii.X * 0.8f, toShoulder * 1.1f, Radii.Y * 0.8f)));
        var peak = new Vector3(Center.X + PeakAt.X, Shoulder + Peak * 0.3f, Center.Y + PeakAt.Y);
        stage.Obstacles.Add(new Obstacle(peak, new(Radii.X * 0.35f, Peak * 0.6f, Radii.Y * 0.35f)));
    }

    /// <summary>Grass needs a flat place where the waves do not reach.</summary>
    bool IsGrassy(Vector3 top)
    {
        bool isOnShoulder = top.Y > Shoulder - 0.6f && Outward(top.X, top.Z) < 0.55f;
        return isOnShoulder && Noise(top.X * 0.5f, top.Z * 0.5f + 7) > 0.30f;
    }

    void AddSurf(Stage stage)
    {
        int points = (int)MathF.Max(16, Radii.X * 5);
        var shore = new List<Vector2>();
        for (int i = 0; i < points; i++)
        {
            var direction = OnCircle(i * MathF.Tau / points, 1);
            var place = new Vector2(direction.X, direction.Z);
            // Outward() is proportional to the distance, so one look tells where it would be exactly 1.
            float atRim = Outward(Center.X + place.X * Radii.X, Center.Y + place.Y * Radii.Y);
            shore.Add(Center + place * Radii / atRim);
        }
        Surf.Add(stage, shore, SeaLevel, spray: 26, isClosed: true);
    }
}
