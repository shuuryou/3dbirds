using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Ice that light can wander through. The shape is a formula, see <see cref="Sculpture"/>, and that has a second use:
/// whoever can ask of any point whether it is ice can also find out how much ice is in the way of the sun. So for
/// every corner we walk toward the sun, count the meters that lead through ice, and store the sum. The shader turns
/// meters into turquoise (shadeIce in world.frag). It costs nothing while the scene runs, because bergs and suns stand
/// still.
/// </summary>
public static class Ice
{
    const int StepsToSun = 14;
    const float MostMeters = 14;            // from here on it is dark in there anyway

    static readonly Vector3 Snow = Hex(0xE9EFF8);
    static readonly Vector3 BareIce = Hex(0xD6E6F2);

    /// <param name="depth">Meters below the surface at any place in the world, below zero in the air.</param>
    /// <param name="cell">Meters; how finely it is carved.</param>
    /// <param name="age">How blue it is where the sun shines on it: 0 is fresh snow all over, 1 is old ice.</param>
    /// <param name="pose">For ice that floats and rocks; without it, it stays where it is.</param>
    /// <param name="inTheDark">
    /// Extra meters of ice for the light at a place, for where the walk toward the sun is too short to find the end.
    /// Deep in a cave, a few dozen make it dark.
    /// </param>
    public static void Add(Stage stage, Func<Vector3, float> depth, Vector3 low, Vector3 high, float cell,
        float age = 0.35f, Func<float, Matrix4x4>? pose = null, Func<Vector3, float>? inTheDark = null)
    {
        var mesh = new MeshBuilder();
        var toSun = Vector3.Normalize(stage.Look.SunDirection);
        float waterLevel = stage.Water?.Level ?? float.NegativeInfinity;

        mesh.AddSculpture(depth, low, high, cell, (place, normal) =>
        {
            // What faces the sky has snow on it, and light does not get far in snow.
            float snowed = SmoothStep(0.55f, 0.85f, normal.Y);
            float meters = MetersToSun(depth, place, normal, toSun, cell);
            meters = MathF.Max(meters, age * 3.5f * Crevice(depth, place, normal, cell));
            meters = MathF.Max(meters, age * 2.2f * Noise(place.X * 0.35f + place.Y * 0.5f, place.Z * 0.35f + 7));
            // The waves have washed away the snow along the waterline.
            meters += 2.6f * SmoothStep(1.5f * MathF.Sqrt(cell), 0, place.Y - waterLevel);
            meters += inTheDark?.Invoke(place) ?? 0;
            var extra = new Vector2(0, meters * (1 - snowed));
            return new Sculpture.Finish(Mix(BareIce, Snow, snowed), extra);
        });
        stage.Props.Add(new Prop(mesh, pose ?? (_ => Matrix4x4.Identity), SurfaceKind.Ice));
    }

    static float MetersToSun(Func<Vector3, float> depth, Vector3 place, Vector3 normal, Vector3 toSun, float cell)
    {
        float step = MathF.Max(MostMeters / StepsToSun, cell * 0.5f);
        var start = place - normal * cell * 0.3f;           // just under the skin
        float meters = 0;
        for (int i = 1; i <= StepsToSun; i++)
            meters += step * SmoothStep(-0.2f, 0.4f, depth(start + toSun * (i * step)));
        return MathF.Min(meters, MostMeters);
    }

    /// <summary>
    /// 1 at the bottom of a crack, 0 on open wall. Go straight out from the surface: on a flat wall you are as deep in
    /// the air as you have walked, and in a crack the other side is already close.
    /// </summary>
    static float Crevice(Func<Vector3, float> depth, Vector3 place, Vector3 normal, float cell)
    {
        float walked = cell * 1.8f;
        float air = -depth(place + normal * walked) / walked;
        return SmoothStep(0.85f, 0.25f, air);
    }
}
