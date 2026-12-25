using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// The daylight answer to <see cref="FoxFire"/>. On very cold mornings in Hokkaido the air is full of tiny plates of
/// ice, so light that they hardly fall. The Japanese call it diamond dust. Each plate is a mirror and a prism: it
/// tumbles, and we only see it at the moment when it throws the sun straight into our eyes, each time in one color.
/// </summary>
sealed class DiamondDust(Stage stage, Random rng) : ITailMagic
{
    const int Count = 1100;
    const float Drag = 1.6f;                // share of the speed that the air takes, per second
    const float Lift = 0.26f;               // meters per second: the cold air rises a little over the fox's track
    const float SparksPerThrow = 0.85f;      // it is thrown twice a frame, and these live much longer than sparks
    const float FlashSharpness = 4;         // higher makes each flash shorter

    /// <summary>
    /// In front of snow a bright light does not show, because nothing is brighter than white. What does show is color,
    /// so these are the deep ones of the rainbow, and a few white plates for what is dark behind them.
    /// </summary>
    static readonly Vector3[] Colors =
        [Hex(0xFF9A1C), Hex(0x2C8CFF), Hex(0xFFFFFF), Hex(0xFF4F86), Hex(0x14BFA8), Hex(0xFFC414), Hex(0x8E5CFF)];

    readonly record struct Plate(Vector3 Position, Vector3 Velocity, float Size, float Age, float Life, float Tumbling);

    readonly Plate[] _plates = new Plate[Count];
    readonly FlexibleMesh _mesh = new();
    int _next;

    /// <summary>The middle of the cloud, which hangs in the air behind the fox.</summary>
    public Vector3 Wonder { get; private set; }

    public void Begin(Vector3 place) => Wonder = place + new Vector3(0, 2, 0);
    public void Follow(Vector3 fox) { }

    /// <summary>The birds let their eyes wander back along the whole length of it.</summary>
    public void SpreadOut(float direction) => Wonder += new Vector3(-direction * 0.012f, 0.002f, 0);

    /// <summary>Nothing to do: every plate lives its own life, and the last ones go out one by one.</summary>
    public void End() { }

    public void ThrowSpark(Vector3 from, Vector3 velocity)
    {
        if (rng.NextSingle() > SparksPerThrow) return;
        var scatter = new Vector3(rng.NextSingle() - 0.5f, rng.NextSingle(), rng.NextSingle() - 0.5f);
        _plates[_next] = new Plate(from + scatter * 0.6f,
            velocity * 0.6f + new Vector3(scatter.X * 1.6f, 9 * scatter.Y * scatter.Y, scatter.Z * 1.6f),
            Size: 0.11f + 0.19f * rng.NextSingle(),
            Age: 0,
            Life: 7 + 6 * rng.NextSingle(),
            Tumbling: 1.6f + 2.4f * rng.NextSingle());
        _next = (_next + 1) % Count;
    }

    public void Update(float dt)
    {
        for (int i = 0; i < Count; i++)
        {
            var plate = _plates[i];
            float kept = MathF.Exp(-Drag * dt);
            var velocity = plate.Velocity * kept + new Vector3(0, Lift * (1 - kept), 0);
            _plates[i] = plate with
            {
                Position = plate.Position + velocity * dt,
                Velocity = velocity,
                Age = plate.Age + dt,
            };
        }
        _mesh.Reshape(Build);
    }

    /// <summary>
    /// How brightly a plate flashes now, 0..1. A cosine to a high power is nearly always zero, with short peaks: just
    /// what a turning mirror does.
    /// </summary>
    static float Flash(Plate plate)
    {
        if (plate.Age >= plate.Life) return 0;
        float glint = MathF.Pow(MathF.Abs(MathF.Cos(plate.Age * plate.Tumbling + plate.Life * 90)), FlashSharpness);
        return glint * Mathematics.SmoothStep(plate.Life, plate.Life * 0.6f, plate.Age);
    }

    /// <summary>
    /// A star with four thin rays, always turned toward us. A bright point has no rays; they arise in the eye, and
    /// without them we would not believe that it is bright.
    /// </summary>
    void Build(MeshBuilder mesh)
    {
        mesh.Glow = 1.05f;              // more, and every color would turn white
        var toEye = Vector3.Normalize(stage.View.Eye - Wonder);
        var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, toEye));
        var up = Vector3.Cross(toEye, right);
        for (int i = 0; i < Count; i++)
        {
            var plate = _plates[i];
            float ray = plate.Size * Flash(plate);
            float waist = ray * 0.17f;
            var color = Colors[i % Colors.Length];
            var middle = plate.Position;
            mesh.Tri(middle - right * waist, middle + right * waist, middle + up * ray, color);
            mesh.Tri(middle - right * waist, middle + right * waist, middle - up * ray, color);
            mesh.Tri(middle - up * waist, middle + up * waist, middle + right * ray, color);
            mesh.Tri(middle - up * waist, middle + up * waist, middle - right * ray, color);
        }
    }

    /// <summary>Light throws no shadow.</summary>
    public void Draw(Renderer renderer)
    {
        if (!renderer.IsDrawingShadows) _mesh.Draw(renderer, Matrix4x4.Identity);
    }

    public void Dispose() => _mesh.Dispose();
}
