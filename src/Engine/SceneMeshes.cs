using System.Numerics;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>
/// Owns scene GPU resources. Defer upload until first draw on the thread that owns the OpenGL context.
/// </summary>
public sealed class SceneMeshes : IDisposable
{
    // The space in which snow and leaves fall, in meters.
    static readonly Vector3 FlakeBoxCorner = new(-32, -1.5f, -28);
    static readonly Vector3 FlakeBoxSize = new(64, 24, 58);

    const float RainOpacity = 0.30f;
    const int PuffsPerChimney = 16;
    const float PuffsLivePerSecond = 0.055f;        // share of its life a puff lives each second: about 18 seconds

    readonly Stage _stage;
    readonly SceneryMeshes _solid;
    readonly SceneryMeshes _backdrop;
    readonly SceneryMeshes _skyline;
    readonly List<(Mesh Mesh, Prop Prop)> _props = [];
    readonly List<(Mesh Mesh, Movable Movable)> _movables = [];
    readonly Mesh? _water;
    readonly Mesh? _surf;
    readonly Mesh? _flakes;
    readonly PrintMesh? _prints;
    readonly MistBank[] _mistFromFarToNear;

    readonly Dictionary<MeshBuilder, Mesh> _parts = new(ReferenceEqualityComparer.Instance);

    // Instances can share one source mesh. Upload and unload each distinct part only once.
    Mesh UploadPart(MeshBuilder source)
    {
        if (_parts.TryGetValue(source, out var mesh)) return mesh;
        mesh = source.MoveToCard();
        _parts.Add(source, mesh);
        return mesh;
    }

    internal SceneMeshes(Stage stage, SceneryBatch solid, SceneryBatch backdrop, SceneryBatch skyline)
    {
        _stage = stage;
        _solid = solid.Upload();
        _backdrop = backdrop.Upload();
        _skyline = skyline.Upload();
        foreach (var prop in stage.Props)
            _props.Add((UploadPart(prop.Mesh), prop));
        foreach (var movable in stage.Movables)
            _movables.Add((UploadPart(movable.Mesh), movable));
        if (stage.Water is { } water) _water = UploadWater(water);
        if (stage.Surf.VertexCount > 0) _surf = stage.Surf.MoveToCard();
        if (stage.Flakes is { } flakes) _flakes = UploadFlakes(flakes);
        if (stage.Footprints is { } prints) _prints = new PrintMesh(stage, prints);
        // What is see-through has to be drawn from far to near. The camera only sways a little, so sorting once will
        // do.
        _mistFromFarToNear =
            [.. stage.MistBanks.OrderByDescending(bank => Vector3.Distance(bank.Position, stage.View.Eye))];
    }

    /// <param name="time">Seconds since the scene started.</param>
    public void DrawSolid(Renderer renderer, float time)
    {
        _solid.Draw(renderer);
        DrawProps(renderer, time, areHalos: false);
        foreach (var (mesh, movable) in _movables)
            renderer.Draw(mesh, movable.Place, tint: movable.Tint);
        if (!renderer.IsDrawingShadows)
            _backdrop.Draw(renderer);
        if (!renderer.IsDrawingShadows || _stage.DayCycle is not { IsSunUp: false })
            _skyline.Draw(renderer);
    }

    void DrawProps(Renderer renderer, float time, bool areHalos)
    {
        foreach (var (mesh, prop) in _props)
        {
            if (prop.Kind == SurfaceKind.Halo != areHalos) continue;
            renderer.Draw(mesh, prop.Pose(time), prop.Kind, prop.Tint?.Invoke(time));
        }
    }

    public void DrawTransparent(Renderer renderer, float time)
    {
        _prints?.Draw(renderer);
        if (_water is { } water && _stage.Water is { } waterStyle)
            renderer.DrawWater(water, waterStyle);
        if (_surf is { } surf) renderer.Draw(surf, Matrix4x4.Identity, SurfaceKind.Surf);
        foreach (var bank in _mistFromFarToNear)
            DrawMist(renderer, bank, time);
        foreach (var source in _stage.Smoke)
            DrawSmoke(renderer, source, time);
        DrawProps(renderer, time, areHalos: true);
        foreach (var lamp in _stage.Lamps.Where(lamp => lamp.Halo > 0 && lamp.Switch is not { Level: 0 }))
        {
            float opacity = 0.5f * (lamp.Switch?.Level ?? 1);
            renderer.DrawBall(Matrix4x4.CreateScale(lamp.Halo) * Matrix4x4.CreateTranslation(lamp.Position),
                new Vector4(lamp.Color, opacity), SurfaceKind.Halo);
        }
        if (_flakes is { } flakes && _stage.Flakes is { } flakeStyle)
            renderer.DrawFlakes(flakes, FlakeBoxCorner, FlakeBoxSize, flakeStyle.Fall,
                opacity: flakeStyle.Streak > 0 ? RainOpacity : 1);
    }

    /// <summary>One ball of smoke, squeezed flat. It wanders so slowly that one only notices after a while.</summary>
    static void DrawMist(Renderer renderer, MistBank bank, float time)
    {
        var drift = new Vector3(MathF.Sin(time * 0.05f + bank.Position.Z), 0, 0) * bank.Size.X * 0.25f;
        renderer.DrawBall(Matrix4x4.CreateScale(bank.Size) * Matrix4x4.CreateTranslation(bank.Position + drift),
            new Vector4(bank.Color, bank.Opacity), SurfaceKind.Smoke);
    }

    /// <summary>
    /// A row of soft balls that rise, grow and fade. Nothing is stored per puff: the time alone decides where each
    /// one is, and a puff that has faded away starts again at the chimney.
    /// </summary>
    static void DrawSmoke(Renderer renderer, SmokeSource source, float time)
    {
        for (int i = 0; i < PuffsPerChimney; i++)
        {
            float age = (time * PuffsLivePerSecond + i / (float)PuffsPerChimney) % 1;       // 0 new, 1 gone
            float swirl = i * 1.7f;                                                         // different per puff
            var rise = new Vector3(
                MathF.Sin(swirl + time * 0.3f) * age * 0.5f,
                age * 5.5f * (1 - 0.25f * age),
                MathF.Cos(swirl * 2) * age * 0.4f);
            var position = source.Position + source.Drift * (age * age * 7) + rise;
            float radius = source.Size * (0.24f + age * 1.25f);
            float opacity = 0.75f * (1 - age) * (1 - age) * MathF.Min(1, age * 12);
            renderer.DrawBall(Matrix4x4.CreateScale(radius) * Matrix4x4.CreateTranslation(position),
                new Vector4(0.80f, 0.81f, 0.85f, opacity), SurfaceKind.Smoke);
        }
    }

    /// <summary>Two huge triangles. The waves are not in the shape at all; the shader fakes them with light.</summary>
    static Mesh UploadWater(Water water)
    {
        var (back, front) = water.Area ?? (new Vector2(-600, -700), new Vector2(600, 40));
        var frontLeft = new Vector3(back.X, water.Level, front.Y);
        var frontRight = new Vector3(front.X, water.Level, front.Y);
        var backRight = new Vector3(front.X, water.Level, back.Y);
        var backLeft = new Vector3(back.X, water.Level, back.Y);

        var builder = new MeshBuilder();
        foreach (var corner in new[] { frontLeft, frontRight, backRight, frontLeft, backRight, backLeft })
            builder.Raw(corner, Vector3.UnitY, water.Color, default);
        return builder.Upload();
    }

    /// <summary>
    /// All flakes in one mesh. The position slot holds three random numbers per flake, from which the shader works
    /// out where it is; the normal slot holds the offset of each corner from the middle of the flake.
    /// </summary>
    static Mesh UploadFlakes(Flakes flakes)
    {
        var builder = new MeshBuilder { Switch = flakes.Switch };
        var rng = new Random(5);
        if (flakes.Streak > 0)
        {
            AddRain(builder, flakes, rng);
            return builder.Upload();
        }
        for (int i = 0; i < flakes.Count; i++)
        {
            var randoms = new Vector3(rng.NextSingle(), rng.NextSingle(), rng.NextSingle());
            float radius = flakes.Size * (0.6f + 0.8f * rng.NextSingle());
            var color = flakes.Leaf ? flakes.Color.Jitter(rng, 0.25f) : flakes.Color;

            int sides = flakes.Leaf ? 4 : 6;
            for (int side = 0; side < sides; side++)
            {
                float angle = side * MathF.Tau / sides;
                float nextAngle = (side + 1) * MathF.Tau / sides;
                builder.Raw(randoms, Vector3.Zero, color, new Vector2(0, flakes.Glow));
                builder.Raw(randoms, FlakeCorner(angle, flakes.Leaf) * radius, color, new Vector2(0, flakes.Glow));
                builder.Raw(randoms, FlakeCorner(nextAngle, flakes.Leaf) * radius, color, new Vector2(0, flakes.Glow));
            }
        }
        return builder.Upload();
    }

    /// <summary>
    /// A drop is a narrow strip along the direction in which it falls. The extra slot tells the shader that this one
    /// must not tumble.
    /// </summary>
    static void AddRain(MeshBuilder builder, Flakes rain, Random rng)
    {
        var isStreak = new Vector2(1, 0);
        for (int i = 0; i < rain.Count; i++)
        {
            var randoms = new Vector3(rng.NextSingle(), rng.NextSingle(), rng.NextSingle());
            float length = rain.Streak * (0.6f + 0.8f * rng.NextSingle());
            Vector3[] corners = [new(-rain.Size, 0, 0), new(rain.Size, 0, 0), new(0, length, 0)];
            foreach (var corner in corners)
                builder.Raw(randoms, corner, rain.Color, isStreak);
        }
    }

    /// <summary>A snowflake is flat and round; a leaf is narrow and slightly folded.</summary>
    static Vector3 FlakeCorner(float angle, bool isLeaf)
    {
        float x = MathF.Cos(angle);
        float y = MathF.Sin(angle);
        return isLeaf ? new Vector3(x, y * 0.55f, x * 0.4f) : new Vector3(x, y, 0);
    }

    public void Dispose()
    {
        _solid.Dispose();
        _backdrop.Dispose();
        _skyline.Dispose();
        foreach (var mesh in _parts.Values) Raylib.UnloadMesh(mesh);
        if (_water is { } water) Raylib.UnloadMesh(water);
        if (_surf is { } surf) Raylib.UnloadMesh(surf);
        if (_flakes is { } flakes) Raylib.UnloadMesh(flakes);
        _prints?.Dispose();
    }
}
