using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using Raylib_cs;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The pelican comes last, by bicycle, with a sledge, and on the sledge its own tree. It stops where one can see both
/// trees at once. Its own is the smaller one. Nobody mentions it.
/// </summary>
sealed class PelicanWithTree(Occasion occasion, Vector3 from, Vector3 to) : Guest(occasion)
{
    const float Speed = 3.6f;               // meters per second
    const float Rope = 2.75f;               // meters from the middle of the bicycle to that of the sledge
    const float Bump = 1.95f;               // the same, when the sledge touches the rear wheel
    const float FurthestLook = 1.35f;       // radians

    readonly CyclingPelican _pelican = new();
    readonly MeshBuilder _sledgeShape = BuildSledge();
    readonly Vector3 _direction = Vector3.Normalize(to - from);
    readonly RollingTrack[] _runners =
        [new(PrintShape.Runner, Sledge.RunnerWidth), new(PrintShape.Runner, Sledge.RunnerWidth)];
    Mesh? _sledge;
    float _speed;
    float _behind = Rope;                   // meters

    Vector3 Spot => from + _direction * _pelican.Traveled;
    float Yaw => MathF.Atan2(_direction.X, _direction.Z);

    public override Vector3 Position => Spot + new Vector3(0, 1.6f, 0);

    public bool HasArrived { get; private set; }

    protected override IEnumerator<Beat> Play()
    {
        yield return Beats.Wait(27);
        yield return Ride();
        // A bicycle has brakes. A sledge has only got a bicycle.
        yield return Beats.Slide(0.75f, Rope, Bump, value => _behind = value);
        float stoppedAt = _pelican.Traveled;
        yield return Beats.Slide(0.35f, 0, 0.22f, value =>
        {
            _pelican.Traveled = stoppedAt + value;
            _behind = Bump + value * 0.4f;
        });
        OwnBusiness = Occasion.Viewer;
        yield return Beats.Wait(1.5f);
        OwnBusiness = Occasion.Star.Position;
        yield return Beats.Wait(0.8f);
        HasArrived = true;
    }

    Beat Ride()
    {
        float length = Vector3.Distance(from, to);
        return dt =>
        {
            float left = length - _pelican.Traveled;
            // At this speed it stops exactly there: v^2 = 2 a s, the formula of every braking distance.
            const float braking = 2.4f;     // meters per second, every second
            float allowed = MathF.Sqrt(MathF.Max(2 * braking * left, 0)) + 0.05f;
            _speed = MathF.Min(Mathematics.EaseToward(_speed, Speed, rate: 4, dt), allowed);
            _pelican.Traveled += MathF.Min(_speed * dt, left);
            return left < 0.01f;
        };
    }

    protected override void Live(float dt)
    {
        float yaw = 0;
        if (Focus is { } point)
        {
            var line = point - Spot;
            float turn = MathF.IEEERemainder(MathF.Atan2(line.X, line.Z) - Yaw, MathF.Tau);
            yaw = Math.Clamp(turn, -FurthestLook, FurthestLook);
        }
        _pelican.HeadYaw = Mathematics.EaseToward(_pelican.HeadYaw, yaw, rate: 5, dt);
        LeaveTracks();
    }

    void LeaveTracks()
    {
        _pelican.LeaveTracks(Occasion.Stage, Spot, Yaw);
        var right = new Vector3(-_direction.Z, 0, _direction.X);
        for (int i = 0; i < _runners.Length; i++)
            _runners[i].RollTo(Occasion.Stage, SledgeSpot + right * ((i * 2 - 1) * Sledge.HalfTrack));
    }

    Vector3 SledgeSpot => Spot - _direction * _behind;

    public override void Draw(Renderer renderer)
    {
        var spot = Occasion.Stage.OnGround(Spot.X, Spot.Z);
        _pelican.Draw(renderer, spot, Yaw);
        var sledge = Occasion.Stage.OnGround(SledgeSpot.X, SledgeSpot.Z);
        renderer.Draw(_sledge ??= _sledgeShape.Upload(), Matrix4x4.CreateRotationY(Yaw)
            * Matrix4x4.CreateTranslation(sledge));
        DrawRope(renderer, sledge + _direction * Sledge.Front.Z + new Vector3(0, Sledge.Front.Y, 0),
            spot - _direction * 0.55f + new Vector3(0, 0.62f, 0));
    }

    /// <summary>As long as ever, so when the sledge comes closer it hangs through.</summary>
    static void DrawRope(Renderer renderer, Vector3 from, Vector3 to)
    {
        const int pieces = 5;
        const float length = 1.55f;
        float slack = MathF.Max(length - Vector3.Distance(from, to), 0);
        Vector3 At(int i)
        {
            float along = i / (float)pieces;
            return Vector3.Lerp(from, to, along) - new Vector3(0, slack * 2.2f * along * (1 - along), 0);
        }
        for (int i = 0; i < pieces; i++)
            renderer.DrawRod(At(i), At(i + 1), 0.014f, Hex(0xC8B08A));
    }

    /// <summary>Facing +Z like the bicycle. The tree lies on it with its tip backward, tied up with red string.
    /// </summary>
    static MeshBuilder BuildSledge()
    {
        var mesh = new MeshBuilder();
        Sledge.AddTo(mesh);
        AddTree(mesh);
        return mesh;
    }

    static void AddTree(MeshBuilder mesh)
    {
        const int whorls = 7;
        var butt = new Vector3(0, 0.50f, 0.72f);
        var tip = new Vector3(0, 0.66f, -1.55f);
        mesh.Tube(butt, tip, 0.05f, 0.012f, 7, Hex(0x5E4230));
        for (int i = 0; i < whorls; i++)
        {
            // Each whorl of branches is a cone that opens toward the butt. Tied up, they are slim.
            float along = 0.12f + 0.80f * i / whorls;
            var wide = Vector3.Lerp(butt, tip, along);
            var narrow = Vector3.Lerp(butt, tip, MathF.Min(along + 0.27f, 1));
            float radius = 0.33f * (1 - along) + 0.07f;
            var green = Mix(Hex(0x25563C), Hex(0x3A7650), i / (float)whorls);
            const int twigs = 11;
            for (int twig = 0; twig < twigs; twig++)
            {
                float angle = (twig + 0.5f * (i % 2)) * MathF.Tau / twigs;
                var outward = new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0);
                var across = new Vector3(-outward.Y, outward.X, 0) * radius * 0.42f;
                var end = wide + outward * radius;
                mesh.Tri(end - across * 0.6f, end + across * 0.6f, narrow, green * (0.85f + 0.3f * (twig % 2)));
                var point = wide + outward * radius * 1.12f + new Vector3(0, 0, 0.10f);
                mesh.Tri(point, end - across, end + across, green * 1.15f);
            }
        }
        foreach (float along in new[] { 0.30f, 0.58f })
        {
            var middle = Vector3.Lerp(butt, tip, along);
            float radius = 0.33f * (1 - along) + 0.12f;
            mesh.Tube(middle, middle + new Vector3(0, 0, 0.035f), radius, radius, 12, Hex(0xC02C34), caps: false);
        }
    }

    public override void Dispose()
    {
        _pelican.Dispose();
        if (_sledge is { } sledge) Raylib.UnloadMesh(sledge);
        _sledge = null;
    }
}
