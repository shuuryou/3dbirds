using System.Numerics;
using Birds3D.Cameos.Moose;
using Birds3D.Engine;
using Raylib_cs;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The moose walked through somebody's garden on the way here and has brought the lights. It stands beside the big tree
/// now, holding still, with the air of something that belongs there.
/// </summary>
sealed class MooseWithLights : AnimalGuest
{
    const float WalkSpeed = 1.15f;          // meters per second
    const float BulbRadius = 0.048f;        // meters
    const int BulbsAcross = 9;              // from one antler to the other
    const int BulbsHanging = 4;             // from each antler

    readonly Moose.Moose _moose;
    readonly Vector3 _from;
    readonly Vector3 _to;
    Mesh? _bulb;

    public MooseWithLights(Occasion occasion, Vector3 from, Vector3 to)
        : this(new Moose.Moose { LilyLeft = 0 }, occasion, from, to) { }

    MooseWithLights(Moose.Moose moose, Occasion occasion, Vector3 from, Vector3 to)
        : base(moose, Moose.Moose.Size, occasion) => (_moose, _from, _to) = (moose, from, to);

    protected override IEnumerator<Beat> Play()
    {
        Spot = _from;
        FaceAlong(_to - _from);
        yield return Beats.Wait(1.5f);
        yield return Go(_to, WalkSpeed, MoosePose.Wade);
        yield return Stay(1.5f, MoosePose.Stand);
        while (true)
        {
            yield return Stay(7, MoosePose.Magnificent, rate: 2);
            yield return Stay(0.18f, MoosePose.Magnificent with { EyesOpen = 0 }, rate: 30);
        }
    }

    protected override void Fidget(float dt) => Animal.TailSwing = 0.05f * MathF.Sin(Time * 1.4f);

    public override void Draw(Renderer renderer)
    {
        base.Draw(renderer);
        if (renderer.IsDrawingShadows) return;      // a light does not have one
        var left = _moose.Seat(1);
        var right = _moose.Seat(-1);
        for (int i = 0; i < BulbsAcross; i++)
        {
            float along = i / (BulbsAcross - 1f);
            float sag = 0.10f * 4 * along * (1 - along);        // the shape of every string on this square
            DrawBulb(renderer, Vector3.Lerp(left, right, along) - new Vector3(0, sag, 0), i);
        }
        for (int i = 1; i <= BulbsHanging; i++)
        {
            float swing = 0.012f * i * MathF.Sin(Time * 2.3f + i * 0.4f);
            var down = new Vector3(swing, -0.075f * i, 0);
            DrawBulb(renderer, left + down, i);
            DrawBulb(renderer, right + down, i + 1);
        }
    }

    void DrawBulb(Renderer renderer, Vector3 at, int number)
    {
        float light = 0.85f + 0.35f * MathF.Sin(Time * 2.2f + number * 1.9f);
        renderer.Draw(_bulb ??= BuildBulb().Upload(), Matrix4x4.CreateTranslation(at) * Placement, SurfaceKind.Solid,
            new Vector4(new Vector3(light), 1));
    }

    static MeshBuilder BuildBulb()
    {
        var mesh = new MeshBuilder { Glow = 2.3f };
        mesh.Ball(Vector3.Zero, new(BulbRadius / Moose.Moose.Size), detail: 1, Hex(0xFFC870));
        return mesh;
    }

    public override void Dispose()
    {
        base.Dispose();
        if (_bulb is { } bulb) Raylib.UnloadMesh(bulb);
        _bulb = null;
    }
}
