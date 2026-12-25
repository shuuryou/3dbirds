using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The cactus that everybody draws. It is a water tank with folds: after rain the folds open like an accordion. The
/// first arm comes when it is about seventy years old, so whoever has several is older than the road.
/// </summary>
public static class Saguaro
{
    const int Ribs = 11;
    const int StepsPerPoint = 5;
    const float RibDepth = 0.17f;           // share of the radius

    static readonly Vector3 Green = Hex(0x5F8A58);
    static readonly Vector3 DeepInTheFold = Hex(0x2C4A38);

    /// <summary>
    /// An arm leaves the trunk at a share of its height, reaches out sideways (as a share of the height, below zero is
    /// left) and then grows up by another share.
    /// </summary>
    public readonly record struct Arm(float From, float Reach, float Rise, float Toward = 0);

    /// <param name="yaw">Degrees; turns the arms about the trunk.</param>
    public static void Add(Stage stage, Vector3 at, float height, float yaw, Arm[] arms, List<Perch>? perches)
    {
        float radius = 0.24f + height * 0.032f;
        stage.Solid.At(at, yaw, scale: 1, () =>
        {
            Vector3[] trunk = [new(0, -0.2f, 0), new(0, height * 0.35f, 0), new(0, height * 0.7f, 0),
                new(0, height * 0.94f, 0), new(0, height, 0)];
            AddColumn(stage.Solid, trunk, [radius * 0.86f, radius, radius * 1.02f, radius * 0.82f, 0.05f]);
            perches?.Add(new Perch(stage.Solid.ToWorld(new(0, height + 0.01f, 0)), Vector3.UnitY));
            foreach (var arm in arms)
                AddArm(stage.Solid, arm, height, radius * 0.72f, perches);
        });
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, height / 2, 0), new(0.9f, height * 0.55f, 0.9f)));
    }

    static void AddArm(MeshBuilder mesh, Arm arm, float height, float radius, List<Perch>? perches)
    {
        const float elbow = 0.68f;          // radius of the bend, as a share of the way out
        var outward = new Vector3(arm.Reach, 0, arm.Toward) * height;
        var up = new Vector3(0, outward.Length(), 0);
        var foot = new Vector3(0, (arm.From - 0.03f) * height, 0);
        var top = outward + new Vector3(0, (arm.From + arm.Rise) * height, 0);

        // A quarter of a circle. A bend that is tighter than the arm is thick would fold the skin on the inside.
        Vector3 Elbow(float angle) => foot + outward * (1 - elbow + elbow * MathF.Sin(angle))
            + up * (elbow * (1 - MathF.Cos(angle)));

        var tip = top - new Vector3(0, radius * 0.4f, 0);
        var bent = Elbow(MathF.PI / 2);
        Vector3[] path =
            [foot, Elbow(0), Elbow(MathF.PI / 4), bent, Vector3.Lerp(bent, tip, 0.5f), tip, top];
        AddColumn(mesh, path,
            [radius * 0.8f, radius * 0.86f, radius * 0.95f, radius, radius, radius * 0.72f, 0.04f]);
        perches?.Add(new Perch(mesh.ToWorld(top + new Vector3(0, 0.01f, 0)), Vector3.UnitY));
    }

    /// <summary>
    /// A tube whose cross-section is a star: every second corner lies in a fold. In this soft light the folds would
    /// hardly show by shading alone, so they are painted darker as well.
    /// </summary>
    static void AddColumn(MeshBuilder mesh, Vector3[] path, float[] radii)
    {
        const int sides = Ribs * 2;
        int rings = (path.Length - 1) * StepsPerPoint;

        Vector3 PointAt(int ring, int side)
        {
            float place = ring / (float)StepsPerPoint;
            var along = Mathematics.PointOnCurve(path, place + 0.1f) - Mathematics.PointOnCurve(path, place - 0.1f);
            var across = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitZ));
            var around = Vector3.Normalize(Vector3.Cross(across, along));
            float angle = side * MathF.Tau / sides;
            float radius = Mathematics.Sample(radii, ring / (float)rings) * (side % 2 == 0 ? 1 : 1 - RibDepth);
            return Mathematics.PointOnCurve(path, place)
                + (across * MathF.Cos(angle) + around * MathF.Sin(angle)) * radius;
        }

        for (int ring = 0; ring < rings; ring++)
        {
            for (int side = 0; side < sides; side++)
            {
                var here = side % 2 == 0 ? Green : DeepInTheFold;
                var next = side % 2 == 0 ? DeepInTheFold : Green;
                var a = PointAt(ring, side);
                var b = PointAt(ring, side + 1);
                var c = PointAt(ring + 1, side + 1);
                var d = PointAt(ring + 1, side);
                mesh.Tri(a, b, c, here, next, next);
                mesh.Tri(a, c, d, here, next, here);
            }
        }
    }
}
