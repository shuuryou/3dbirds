using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A television aerial, from the days when every flat had one of its own. The rods are cut to the length of the waves
/// they catch, and the whole comb points at the transmitter. So on any roof they all look the same way, like cows.
/// </summary>
public static class Aerial
{
    static readonly Vector3 Metal = Hex(0x7E858C);
    static readonly Vector3 Mast = Hex(0x4C5158);

    /// <param name="boomHeight">Meters above the foot.</param>
    /// <param name="yaw">Where it points, in degrees: 0 is toward the right.</param>
    /// <param name="length">Of the boom, the long bar that carries the rods.</param>
    public static void Add(Stage stage, Vector3 foot, float boomHeight, float yaw, float length, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        var turn = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180);
        var ahead = Vector3.Transform(Vector3.UnitX, turn);
        var across = Vector3.Transform(Vector3.UnitZ, turn);
        var up = Vector3.UnitY;
        var boom = foot + up * boomHeight;

        mesh.Tube(foot, boom + up * 0.35f, 0.045f, 0.030f, 6, Mast);
        var back = boom - ahead * length * 0.42f;
        var front = boom + ahead * length * 0.58f;
        mesh.Tube(back, front, 0.030f, 0.030f, 4, Metal);

        const int rods = 8;
        for (int i = 0; i < rods; i++)
        {
            var middle = Vector3.Lerp(back, front, (i + 0.2f) / rods);
            float reach = 0.62f - 0.035f * i;           // shorter toward the front
            mesh.Tube(middle - across * reach, middle + across * reach, 0.016f, 0.016f, 4, Metal);
        }
        // Behind the comb stands a mirror: two bars that throw back what slipped through.
        foreach (int side in new[] { -1, 1 })
        {
            var bar = back - ahead * 0.10f + up * side * 0.26f;
            mesh.Tube(back, bar, 0.018f, 0.018f, 4, Metal);
            mesh.Tube(bar - across * 0.66f, bar + across * 0.66f, 0.018f, 0.018f, 4, Metal);
        }

        if (perches == null) return;
        perches.Add(new Perch(boom + up * 0.35f, up));
        for (float distance = 0.35f; distance < length - 0.2f; distance += 0.80f)
        {
            var seat = back + ahead * distance;
            bool isAtMast = Vector3.Distance(seat, boom) < 0.3f;
            if (!isAtMast) perches.Add(new Perch(seat + up * 0.03f, up, Facing: across));
        }
    }
}
