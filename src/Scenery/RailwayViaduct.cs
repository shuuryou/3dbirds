using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A railway on brick arches, straight across the picture, and now and then a short train on it. For the distance.
/// </summary>
public static class RailwayViaduct
{
    const float ArchWidth = 6.4f;           // meters
    const float PierWidth = 1.5f;
    const float Depth = 7;
    const float Parapet = 1.0f;
    const float TrainSpeed = 13;            // meters per second

    static readonly Vector3 Brick = Hex(0x9C7258);
    static readonly Vector3 Coping = Hex(0xC2B7A2);
    static readonly Vector3 Cream = Hex(0xF0E6CC);
    static readonly Vector3 Green = Hex(0x3E6B4E);
    static readonly Vector3 Glass = Hex(0x55646E);

    /// <param name="height">Of the rails, in meters.</param>
    /// <param name="halfLength">It runs from minus this X to plus this X.</param>
    /// <param name="secondsBetweenTrains">Every other one goes back the other way.</param>
    public static void Add(Stage stage, float z, float height, float halfLength, float secondsBetweenTrains)
    {
        const float step = ArchWidth + PierWidth;
        for (float x = -halfLength; x < halfLength; x += step)
            AddArch(stage, new(x, 0, z), height);
        var middle = new Vector3(0, height + Parapet, z);
        stage.Solid.Box(middle, new(halfLength * 2, 0.28f, 0.5f), Coping);
        stage.Solid.Box(middle - new Vector3(0, Parapet + 0.15f, -0.15f), new(halfLength * 2, 0.30f, 0.5f),
            Coping * 0.9f);
        RunTrains(stage, new(0, height, z - Depth / 2), halfLength + 45, secondsBetweenTrains);
    }

    /// <summary>
    /// A wall with a hole in it. Cut it into narrow upright strips, and each only has to know where the arch is above
    /// it: that is where its lower edge goes.
    /// </summary>
    static void AddArch(Stage stage, Vector3 left, float height)
    {
        const int strips = 10;
        var mesh = stage.Solid;
        float radius = ArchWidth / 2;
        float spring = height - radius - 1.1f;      // where the pier ends and the arch begins
        var brick = Brick.Jitter(stage.Rng, 0.07f);
        var foot = left with { Y = stage.Ground(left.X, left.Z) - 1 };
        var back = new Vector3(0, 0, -Depth);

        mesh.Box(foot + new Vector3(PierWidth / 2, (spring - foot.Y) / 2, -Depth / 2),
            new(PierWidth, spring - foot.Y, Depth), brick);
        mesh.Box(new(left.X + PierWidth / 2, spring, left.Z - Depth / 2), new(PierWidth + 0.35f, 0.35f, Depth + 0.35f),
            Coping);
        AddStrip(left.X, left.X + PierWidth, spring, spring);

        float middle = left.X + PierWidth + radius;
        for (int i = 0; i < strips; i++)
        {
            float from = MathF.PI * (1 - i / (float)strips);
            float to = MathF.PI * (1 - (i + 1f) / strips);
            float fromX = middle + radius * MathF.Cos(from);
            float toX = middle + radius * MathF.Cos(to);
            float fromY = spring + radius * MathF.Sin(from);
            float toY = spring + radius * MathF.Sin(to);
            AddStrip(fromX, toX, fromY, toY);
            // The vault behind it, in the shade.
            var a = new Vector3(fromX, fromY, left.Z);
            var b = new Vector3(toX, toY, left.Z);
            mesh.Quad(a, b, b + back, a + back, brick * 0.75f);
        }

        void AddStrip(float fromX, float toX, float fromY, float toY)
        {
            float top = height + Parapet;
            mesh.Quad(new(fromX, fromY, left.Z), new(toX, toY, left.Z), new(toX, top, left.Z), new(fromX, top, left.Z),
                brick);
        }
    }

    static void RunTrains(Stage stage, Vector3 middle, float reach, float secondsBetween)
    {
        var train = BuildTrain(coaches: 4);
        float start = stage.Between(0.45f, 0.75f) * secondsBetween;
        stage.Props.Add(new Prop(train, time =>
        {
            float sinceFirst = time + start;
            int number = (int)(sinceFirst / secondsBetween);
            int heading = number % 2 == 0 ? 1 : -1;
            // Outside the picture it waits for its turn. Nobody ever sees it stand there.
            float traveled = MathF.Min((sinceFirst - number * secondsBetween) * TrainSpeed, reach * 2);
            float rattle = 0.025f * MathF.Sin(time * 11);
            return Matrix4x4.CreateTranslation(middle + new Vector3(heading * (traveled - reach), rattle, 0));
        }));
    }

    static MeshBuilder BuildTrain(int coaches)
    {
        const float length = 13;
        const float gap = 0.7f;
        const float width = 2.7f;
        var mesh = new MeshBuilder();
        for (int i = 0; i < coaches; i++)
        {
            float x = (i - (coaches - 1) / 2f) * (length + gap);
            mesh.Box(new(x, 1.25f, 0), new(length, 1.5f, width), Green);
            mesh.Box(new(x, 2.55f, 0), new(length, 1.15f, width), Cream);
            mesh.Box(new(x, 3.25f, 0), new(length - 0.3f, 0.30f, width - 0.5f), Hex(0x8C9296));
            for (int window = 0; window < 8; window++)
                mesh.Box(new(x + (window - 3.5f) * 1.5f, 2.55f, 0), new(1.05f, 0.75f, width + 0.06f), Glass);
            mesh.Box(new(x, 0.45f, 0), new(length * 0.8f, 0.4f, width * 0.8f), Hex(0x2A2C2E));
        }
        return mesh;
    }
}
