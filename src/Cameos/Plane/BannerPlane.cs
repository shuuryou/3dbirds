using System.Numerics;
using Birds3D.Engine;
using Birds3D.Shell;

namespace Birds3D.Cameos.Plane;

/// <summary>Where a plane may cross the sky of a scene, far behind everything that happens there.</summary>
/// <param name="Height">In the picture: 0 is the middle and 1 the upper edge.</param>
/// <param name="Distance">From the camera, in meters.</param>
public sealed record Airway(float Height = 0.70f, float Distance = 75);

/// <summary>
/// On rare days a small plane pulls a message across the sky, from right to left. It is no <see cref="Cameo"/>: the
/// birds take no notice of it and need not wait. Times in seconds, lengths in meters.
/// </summary>
sealed class BannerPlane : IDisposable
{
    const float Speed = 7;                  // a real one could not fly that slowly, but one has to read it
    const float Size = 0.31f;               // of plane and banner; at 1 they are real, and huge beside our houses
    const float PlaneSize = Size * 1.25f;   // a little larger, for the sake of the pilot
    const float QuietStart = 12;            // no plane so early in a scene
    const float QuietEnd = 8;               // nor so close to its end
    const float WidestScreen = 2.45f;       // width / height; it starts and ends outside of that
    const float TooManyStars = 0.2f;        // Look.Stars; too late for a small plane without lights

    readonly Stage _stage;
    readonly Banner _banner;
    readonly Biplane _plane = new();
    readonly Vector3 _middle;               // of its way
    readonly float _halfWay;
    float _wait;
    float _time;                            // since it set out
    bool _isGone;

    /// <param name="wait">Until it sets out.</param>
    public BannerPlane(Stage stage, Airway airway, string message, float wait)
    {
        _stage = stage;
        _banner = new Banner(message);
        _wait = wait;
        var view = stage.View;
        var forward = Vector3.Normalize(view.Target - view.Eye);
        float halfHeight = airway.Distance * MathF.Tan(view.Fov * MathF.PI / 360);
        _middle = view.Eye + forward * airway.Distance + new Vector3(0, airway.Height * halfHeight, 0);
        _halfWay = halfHeight * WidestScreen;
    }

    /// <summary>One that comes at some time during the scene, or null: mostly there is none.</summary>
    /// <param name="rng">Its own, so that a plane changes nothing for the birds.</param>
    public static BannerPlane? Perhaps(Stage stage, Settings settings, Random rng, float sceneSeconds)
    {
        if (stage.Airway is not { } airway || rng.NextSingle() >= settings.PlaneChance) return null;
        if (BannerMessages.Pick(settings.BannerMessages, rng) is not { } message) return null;
        var plane = new BannerPlane(stage, airway, message, QuietStart);
        float latest = sceneSeconds - QuietEnd - plane.FlightSeconds;
        plane._wait += rng.NextSingle() * MathF.Max(latest - QuietStart, 0);
        return plane;
    }

    float Way => 2 * _halfWay + _banner.TotalLength * Size + 2 * Biplane.Hook.X * PlaneSize;
    public float FlightSeconds => Way / Speed;
    public bool IsFlying => _wait <= 0 && !_isGone;

    /// <param name="mayStart">False while something else is going on that deserves attention.</param>
    /// <param name="secondsLeft">Until the scene ends. If there is not enough time any more, it stays at home.</param>
    public void Update(float dt, bool mayStart, float secondsLeft)
    {
        if (_isGone) return;
        if (_wait > 0)
        {
            _wait -= dt;
            if (_wait > 0) return;
            if (!mayStart)
            {
                _wait = dt;                 // ask again in the next frame
                return;
            }
            _isGone = secondsLeft < FlightSeconds || _stage.Look.Stars > TooManyStars;
            if (_isGone) return;
        }
        _time += dt;
        _isGone = _time > FlightSeconds;
        _plane.Update(dt);
        float hookHeight = Height(_time);
        // The banner is built in its real size and only drawn smaller.
        _banner.Wave(_time, behind => (Height(_time - behind * Size / Speed) - hookHeight) / Size);
    }

    /// <summary>Small planes are never quite steady.</summary>
    static float Height(float time) => 0.28f * MathF.Sin(time * 0.8f) + 0.12f * MathF.Sin(time * 1.9f + 1);

    public void Draw(Renderer renderer)
    {
        // It is far outside the map of the shadows.
        if (!IsFlying || renderer.IsDrawingShadows) return;
        var place = _middle + new Vector3(_halfWay + Biplane.Hook.X * PlaneSize - _time * Speed, Height(_time), 0);
        // It leans toward us a little, or from below one would see neither the wings nor the pilot.
        float roll = 0.34f + 0.06f * MathF.Sin(_time * 1.1f);
        float climb = (Height(_time + 0.1f) - Height(_time - 0.1f)) / (0.2f * Speed);
        var atPlane = Matrix4x4.CreateScale(PlaneSize) * Matrix4x4.CreateRotationX(roll)
            * Matrix4x4.CreateRotationZ(-climb) * Matrix4x4.CreateTranslation(place);
        _plane.Draw(renderer, atPlane);
        _banner.Draw(renderer, Matrix4x4.CreateScale(Size)
            * Matrix4x4.CreateTranslation(Vector3.Transform(Biplane.Hook, atPlane)));
    }

    public void Dispose()
    {
        _plane.Dispose();
        _banner.Dispose();
    }
}
