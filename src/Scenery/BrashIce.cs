using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>What is left when an iceberg falls apart: crumbs of ice, from a fist to a table, that drift
/// about.</summary>
public static class BrashIce
{
    static readonly Vector3 Color = Hex(0xE3EDF6);

    /// <summary>
    /// Scatters a number of pieces around a place, most of them in the middle and small. All pieces of one call are
    /// one mesh and drift together, so slowly that one only notices after a while.
    /// </summary>
    /// <param name="spread">Meters to either side, and to the front and back.</param>
    /// <param name="largest">Meters across.</param>
    public static void Add(Stage stage, Vector2 middle, Vector2 spread, int count, float largest)
    {
        if (stage.Water is not { } water) throw new InvalidOperationException("Ice needs water to float in.");
        var mesh = new MeshBuilder();
        for (int i = 0; i < count; i++)
        {
            float angle = stage.Between(0, MathF.Tau);
            float outward = stage.Between(0, 1);
            var place = middle + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * outward * spread;
            if (stage.Ground(place.X, place.Y) > water.Level - 0.4f) continue;

            float size = largest * (0.12f + 0.88f * MathF.Pow(stage.Rng.NextSingle(), 3)) / 2;
            var radii = new Vector3(size * stage.Between(0.8f, 1.5f), size * stage.Between(0.35f, 0.75f), size);
            mesh.Glow = stage.Between(0.2f, 1.6f);          // meters of ice that the light has to pass, see Ice
            mesh.Blob(new Vector3(place.X, water.Level, place.Y), radii, detail: 1, lumpiness: 0.22f,
                stage.Rng.Next(), _ => Color);
        }
        float phase = stage.Between(0, MathF.Tau);
        stage.Props.Add(new Prop(mesh, time => Matrix4x4.CreateTranslation(
            0.5f * MathF.Sin(time * 0.045f + phase),
            0.02f * MathF.Sin(time * 0.6f + phase),
            0.3f * MathF.Cos(time * 0.037f + phase)), SurfaceKind.Ice));
    }
}
