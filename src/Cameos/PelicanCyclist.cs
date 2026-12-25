using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos;

/// <summary>A pelican cycles along the promenade.</summary>
public sealed class PelicanCyclist : Cameo
{
    const float Speed = 3.7f;               // meters per second

    readonly CyclingPelican _pelican = new();
    Stage? _stage;
    Vector3 _start;
    Vector3 _direction;
    float _trackLength;
    float _yaw;             // radians

    Vector3 Spot => _start + _direction * _pelican.Traveled;
    public override bool Done => _pelican.Traveled >= _trackLength;
    public override Vector3 Position => Spot + new Vector3(0, 1.6f, 0);

    public override void Start(Stage stage, Random rng)
    {
        _stage = stage;
        if (stage.Track is not var (start, end))
            throw new InvalidOperationException("The cyclist needs a scene with a Track.");
        if (rng.Next(2) == 0) (start, end) = (end, start);
        _start = start;
        _trackLength = Vector3.Distance(start, end);
        _direction = (end - start) / _trackLength;
        _yaw = MathF.Atan2(_direction.X, _direction.Z);
    }

    public override void Update(float dt)
    {
        _pelican.Traveled += Speed * dt;
        // Halfway across it glances at the audience, then remembers to watch the road.
        bool isGlancing = _pelican.Traveled / _trackLength is > 0.42f and < 0.55f;
        float toCamera = Math.Clamp(MathF.IEEERemainder(-_yaw, MathF.Tau), -1.35f, 1.35f);
        _pelican.HeadYaw = Mathematics.EaseToward(_pelican.HeadYaw, isGlancing ? toCamera : 0, rate: 6, dt);
        if (_stage is { } stage) _pelican.LeaveTracks(stage, Spot, _yaw);
    }

    public override void Draw(Renderer renderer) =>
        _pelican.Draw(renderer, Spot, _yaw);

    public override void Dispose() => _pelican.Dispose();
}
