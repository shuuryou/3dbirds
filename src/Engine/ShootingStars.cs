using System.Numerics;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Engine;

/// <summary>
/// Now and then, when it is dark and hardly anybody is looking, one falls. A grain of dust no bigger than one of sand
/// meets the air at many kilometers per second, and its whole journey ends in a line of light. Make a wish.
/// <para>
/// This class decides when and where. <c>addShootingStar</c> in Shaders/sky.frag paints it.
/// </para>
/// </summary>
/// <param name="rng">
/// Its own, so that a star that falls changes nothing for the birds: with the same seed they fly as they always did.
/// </param>
public sealed class ShootingStars(Random rng)
{
    const float SecondsBetween = 15 * 60;       // of dark sky, on average
    const float SecondsWhenHurried = 7;
    const float DarkEnough = 0.3f;              // Look.Stars; from late evening on
    const float FallSeconds = 0.75f;
    const float TailSeconds = 0.50f;            // how far the end of the tail is behind the head
    const float LifeSeconds = FallSeconds + TailSeconds;

    bool _isHurried;
    float _wait = WaitFor(SecondsBetween, rng);
    float _age = LifeSeconds;                   // seconds since it began to fall
    Vector3 _from;                              // directions, as seen from the camera
    Vector3 _to;

    /// <summary>The one that is falling at this moment. Nearly always null.</summary>
    public ShootingStar? Current
    {
        get
        {
            if (_age >= LifeSeconds) return null;
            // The head burns up at the end of its way, and the tail catches up with it and goes out.
            var head = PlaceAfter(_age);
            var tail = PlaceAfter(_age - TailSeconds);
            float brightness = SmoothStep(0, 0.12f, _age) * SmoothStep(LifeSeconds, FallSeconds * 0.8f, _age);
            return new ShootingStar(head, tail, brightness);
        }
    }

    /// <summary>For whoever cannot wait (--wish): from now on there is one every few seconds.</summary>
    public void HurryUp()
    {
        _isHurried = true;
        _wait = SecondsWhenHurried / 2;
    }

    /// <param name="stars">How bright the stars are now, see <see cref="Look.Stars"/>.</param>
    public void Update(float dt, float stars, Viewpoint view)
    {
        _age += dt;
        if (stars < DarkEnough) return;
        _wait -= dt;
        if (_wait > 0) return;
        _wait = _isHurried ? SecondsWhenHurried : WaitFor(SecondsBetween, rng);
        Fall(view);
    }

    /// <summary>
    /// How long until something happens that may happen at any moment? Mostly shorter than the average, and now and
    /// then much longer. The logarithm turns an ordinary random number into such a time. Nothing remembers
    /// how long we have waited already, and that is why a new scene can simply start to wait anew.
    /// </summary>
    static float WaitFor(float average, Random rng) => -average * MathF.Log(1 - rng.NextSingle());

    /// <summary>High up in the picture and slightly downward, mostly toward the middle.</summary>
    void Fall(Viewpoint view)
    {
        _age = 0;
        var forward = Vector3.Normalize(view.Target - view.Eye);
        var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
        var up = Vector3.Cross(right, forward);
        float halfHeight = MathF.Tan(view.Fov * MathF.PI / 360);

        // On the screen, where 1 is half its height: up to 1.78 to either side, and 1 at the top.
        float side = rng.Next(2) == 0 ? -1 : 1;
        var from = new Vector2(side * Between(0.25f, 1.35f), Between(0.72f, 0.95f));
        float length = Between(0.45f, 0.75f);
        float slope = Between(0.25f, 0.65f);        // radians below level
        var to = from + new Vector2(-side * MathF.Cos(slope), -MathF.Sin(slope)) * length;
        _from = DirectionTo(from);
        _to = DirectionTo(to);

        Vector3 DirectionTo(Vector2 place) =>
            Vector3.Normalize(forward + (right * place.X + up * place.Y) * halfHeight);
    }

    Vector3 PlaceAfter(float seconds) =>
        Vector3.Normalize(Vector3.Lerp(_from, _to, Math.Clamp(seconds / FallSeconds, 0, 1)));

    float Between(float low, float high) => low + (high - low) * rng.NextSingle();
}
