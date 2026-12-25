using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// An iron pole with tubes full of seeds and a cage of peanuts, put up for the blue tits. The blue tits have been
/// waiting since Tuesday.
/// </summary>
public static class BirdFeeder
{
    const float ArmLength = 0.95f;
    const float TubeLength = 0.95f;
    const float TubeRadius = 0.15f;
    const float PegLength = 0.17f;

    static readonly Vector3 Iron = Hex(0x2F3A36);
    static readonly Vector3 Green = Hex(0x3F6E4C);
    static readonly Vector3 Seeds = Hex(0xC7A869);
    static readonly Vector3 Peanuts = Hex(0xB07648);

    /// <param name="height">Up to the arms, in meters.</param>
    /// <param name="perches">Receives the pegs, with the guest facing its meal.</param>
    public static void Add(Stage stage, Vector3 foot, float height, float yaw, List<Perch> perches)
    {
        const int arms = 3;
        var mesh = stage.Solid;
        var top = foot + new Vector3(0, height, 0);
        mesh.Tube(foot - new Vector3(0, 0.3f, 0), top + new Vector3(0, 0.35f, 0), 0.045f, 0.035f, 7, Iron);
        mesh.Ball(top + new Vector3(0, 0.40f, 0), new(0.075f), detail: 1, Iron);
        for (int i = 0; i < arms; i++)
        {
            float angle = yaw * MathF.PI / 180 + i * MathF.Tau / arms;
            var end = top + OnCircle(angle, ArmLength);
            mesh.Hose([top, top + OnCircle(angle, ArmLength * 0.5f, 0.28f), end + new Vector3(0, 0.12f, 0), end],
                [0.028f, 0.026f, 0.022f, 0.018f], sides: 6, Iron);
            AddTube(stage, end - new Vector3(0, 0.12f, 0), angle, i % 2 == 0 ? Seeds : Peanuts, perches);
        }
    }

    static void AddTube(Stage stage, Vector3 top, float turn, Vector3 food, List<Perch> perches)
    {
        var mesh = stage.Solid;
        var bottom = top - new Vector3(0, TubeLength, 0);
        mesh.Tube(top + new Vector3(0, 0.12f, 0), top, 0.01f, 0.01f, 3, Iron, caps: false);
        mesh.Tube(bottom, top, TubeRadius, TubeRadius, 12, food);
        mesh.Tube(top - new Vector3(0, 0.05f, 0), top + new Vector3(0, 0.08f, 0), TubeRadius * 1.25f, 0.03f, 12, Green);
        mesh.Tube(bottom - new Vector3(0, 0.05f, 0), bottom + new Vector3(0, 0.06f, 0), TubeRadius * 1.15f,
            TubeRadius * 1.15f, 12, Green);
        for (int i = 0; i < 4; i++)
        {
            // Two pegs low, two pegs high, each a quarter turn further.
            var outward = OnCircle(turn + 0.6f + i * MathF.Tau / 4, 1);
            var peg = top - new Vector3(0, i % 2 == 0 ? 0.80f : 0.42f, 0);
            var seat = peg + outward * (TubeRadius + PegLength);
            mesh.Tube(peg, seat + outward * 0.05f, 0.016f, 0.016f, 4, Iron);
            perches.Add(new Perch(seat + new Vector3(0, 0.016f, 0), outward, Facing: -outward));
        }
    }
}
