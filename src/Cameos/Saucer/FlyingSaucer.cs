using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Saucer;

public enum Indicator { None, Left, Right, Both }

/// <summary>
/// The classic model, as seen on so many blurred photographs: a polished hull, a glass dome, a ring of lights, and a
/// beam for loading. It makes no sound. What the photographs never show is that it has indicators, and that it uses
/// them.
/// </summary>
public sealed class FlyingSaucer : IDisposable
{
    public const float Radius = 2.15f;          // meters
    public const float LegRoom = 1.05f;         // from the ground to its belly, when it stands
    const float DomeFoot = 1.06f;               // height above the belly
    const int RimLights = 14;
    const int BeamColumns = 26;
    const int BeamRows = 6;

    static readonly Vector3 Metal = Hex(0x9AA3AE);
    static readonly Vector3 DarkMetal = Hex(0x4C525C);
    static readonly Vector3 WarmWhite = Hex(0xFFE9C0);
    static readonly Vector3 Orange = Hex(0xFF8A1E);
    static readonly Vector3 BeamColor = Hex(0xA8FFD8);

    /// <summary>The outline of the hull from the middle of the belly to the foot of the dome: radius and
    /// height.</summary>
    static readonly Vector2[] Profile =
    [
        new(0.92f, DomeFoot), new(1.10f, 1.02f), new(1.62f, 0.84f), new(2.08f, 0.68f), new(Radius, 0.60f),
            new(2.08f, 0.52f),
        new(1.60f, 0.27f), new(1.00f, 0.08f), new(0.78f, 0.0f), new(0.0f, 0.0f),
    ];

    readonly FlexibleMesh _hull = new();
    readonly FlexibleMesh _dome = new();
    readonly FlexibleMesh _light = new();
    readonly FlexibleMesh _beam = new();
    Vector3 _lastPosition;
    Vector2 _tilt;                              // radians: roll and pitch
    float _time;
    float _legs = 0;                            // 0 folded, 1 out
    float _beamPower;

    /// <summary>The middle of its belly.</summary>
    public Vector3 Position { get; set; }
    public Indicator Indicator { get; set; }
    public bool HasLegsOut { get; set; }

    /// <summary>All lights at once, for hello and goodbye. 0..1.</summary>
    public float Flash { get; set; }

    /// <summary>Where the beam ends, as a height; it only burns while it <see cref="IsBeaming"/>.</summary>
    public float BeamFoot { get; set; }
    public bool IsBeaming { get; set; }
    public float BeamPower => _beamPower;

    public FlyingSaucer()
    {
        _hull.Reshape(BuildHull);
        _dome.Reshape(BuildDome);
        _light.Reshape(mesh =>
        {
            // White, so that the tint decides both the color and the strength of the light.
            mesh.Glow = 2.2f;
            mesh.Ball(default, Vector3.One, detail: 1, Vector3.One);
        });
    }

    /// <summary>Puts it somewhere without any swinging.</summary>
    public void Appear(Vector3 position)
    {
        Position = _lastPosition = position;
        _tilt = default;
    }

    public void Update(float dt)
    {
        _time += dt;
        _legs = EaseToward(_legs, HasLegsOut ? 1 : 0, rate: 3.5f, dt);
        _beamPower = EaseToward(_beamPower, IsBeaming ? 1 : 0, rate: 5, dt);

        // Like everything that hovers, it leans the way it wants to go.
        var velocity = (Position - _lastPosition) / dt;
        _lastPosition = Position;
        float roll = Math.Clamp(-velocity.X * 0.055f, -0.40f, 0.40f);
        float pitch = Math.Clamp(velocity.Z * 0.055f, -0.40f, 0.40f);
        _tilt = new Vector2(EaseToward(_tilt.X, roll, rate: 4, dt), EaseToward(_tilt.Y, pitch, rate: 4, dt));
        if (_beamPower > 0.01f) _beam.Reshape(BuildBeam);
    }

    /// <summary>From its own meters, with the belly at the origin, to the world.</summary>
    public Matrix4x4 Placement
    {
        get
        {
            var middle = new Vector3(0, 0.6f, 0);
            return Matrix4x4.CreateTranslation(-middle)
                * Matrix4x4.CreateRotationZ(_tilt.X)
                * Matrix4x4.CreateRotationX(_tilt.Y)
                * Matrix4x4.CreateTranslation(middle)
                * Matrix4x4.CreateTranslation(Position);
        }
    }

    /// <summary>Where the pilot stands, so that the head is in the dome.</summary>
    public Vector3 Cockpit => Vector3.Transform(new Vector3(0, 0.06f, 0), Placement);

    // ---- Beats for a script -------------------------------------------------------------------------------

    /// <summary>In a straight line, with a soft start and a soft stop.</summary>
    public Beat FlyTo(Vector3 place, float seconds)
    {
        Vector3? from = null;
        float elapsed = 0;
        return dt =>
        {
            from ??= Position;
            elapsed += dt;
            Position = Vector3.Lerp(from.Value, place, Mathematics.SmoothStep(0, seconds, elapsed));
            return elapsed >= seconds;
        };
    }

    /// <summary>Along a curve through some points: arriving it gets slower and slower, leaving it is the other way
    /// around.
    /// </summary>
    public Beat FlyAlong(float seconds, Vector3[] points, bool isLeaving = false)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed = MathF.Min(elapsed + dt, seconds);
            float left = 1 - elapsed / seconds;
            float progress = isLeaving ? MathF.Pow(1 - left, 2.6f) : 1 - MathF.Pow(left, 2.2f);
            Position = Mathematics.PointOnCurve(points, progress * (points.Length - 1));
            return elapsed >= seconds;
        };
    }

    /// <summary>The indicators say it for the whole street: open, or shut.</summary>
    public Beat Blip(int times)
    {
        const float period = 0.34f;
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            bool isOver = elapsed >= times * period;
            Flash = !isOver && elapsed % period < period * 0.55f ? 1 : 0;
            return isOver;
        };
    }

    // ---- Shapes -------------------------------------------------------------------------------------------

    /// <summary>
    /// A surface of revolution: one outline, turned around an axis. A potter's wheel does the same. The first number of
    /// the formula says how far the wheel has turned, the second where on the outline we are.
    /// </summary>
    static void BuildHull(MeshBuilder mesh)
    {
        const int columns = 48;
        int rows = Profile.Length - 1;
        mesh.AddSurface(columns, rows * 3,
            (turn, down) =>
            {
                float place = Math.Clamp(down, 0, 1) * rows;
                int index = Math.Min((int)place, rows - 1);
                var point = Vector2.Lerp(Profile[index], Profile[index + 1], place - index);
                return OnWheel(turn, point.X, point.Y);
            },
            (turn, down, _) =>
            {
                bool isSeam = down is > 0.17f and < 0.22f;
                bool isBelly = down > 0.86f;
                return isBelly ? DarkMetal : isSeam ? DarkMetal * 1.3f : Metal;
            });
    }

    static Vector3 OnWheel(float turn, float radius, float height)
    {
        float angle = turn * MathF.Tau;
        return new Vector3(MathF.Sin(angle) * radius, height, MathF.Cos(angle) * radius);
    }

    static void BuildDome(MeshBuilder mesh)
    {
        mesh.AddSurface(28, 9,
            (turn, down) =>
            {
                float angle = Math.Clamp(down, 0.02f, 1) * MathF.PI / 2;
                return OnWheel(turn, 0.93f * MathF.Sin(angle), DomeFoot + 1.17f * MathF.Cos(angle));
            },
            (_, _, _) => Vector3.One);
    }

    /// <summary>Hangs straight down, whatever the saucer does, and widens a little on the way.</summary>
    void BuildBeam(MeshBuilder mesh)
    {
        float length = MathF.Max(Position.Y - BeamFoot, 0.05f);
        mesh.Glow = 0.55f;
        mesh.AddSurface(BeamColumns, BeamRows,
            (turn, down) =>
            {
                float ripple = 0.03f * MathF.Sin(down * 14 - _time * 9);        // it pulls upward
                return Position + OnWheel(turn, 0.70f + 0.13f * down * length + ripple, 0.05f - down * length);
            },
            (_, _, _) => BeamColor);
    }

    // ---- Drawing ------------------------------------------------------------------------------------------

    public void Draw(Renderer renderer)
    {
        var place = Placement;
        _hull.Draw(renderer, place, SurfaceKind.Glossy);
        DrawLegs(renderer, place);
        for (int i = 0; i < RimLights; i++)
        {
            float turn = i / (float)RimLights;
            // They seem to run around it, because each is a little behind its neighbor.
            float running = MathF.Pow(0.5f + 0.5f * MathF.Sin(turn * MathF.Tau * 2 - _time * 3.2f), 3);
            DrawLight(renderer, OnWheel(turn, 1.86f, 0.79f), 0.075f, WarmWhite,
                MathF.Max(0.34f + 0.66f * running, Flash), place);
        }
        bool isLit = _time * 1.7f % 1 < 0.5f;
        DrawIndicator(renderer, -1, Indicator is Indicator.Left or Indicator.Both && isLit, place);
        DrawIndicator(renderer, 1, Indicator is Indicator.Right or Indicator.Both && isLit, place);
    }

    void DrawIndicator(Renderer renderer, int side, bool isLit, Matrix4x4 place) =>
        DrawLight(renderer, new Vector3(side * 1.98f, 0.60f, 0.86f), 0.17f, Orange,
            MathF.Max(isLit ? 1 : 0.34f, Flash), place);

    void DrawLight(Renderer renderer, Vector3 at, float size, Vector3 color, float brightness, Matrix4x4 place) =>
        _light.Draw(renderer, Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at) * place,
            tint: new Vector4(color * brightness, 1));

    void DrawLegs(Renderer renderer, Matrix4x4 place)
    {
        if (_legs < 0.03f) return;
        for (int leg = 0; leg < 3; leg++)
        {
            float turn = (leg + 0.5f) / 3;
            var hip = Vector3.Transform(OnWheel(turn, 1.15f, 0.2f), place);
            var foot = Vector3.Transform(OnWheel(turn, 1.15f + 0.42f * _legs, 0.2f - (LegRoom + 0.12f) * _legs), place);
            renderer.DrawRod(hip, foot, 0.055f, DarkMetal);
            renderer.DrawBall(Matrix4x4.CreateScale(0.20f, 0.07f, 0.20f) * Matrix4x4.CreateTranslation(foot),
                new Vector4(DarkMetal * 1.4f, 1));
        }
    }

    public void DrawTransparent(Renderer renderer)
    {
        if (_beamPower > 0.01f) _beam.DrawSheer(renderer, Matrix4x4.Identity,
            new Vector4(BeamColor, 0.13f * _beamPower));
        _dome.DrawSheer(renderer, Placement, new Vector4(0.72f, 0.95f, 0.98f, 0.16f));
    }

    public void Dispose()
    {
        _hull.Dispose();
        _dome.Dispose();
        _light.Dispose();
        _beam.Dispose();
    }
}
