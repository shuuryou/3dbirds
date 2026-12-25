using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Castle;

/// <summary>Where the knights went in the end. Not one of the stones is straight any more.</summary>
static class Graveyard
{
    /// <summary>The grave that is not quite closed, as (x, z).</summary>
    public static readonly Vector2 OpenGrave = new(0.6f, 6.4f);

    /// <summary>The lid of that grave, a good place to sit and think.</summary>
    public static readonly Vector3 EdgeOfLid = new(1.9f, 0.42f, 6.6f);

    /// <summary>The tall stone on which the owl has its post.</summary>
    static readonly Vector2 OwlSpot = new(5.2f, 4.7f);
    const float OwlStone = 2.1f;            // meters

    static readonly (float X, float Z, GraveKind Kind, float Height, float Yaw, float LeanX, float LeanY)[] LeftSide =
    [
        (-13.0f, 6.0f, GraveKind.RoundTop, 1.25f, 14, 5, 6), (-10.4f, 4.0f, GraveKind.RingCross, 2.1f, 10, -6, 2),
        (-9.4f, 9.6f, GraveKind.Pointed, 1.15f, 20, 11, -4), (-7.2f, 6.6f, GraveKind.RoundTop, 1.05f, -8, -7, 9),
        (-5.6f, 2.6f, GraveKind.Cross, 1.6f, 6, 9, 3), (-3.4f, 9.8f, GraveKind.RoundTop, 0.95f, -12, 6, 12),
    ];

    static readonly (float X, float Z, GraveKind Kind, float Height, float Yaw, float LeanX, float LeanY)[] RightSide =
    [
        (8.0f, 5.4f, GraveKind.RoundTop, 1.2f, -10, -8, 5), (9.4f, 10.0f, GraveKind.Cross, 1.35f, -16, 7, -3),
        (10.6f, 4.0f, GraveKind.Pointed, 1.3f, 5, 5, 8), (12.8f, 7.6f, GraveKind.RingCross, 1.9f, -18, -5, 4),
        (15.0f, 3.2f, GraveKind.Obelisk, 2.3f, 20, 4, 3), (5.2f, 10.4f, GraveKind.RoundTop, 0.85f, 9, -13, 6),
    ];

    /// <summary>All that stands upright here, as (x, z).</summary>
    public static IReadOnlyList<Vector2> Stones =>
        [OwlSpot, .. LeftSide.Concat(RightSide).Select(stone => new Vector2(stone.X, stone.Z))];

    /// <summary>Nothing grows through stone: moves a place on the open grave or its lid into the grass beside it.
    /// </summary>
    public static Vector3 BesideOpenGrave(Vector3 spot)
    {
        const float bare = 2.9f;                // meters around the middle of grave and lid
        var middle = new Vector3(OpenGrave.X + 0.6f, spot.Y, OpenGrave.Y);
        var away = spot - middle;
        float distance = away.Length();
        if (distance is 0 or >= bare) return spot;
        return middle + away / distance * (bare + distance * 0.25f);
    }

    public static Vector3 OwlPost(Stage stage) => stage.OnGround(OwlSpot.X, OwlSpot.Y) + new Vector3(0, OwlStone, 0);

    public static void Add(Stage stage)
    {
        AddOpenGrave(stage);
        PlaceStones(stage);
        LightCandle(stage, stage.OnGround(-5.0f, 9.0f), Hex(0xE8552A));
        // Somebody still comes here and lights one for the open grave.
        LightCandle(stage, stage.OnGround(0.5f, 8.7f), Hex(0xF2A22E));
        AddRailings(stage, new(-14.5f, 11.6f), new(-7.4f, 13.2f), stage.SideA);
        AddRailings(stage, new(9.0f, 13.4f), new(15.5f, 11.8f), stage.SideB);
    }

    /// <summary>Wrought iron with spikes. Whoever put it up wanted to keep somebody out, or in.</summary>
    static void AddRailings(Stage stage, Vector2 from, Vector2 to, List<Perch> perches)
    {
        const float gap = 0.30f;
        var iron = Hex(0x2C323E);
        var mesh = stage.Solid;
        int bars = (int)(Vector2.Distance(from, to) / gap);
        // It sinks and leans a little more here, a little less there.
        Vector3 At(float share, float up)
        {
            var spot = Vector2.Lerp(from, to, share);
            float lean = 0.30f * (Noise(share * 3 + from.X, 4) - 0.5f);
            float sunk = 0.25f * Noise(share * 4 + from.X, 8);
            return stage.OnGround(spot.X, spot.Y) + new Vector3(0, up - sunk, lean * up);
        }

        for (int i = 0; i <= bars; i++)
        {
            float share = i / (float)bars;
            if (i % 11 == 7) continue;              // a few are missing
            bool isPost = i % 8 == 0;
            float height = isPost ? 1.35f : 1.12f;
            float radius = isPost ? 0.045f : 0.022f;
            mesh.Tube(At(share, -0.1f), At(share, height), radius, radius, isPost ? 6 : 4, iron, caps: false);
            mesh.Tube(At(share, height), At(share, height + 0.17f), radius * 2.1f, 0, 4, iron);
            if (isPost) perches.Add(new Perch(At(share, height + 0.15f), Vector3.UnitY));
        }
        foreach (float up in new[] { 0.28f, 0.95f })
        {
            for (int i = 0; i < 8; i++)
                mesh.Tube(At(i / 8f, up), At((i + 1) / 8f, up), 0.022f, 0.022f, 4, iron, caps: false);
        }
    }

    static void PlaceStones(Stage stage)
    {
        foreach (var (x, z, kind, height, yaw, leanX, leanY) in LeftSide)
            Gravestone.Add(stage, stage.OnGround(x, z), kind, height, yaw, new(leanX, leanY), stage.SideA);
        foreach (var (x, z, kind, height, yaw, leanX, leanY) in RightSide)
            Gravestone.Add(stage, stage.OnGround(x, z), kind, height, yaw, new(leanX, leanY), stage.SideB);

        // This one belongs to the owl, so it is on neither list.
        AddOwlStone(stage);
    }

    /// <summary>A thick old post with a flat top, somewhat eaten by the weather.</summary>
    static void AddOwlStone(Stage stage)
    {
        var foot = stage.OnGround(OwlSpot.X, OwlSpot.Y);
        var mesh = stage.Solid;
        var stone = Hex(0x868C98);
        mesh.At(foot, yawDegrees: 12, scale: 1, () =>
        {
            mesh.Box(new(0, 0.10f, 0), new(1.05f, 0.5f, 0.85f), stone * 0.92f);
            mesh.Box(new(0, 0.95f, 0), new(0.62f, 1.6f, 0.46f), stone);
            mesh.Box(new(0, OwlStone - 0.28f, 0), new(0.80f, 0.14f, 0.62f), stone * 1.06f);
            mesh.Box(new(0, OwlStone - 0.105f, 0), new(0.70f, 0.21f, 0.52f), stone);
        });
        stage.Obstacles.Add(new Obstacle(foot + new Vector3(0, 1.4f, 0), new(0.7f, 1.8f, 0.6f)));
    }

    /// <summary>A stone frame in the grass and a heavy lid, which somebody has pushed aside. From within, probably.
    /// </summary>
    static void AddOpenGrave(Stage stage)
    {
        var at = stage.OnGround(OpenGrave.X, OpenGrave.Y);
        var mesh = stage.Solid;
        var stone = Hex(0x868C98);
        mesh.At(at, yawDegrees: -8, scale: 1, () =>
        {
            mesh.Box(new(0, 0.04f, 0), new(1.5f, 0.10f, 2.3f), Hex(0x07090D));
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Box(new(side * 0.88f, 0.12f, 0), new(0.26f, 0.44f, 2.8f), stone);
                mesh.Box(new(0, 0.12f, side * 1.27f), new(1.6f, 0.44f, 0.26f), stone * 0.95f);
            }
        });
        var aside = Matrix4x4.CreateRotationZ(-0.17f) * Matrix4x4.CreateRotationY(0.30f)
            * Matrix4x4.CreateTranslation(at + new Vector3(1.25f, 0.30f, 0.1f));
        mesh.At(aside, () => mesh.Box(Vector3.Zero, new(1.7f, 0.2f, 2.6f), stone * 1.05f));
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0.5f, 0.2f, 0), new(1.8f, 0.7f, 1.8f)));
    }

    /// <summary>A colored glass with a flame in it. Two of them are the only warm things up here.</summary>
    static void LightCandle(Stage stage, Vector3 at, Vector3 glass)
    {
        var mesh = stage.Solid;
        mesh.Tube(at, at + new Vector3(0, 0.08f, 0), 0.17f, 0.17f, 8, Hex(0x3A3430));
        mesh.Glow = 1.5f;
        mesh.Tube(at + new Vector3(0, 0.08f, 0), at + new Vector3(0, 0.40f, 0), 0.13f, 0.15f, 8, glass);
        mesh.Glow = 0;
        mesh.Tube(at + new Vector3(0, 0.40f, 0), at + new Vector3(0, 0.48f, 0), 0.16f, 0.10f, 8, Hex(0x3A3430));
        stage.Lamps.Add(new Lamp(at + new Vector3(0, 0.6f, 0.2f), Hex(0xFF8A3C), Power: 5, Reach: 6, Halo: 0.9f,
            Flicker: 0.25f));
    }
}
