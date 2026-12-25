using System.Numerics;
using Birds3D.Cameos.Penguins;
using Birds3D.Engine;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The penguin with the goggles has found the machine it has been looking for all its life. It is off the ground, the
/// scarf flies, and there is no landing.
/// </summary>
sealed class PenguinOnCarousel(Occasion occasion, int seat) : Guest(occasion)
{
    const float FlyingHeight = 0.90f;       // meters above the platform
    const float Prone = 1.42f;              // radians; a little less than flat, or it could not see where it goes

    static readonly Vector3 Hidden = new(0, -20, 0);

    Penguin? _penguin;
    bool _isAboard;
    float _time;

    public override Vector3 Position => Occasion.Carousel.PlaceOf(seat).Translation;

    public override void Start(Stage stage, Random rng) => _penguin =
        new Penguin(stage, Hidden, yaw: 0, size: 1.05f, isPilot: true)
        {
            Flight = Prone,
            RaiseGoal = 1.5f,
            FeetBack = 1,
            GogglesGoal = 1,
            HeadPitchGoal = -1.1f,
        };

    protected override IEnumerator<Beat> Play()
    {
        yield return _ => Occasion.Carousel.IsBehindDrum(seat);
        _isAboard = true;
    }

    protected override void Live(float dt)
    {
        if (_penguin == null) return;
        _time += dt;
        if (_isAboard)
        {
            var ride = Occasion.Carousel.PlaceOf(seat);
            float height = FlyingHeight + 0.14f * MathF.Sin(_time * 1.3f);
            _penguin.Feet = Vector3.Transform(new Vector3(-0.40f, height, 0), ride);
            var ahead = Vector3.TransformNormal(Vector3.UnitZ, ride);
            _penguin.Yaw = _penguin.YawGoal = MathF.Atan2(ahead.X, ahead.Z);
        }
        _penguin.Roll = 0.16f * MathF.Sin(_time * 0.9f);        // it steers
        _penguin.Wind = 0.35f + 0.45f * Occasion.Carousel.PaceGoal;
        _penguin.Update(dt);
    }

    // It consists of movables, which the scene draws.
    public override void Draw(Renderer renderer) { }

    public override void Dispose() { }
}
