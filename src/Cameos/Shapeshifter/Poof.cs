using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos.Shapeshifter;

/// <summary>
/// The cloud in which one thing turns into another. Smooth white balls that burst out and shrink to nothing, as in a
/// cartoon. For a third of a second they are so close together that nobody can see how it is done.
/// </summary>
public sealed class Poof
{
    const float Seconds = 1.15f;
    const float HiddenAt = 0.14f;           // seconds until the cloud is closed
    const int Balls = 30;

    static readonly Vector4 White = new(0.97f, 0.94f, 0.95f, 1);

    float _age = Seconds;
    Vector3 _middle;

    /// <summary>True from the moment when nobody can see what is inside.</summary>
    public bool IsClosed => _age >= HiddenAt;

    public void Start(Vector3 middle)
    {
        _middle = middle;
        _age = 0;
    }

    public void Update(float dt) => _age += dt;

    public void Draw(Renderer renderer)
    {
        if (_age >= Seconds) return;
        float progress = _age / Seconds;
        float size = Mathematics.SmoothStep(0, 0.12f, progress) * (1 - Mathematics.SmoothStep(0.22f, 1, progress));
        float spread = 0.35f + 1.05f * MathF.Sqrt(progress);
        for (int i = 0; i < Balls; i++)
        {
            // The golden angle again: it spreads any number of balls evenly over a sphere.
            float up = 1 - 2 * (i + 0.5f) / Balls;
            var direction = Mathematics.OnCircle(i * 2.39996f, MathF.Sqrt(1 - up * up), up);
            float own = 0.70f + 0.30f * MathF.Sin(i * 5.3f);      // some stay near the middle
            var rising = new Vector3(0, 0.5f * progress, 0);
            var spot = _middle + direction * new Vector3(1, 0.95f, 0.8f) * spread * own + rising;
            float radius = 0.70f * size * (1.25f - 0.5f * own);
            if (radius < 0.01f) continue;
            renderer.DrawBall(Matrix4x4.CreateScale(radius) * Matrix4x4.CreateTranslation(spot), White);
        }
    }
}
