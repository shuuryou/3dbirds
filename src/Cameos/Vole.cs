using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// Supper, in seven balls. It lives under the snow, and now and then it comes up to see who is making all that noise.
/// </summary>
sealed class Vole
{
    const float BodyLength = 0.375f;        // what has to come out of the snow, for a vole of size 1

    const float UsualSize = 0.80f;
    public const float RealSize = 0.27f;    // ten centimeters, standing up

    static readonly Vector3 Fur = Hex(0x9A7250);
    static readonly Vector3 SnowColor = Hex(0xE4ECFA);

    float _up;                              // 0 is under the snow, 1 stands upright on it

    /// <summary>Usually three times that of a real one, which would be a speck.</summary>
    public float Size { get; set; } = UsualSize;

    public bool IsCurious { get; set; }

    /// <summary>On the snow.</summary>
    public Vector3 Spot { get; set; }

    /// <summary>Radians; 0 looks at the viewer.</summary>
    public float Yaw { get; set; }

    /// <summary>Up slowly, down fast: that is how one gets to be an old vole.</summary>
    public void Update(float dt) =>
        _up = Mathematics.EaseToward(_up, IsCurious ? 1 : 0, rate: IsCurious ? 5 : 14, dt);

    public void Draw(Renderer renderer)
    {
        if (_up < 0.02f) return;
        var place = Matrix4x4.CreateScale(Size)
            * Matrix4x4.CreateRotationY(Yaw)
            * Matrix4x4.CreateTranslation(Spot + new Vector3(0, BodyLength * Size * (_up - 1), 0));

        void AddBall(Vector3 middle, Vector3 radii, Vector3 color) =>
            renderer.DrawBall(Matrix4x4.CreateScale(radii) * Matrix4x4.CreateTranslation(middle) * place,
                new Vector4(color, 1));

        AddBall(new(0, 0.08f, -0.02f), new(0.14f, 0.20f, 0.14f), Fur);
        AddBall(new(0, 0.27f, 0.04f), new(0.115f, 0.105f, 0.135f), Fur * 1.1f);
        AddBall(new(0, 0.25f, 0.17f), new(0.022f, 0.018f, 0.018f), Hex(0xC88A80));
        foreach (int side in new[] { -1, 1 })
        {
            AddBall(new(side * 0.085f, 0.35f, 0), new(0.045f, 0.045f, 0.022f), Fur * 0.8f);
            AddBall(new(side * 0.075f, 0.295f, 0.115f), new(0.020f), Hex(0x0C0A0A));
        }
        var moundSize = new Vector3(0.21f * _up, 0.05f, 0.19f * _up) * (Size / UsualSize);
        renderer.DrawBall(Matrix4x4.CreateScale(moundSize) * Matrix4x4.CreateTranslation(Spot),
            new Vector4(SnowColor, 1));
    }
}
