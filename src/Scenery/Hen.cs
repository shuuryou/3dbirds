using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A hen that pecks, looks up, and pecks again, whatever else may be going on. She is not one of the flock but a
/// puppet of three stiff parts: legs that stay where they are, a body that tips forward on the hips, and a neck that
/// reaches down from the breast. The joints lie deep inside the feathers, so nobody sees that they are joints.
/// </summary>
public static class Hen
{
    static readonly Vector3 Red = Hex(0xC2352B);
    static readonly Vector3 Yellow = Hex(0xD9A441);

    // The two joints, in meters, when she stands up straight.
    static readonly Vector3 Hips = new(0, 0.20f, 0);
    static readonly Vector3 Breast = new(0, 0.31f, 0.12f);

    // Radians. Together they bring the bill just down to the ground.
    const float BodyTips = 0.66f;
    const float NeckReaches = 1.02f;
    const float PeckDepth = 0.17f;

    /// <param name="yaw">Degrees; 0 faces the viewer.</param>
    /// <param name="scale">1 is half a meter tall.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, float scale, Vector3 feathers, Vector3 tail)
    {
        stage.Solid.At(at, yaw, scale, () => AddLegs(stage.Solid));

        var body = new MeshBuilder();
        AddBody(body, feathers, tail);
        var neck = new MeshBuilder();
        AddNeck(neck, feathers);
        AddHeadDress(neck);

        var place = Matrix4x4.CreateScale(scale)
            * Matrix4x4.CreateRotationY(yaw * MathF.PI / 180)
            * Matrix4x4.CreateTranslation(at);
        float ownTime = stage.Between(0, 40);

        Matrix4x4 PoseBody(float time) => TurnAround(Hips, BodyTips * Appetite(time + ownTime)) * place;
        // The neck is fixed to the body: first its own turn, and then whatever the body does.
        Matrix4x4 PoseNeck(float time) => TurnAround(Breast, NeckAngle(time + ownTime)) * PoseBody(time);
        stage.Props.Add(new Prop(body, PoseBody));
        stage.Props.Add(new Prop(neck, PoseNeck));
    }

    /// <summary>
    /// A rotation matrix always turns around the origin. To turn around a joint, move the joint to the origin, turn,
    /// and move it back.
    /// </summary>
    static Matrix4x4 TurnAround(Vector3 joint, float forward) =>
        Matrix4x4.CreateTranslation(-joint) * Matrix4x4.CreateRotationX(forward) * Matrix4x4.CreateTranslation(joint);

    /// <summary>
    /// 0 looks around, 1 eats. The lengths of the two waves do not fit into each other, so it takes minutes before
    /// anything repeats.
    /// </summary>
    static float Appetite(float time) =>
        SmoothStep(-0.1f, 0.3f, MathF.Sin(time * 0.83f) + 0.5f * MathF.Sin(time * 0.31f));

    /// <summary>Radians. While she eats, a quick wave does the pecking.</summary>
    static float NeckAngle(float time) =>
        Appetite(time) * (NeckReaches - PeckDepth + PeckDepth * MathF.Sin(time * 11));

    /// <summary>One curve from the tip of the tail over the back to the round breast.</summary>
    static void AddBody(MeshBuilder mesh, Vector3 feathers, Vector3 tail)
    {
        mesh.AddLoft(
            [new(0, 0.53f, -0.30f), new(0, 0.40f, -0.20f), new(0, 0.29f, -0.06f), new(0, 0.28f, 0.06f),
                new(0, 0.30f, 0.14f), new(0, 0.32f, 0.195f)],
            [new(0.008f, 0.03f), new(0.05f, 0.095f), new(0.125f, 0.125f), new(0.122f, 0.130f),
                new(0.095f, 0.105f), new(0.030f, 0.035f)],
            sides: 12, Vector3.UnitX,
            (along, up) => along < 0.17f ? tail : feathers * (0.9f + 0.1f * up));
        foreach (int side in new[] { -1, 1 })
        {
            mesh.Ball(new(side * 0.105f, 0.31f, -0.02f), new(0.035f, 0.075f, 0.13f), detail: 1, feathers * 0.88f);
            mesh.Ball(new(side * 0.05f, 0.185f, 0), new(0.036f, 0.055f, 0.042f), detail: 1, feathers * 0.88f);
        }
    }

    /// <summary>
    /// Wide at the bottom, where its feathers spread over the breast. They still do when she bends down.
    /// </summary>
    static void AddNeck(MeshBuilder mesh, Vector3 feathers) =>
        mesh.AddLoft(
            [Breast - new Vector3(0, 0.03f, 0.03f), Breast + new Vector3(0, 0.05f, 0.03f), new(0, 0.44f, 0.17f),
                new(0, 0.51f, 0.17f), new(0, 0.56f, 0.20f)],
            [new(0.060f, 0.065f), new(0.072f, 0.074f), new(0.053f, 0.056f), new(0.042f, 0.045f), new(0.012f, 0.02f)],
            sides: 12, Vector3.UnitX,
            (_, _) => feathers * 0.96f);

    static void AddHeadDress(MeshBuilder mesh)
    {
        for (int i = 0; i < 3; i++)
            mesh.Ball(new(0, 0.575f - i * 0.008f, 0.215f - i * 0.028f), new(0.009f, 0.026f, 0.017f), detail: 1, Red);
        mesh.Ball(new(0, 0.475f, 0.225f), new(0.014f, 0.028f, 0.012f), detail: 1, Red);
        mesh.Tube(new(0, 0.525f, 0.21f), new(0, 0.515f, 0.27f), 0.018f, 0, 5, Yellow);
        foreach (int side in new[] { -1, 1 })
            mesh.Ball(new(side * 0.036f, 0.535f, 0.20f), new(0.007f, 0.009f, 0.009f), detail: 1, Hex(0x161312));
    }

    static void AddLegs(MeshBuilder mesh)
    {
        foreach (int side in new[] { -1, 1 })
        {
            var foot = new Vector3(side * 0.05f, 0.006f, 0.02f);
            mesh.Tube(foot, new(side * 0.05f, Hips.Y, Hips.Z), 0.010f, 0.013f, 5, Yellow);
            foreach (float turn in new[] { -0.5f, 0, 0.5f })
            {
                var toe = new Vector3(MathF.Sin(turn), 0, MathF.Cos(turn)) * 0.07f;
                mesh.Tube(foot, foot + toe, 0.008f, 0.004f, 4, Yellow);
            }
        }
    }
}
