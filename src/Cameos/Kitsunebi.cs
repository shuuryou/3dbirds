using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// What a fox does with its tail on a winter night in Japan. The word means fox fire, just as in Finnish (see
/// <see cref="FoxFire"/>), but these do not hang in the sky: they are small flames that float above the snow without
/// burning anything. And when many of them are seen far away, walking in a row where there is no road, then
/// everybody knows what that is. The foxes are having a wedding. One does not go and look.
/// </summary>
sealed class Kitsunebi(Stage stage, Random rng) : ITailMagic
{
    const int Dropped = 9;                  // flames that the fox leaves along its path
    const float DropEvery = 1.7f;           // meters
    const int Guests = 13;                  // lanterns at the wedding
    const float GuestsEvery = 0.45f;        // seconds from one appearing to the next
    const float WalkingSpeed = 0.55f;       // meters per second
    const float BetweenGuests = 1.3f;       // meters
    const float FirstIsAhead = 18;          // meters along the way when we first see them
    const float SecondsToKindle = 1.3f;
    const float SecondsToGoOut = 0.8f;
    const float LampPower = 9;

    static readonly Vector3 Outside = Hex(0xFF8A2C);
    static readonly Vector3 Inside = Hex(0xFFE29A);

    /// <summary>Over the open field between the house and the woods, as (x, z).</summary>
    static readonly Vector2 WeddingFrom = new(6, -8);
    static readonly Vector2 WeddingTo = new(-8, -36);

    /// <param name="Size">Half its width in meters.</param>
    /// <param name="Kindled">When it was lit, in seconds; infinity for one that is still to come.</param>
    /// <param name="GoesOut">When it ends.</param>
    readonly record struct Flame(Vector3 Position, float Size, float Kindled, float GoesOut);

    readonly Flame[] _flames = [.. Enumerable.Repeat(
        new Flame(default, 0, float.PositiveInfinity, float.PositiveInfinity), Dropped + Guests)];
    readonly SnowSpray _sparks = new(count: 160, Hex(0xFFB45A), glow: 1.6f, gravity: -0.5f);
    readonly FlexibleMesh _mesh = new();
    float _time;
    int _dropped;
    Vector3 _lastDrop;
    float? _weddingBegan;

    /// <summary>First the flames nearby, then what is going on over there.</summary>
    public Vector3 Wonder => _weddingBegan == null ? _lastDrop : stage.OnGround(-2, -24) + new Vector3(0, 1, 0);

    public void Begin(Vector3 place)
    {
        _lastDrop = place;
        // Two lamps have to do for all nine, one for each half of the path.
        foreach (int half in new[] { 0, 1 })
        {
            var spot = stage.OnGround(half == 0 ? -6 : 6, place.Z) + new Vector3(0, 1.0f, 0);
            stage.Lamps.Add(new Lamp(spot, Outside, LampPower, Reach: 12, Dimmer: _ => ShareLitNear(spot.X)));
        }
    }

    public void Follow(Vector3 fox)
    {
        if (_dropped >= Dropped || Vector3.Distance(fox, _lastDrop) < DropEvery) return;
        _lastDrop = fox;
        var spot = stage.OnGround(fox.X, fox.Z - 0.4f + 0.8f * rng.NextSingle());
        spot.Y += 0.55f + 0.6f * rng.NextSingle();
        _flames[_dropped++] = new Flame(spot, 0.12f + 0.03f * rng.NextSingle(), _time, float.PositiveInfinity);
    }

    /// <summary>The fox is gone, and it is not going home.</summary>
    public void SpreadOut(float direction)
    {
        if (_weddingBegan != null) return;
        _weddingBegan = _time;
        for (int i = 0; i < Guests; i++)
        {
            float size = i == 0 ? 0.30f : 0.22f;            // the first one lights the way for the bride
            _flames[Dropped + i] = new Flame(default, size, _time + i * GuestsEvery, float.PositiveInfinity);
        }
    }

    /// <summary>One after the other, in the order in which they came.</summary>
    public void End()
    {
        for (int i = 0; i < _flames.Length; i++)
        {
            int inItsRow = i < Dropped ? i : i - Dropped;
            _flames[i] = _flames[i] with { GoesOut = _time + 0.5f + inItsRow * 0.33f };
        }
    }

    public void ThrowSpark(Vector3 from, Vector3 velocity)
    {
        if (rng.NextSingle() > 0.5f) return;
        _sparks.Throw(from, velocity * 0.8f, 0.018f + 0.022f * rng.NextSingle(), life: 0.9f + 0.8f * rng.NextSingle());
    }

    public void Update(float dt)
    {
        _time += dt;
        _sparks.Update(dt);
        if (_weddingBegan is { } began)
        {
            for (int i = 0; i < Guests; i++)
                _flames[Dropped + i] = _flames[Dropped + i] with { Position = PlaceInProcession(i, _time - began) };
        }
        _mesh.Reshape(Build);
    }

    /// <summary>They walk in single file. Each one goes up and down a little, as a lantern does in a hand.</summary>
    Vector3 PlaceInProcession(int guest, float seconds)
    {
        float walked = FirstIsAhead + seconds * WalkingSpeed - guest * BetweenGuests;
        var along = Vector2.Normalize(WeddingTo - WeddingFrom);
        var place = WeddingFrom + along * walked;
        place.Y += 1.2f * MathF.Sin(walked * 0.35f);
        return stage.OnGround(place.X, place.Y) + new Vector3(0, 1.15f + 0.05f * MathF.Sin(_time * 5 + guest), 0);
    }

    /// <summary>How large a flame is now, compared with a grown one.</summary>
    float Strength(Flame flame)
    {
        float grows = SmoothStep(0, SecondsToKindle, _time - flame.Kindled);
        float shrinks = SmoothStep(SecondsToGoOut, 0, _time - flame.GoesOut);
        return grows * shrinks;
    }

    float ShareLitNear(float x)
    {
        float sum = 0;
        for (int i = 0; i < Dropped; i++)
        {
            if (MathF.Abs(_flames[i].Position.X - x) < 5) sum += Strength(_flames[i]);
        }
        return MathF.Min(sum / 4, 1) * (0.92f + 0.08f * MathF.Sin(_time * 11));
    }

    /// <summary>Where it floats at this moment. The tip leans the way the flame comes from.</summary>
    Vector3 Floating(Flame flame, int number) => flame.Position + new Vector3(
        0.12f * MathF.Sin(_time * 0.9f + number),
        0.10f * MathF.Sin(_time * 1.3f + number * 2),
        0);

    void Build(MeshBuilder mesh)
    {
        for (int i = 0; i < _flames.Length; i++)
        {
            var middle = Floating(_flames[i], i);
            float size = MathF.Max(_flames[i].Size * Strength(_flames[i]), 0.0001f);
            float flicker = MathF.Sin(_time * 9 + i * 1.7f) + 0.5f * MathF.Sin(_time * 15.1f + i);
            var tip = middle + new Vector3(0.25f * flicker, 2.5f + 0.25f * flicker, 0) * size;
            mesh.Glow = 1.5f;
            mesh.Ball(middle, new Vector3(1, 1.1f, 1) * size, detail: 1, Outside);
            mesh.Tube(middle + new Vector3(0, 0.45f * size, 0), tip, 0.88f * size, 0.02f * size, 7, Outside);
            // In front of the rest, because nothing here is see-through.
            mesh.Glow = 2.6f;
            mesh.Ball(middle + new Vector3(0, -0.05f, 0.62f) * size, new Vector3(0.6f, 0.75f, 0.55f) * size, detail: 1,
                Inside);
        }
    }

    /// <summary>Light throws no shadow.</summary>
    public void Draw(Renderer renderer)
    {
        if (renderer.IsDrawingShadows) return;
        _mesh.Draw(renderer, Matrix4x4.Identity);
        _sparks.Draw(renderer);
    }

    public void DrawTransparent(Renderer renderer)
    {
        for (int i = 0; i < _flames.Length; i++)
        {
            float strength = Strength(_flames[i]);
            if (strength <= 0) continue;
            var place = Matrix4x4.CreateScale(_flames[i].Size * 5)
                * Matrix4x4.CreateTranslation(Floating(_flames[i], i) + new Vector3(0, 0.1f, 0));
            renderer.DrawBall(place, new Vector4(Outside, 0.42f * strength), SurfaceKind.Halo);
        }
    }

    public void Dispose()
    {
        _mesh.Dispose();
        _sparks.Dispose();
    }
}
