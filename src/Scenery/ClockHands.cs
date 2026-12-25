using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The two hands of a clock on a tower, and they show the right time: <see cref="Stage.Now"/>. Both creep, as the hands
/// of tower clocks do, so at half past four the hour hand is halfway to the five.
/// </summary>
public static class ClockHands
{
    const double HoursPerTurn = 12;

    static readonly Vector3 Iron = Hex(0x1E1A20);

    /// <param name="dial">The middle of a dial that faces +Z.</param>
    /// <param name="radius">Of the dial, in meters.</param>
    /// <param name="width">Of the minute hand, in meters. From afar it should not be too fine.</param>
    public static void Add(Stage stage, Vector3 dial, float radius, float width)
    {
        AddHand(stage, dial, length: radius * 0.76f, width, () => stage.Now.Hours % 1);
        AddHand(stage, dial, length: radius * 0.51f, width * 1.3f, () => stage.Now.Hours / HoursPerTurn);
    }

    /// <param name="turns">How far around it is: 0 is straight up, 0.25 points at the three.</param>
    static void AddHand(Stage stage, Vector3 dial, float length, float width, Func<double> turns)
    {
        const float behindAxle = 0.12f;     // a little sticks out on the other side
        const float thickness = 0.03f;
        var hand = new MeshBuilder();
        hand.Box(new(0, length / 2 - behindAxle, thickness), new(width, length, thickness), Iron);
        // Clockwise is a negative angle for whoever looks along -Z.
        stage.Props.Add(new Prop(hand, _ => Matrix4x4.CreateRotationZ(-(float)(turns() % 1 * Math.Tau))
            * Matrix4x4.CreateTranslation(dial)));
    }
}
