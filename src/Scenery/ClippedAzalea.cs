using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>An azalea clipped into a cushion, twice a year, for four hundred years.</summary>
static class ClippedAzalea
{
    /// <param name="size">Half its depth in meters; it is a little wider than that.</param>
    public static void Add(Stage stage, Vector3 at, float size)
    {
        var green = Hex(0x3F6630).Jitter(stage.Rng, 0.14f);
        stage.Solid.Blob(at, new Vector3(size * 1.3f, size * 0.85f, size), detail: 3, lumpiness: 0.05f,
            stage.Rng.Next(), direction => (green * (0.85f + 0.25f * direction.Y)).Jitter(stage.Rng, 0.16f));
    }
}
