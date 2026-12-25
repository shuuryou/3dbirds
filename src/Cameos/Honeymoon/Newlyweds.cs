using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using Birds3D.Species;
using Birds3D.Species.Families;
using Raylib_cs;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Honeymoon;

/// <summary>
/// Two pigeons on a love seat. They have eyes for each other, and for nothing else, whatever happens. The seat is
/// upholstered with something that floats.
/// </summary>
sealed class Newlyweds(FloatingBoat boat) : IDisposable
{
    const float SeatScale = 0.75f;          // a love seat for smaller lovers
    const float SeatHeight = 0.385f * SeatScale;    // of the cushion, in meters above the foot of the seat
    const float FloatsAt = -0.10f;          // the foot of the seat, when it swims
    const float TrailsBehind = 5.4f;        // meters behind the middle of the boat
    const float Apart = 0.215f;             // from the middle of the seat to a pigeon
    const float Size = 0.48f;               // meters per body length

    static readonly BirdSpecies Bride = Pigeons.WhitePigeon;
    static readonly BirdSpecies Groom = Pigeons.FeralPigeon;

    // Somebody has to hold on to them, or they would be built again and again.
    readonly BirdModel _brideModel = BirdModel.For(Bride);
    readonly BirdModel _groomModel = BirdModel.For(Groom);
    Mesh? _seat;
    Mesh? _veil;
    Mesh? _topHat;
    Vector3 _place;
    float _time;

    /// <summary>True once the boat has gone and the seat has not.</summary>
    public bool IsAfloat { get; private set; }
    public Vector3 Position => _place;

    public void Update(float dt)
    {
        _time += dt;
        var onBoard = boat.ToWorld(Gondola.SeatPlace);
        float surface = boat.WaterLevel + FloatsAt + 0.025f * MathF.Sin(_time * 2.1f);
        if (!IsAfloat && (!boat.IsFoundering || onBoard.Y > surface))
        {
            _place = onBoard;
            return;
        }
        IsAfloat = true;
        // Pulled along by the water that follows the boat, at a respectful distance.
        float x = Mathematics.EaseToward(_place.X, boat.X - boat.Heading * TrailsBehind, rate: 0.9f, dt);
        _place = new Vector3(x, Mathematics.EaseToward(_place.Y, surface, rate: 5, dt), _place.Z);
    }

    public void Draw(Renderer renderer)
    {
        // It faces us, not the bow. One has to see the heart.
        float turn = IsAfloat ? 0.30f * MathF.Sin(_time * 0.55f) : 0;
        float rock = IsAfloat ? 0.05f * MathF.Sin(_time * 1.6f) : 0;
        var seat = Matrix4x4.CreateRotationZ(rock) * Matrix4x4.CreateRotationY(turn)
            * Matrix4x4.CreateTranslation(_place);
        renderer.Draw(_seat ??= BuildSeat().Upload(), Matrix4x4.CreateScale(SeatScale) * seat);
        DrawPigeon(renderer, seat, Bride, _brideModel, side: -1, _veil ??= BuildVeil().Upload());
        DrawPigeon(renderer, seat, Groom, _groomModel, side: 1, _topHat ??= BuildTopHat().Upload());
    }

    /// <summary>Half turned toward the other, and now and then so close that the bills touch.</summary>
    void DrawPigeon(Renderer renderer, Matrix4x4 seat, BirdSpecies species, BirdModel model, int side, Mesh finery)
    {
        float closer = Mathematics.SmoothStep(-0.2f, 0.7f, MathF.Sin(_time * 1.25f));
        float nod = closer * 0.05f * MathF.Sin(_time * 7 + side);
        float headYaw = -side * (0.55f + 0.25f * closer);
        var shape = species.Shape;
        var place = Matrix4x4.CreateTranslation(0, shape.LegLength, 0)
            * Matrix4x4.CreateRotationX(nod)
            * Matrix4x4.CreateRotationY(-side * 0.75f)
            * Matrix4x4.CreateRotationZ(side * 0.13f * closer)
            * Matrix4x4.CreateScale(Size)
            * Matrix4x4.CreateTranslation(side * (Apart - 0.03f * closer), SeatHeight, 0.05f)
            * seat;
        renderer.DrawBird(species, place, pose: new Vector4(0, 0, headYaw, 0), wingRig: default);
        var onHead = Matrix4x4.CreateRotationY(headYaw)
            * Matrix4x4.CreateTranslation(model.Rig.Neck + new Vector3(0, shape.HeadRadius * 0.72f, 0));
        renderer.Draw(finery, onHead * place);
    }

    static MeshBuilder BuildSeat()
    {
        var mesh = new MeshBuilder();
        Gondola.AddSeat(mesh);
        return mesh;
    }

    /// <summary>A wreath of little white flowers, and tulle that falls down the back of the neck.</summary>
    static MeshBuilder BuildVeil()
    {
        var mesh = new MeshBuilder();
        var tulle = Hex(0xFDFCFA);
        for (int i = 0; i < 9; i++)
        {
            var flower = Mathematics.OnCircle(i * MathF.Tau / 9, 0.125f, 0.015f);
            mesh.Ball(flower, new(0.034f, 0.030f, 0.034f), detail: 1, i % 3 == 0 ? Hex(0xF2B8C4) : tulle);
        }
        mesh.AddSurface(columns: 14, rows: 6,
            (u, v) =>
            {
                float angle = MathF.PI * (0.92f + 1.16f * (1 - u));             // around the back of the head only
                float ruffle = 0.018f * v * MathF.Sin(u * 38);
                return Mathematics.OnCircle(angle, 0.13f + 0.17f * v + ruffle, 0.02f - 0.50f * v);
            },
            (_, v, _) => tulle * (1 - 0.05f * v));
        return mesh;
    }

    static MeshBuilder BuildTopHat()
    {
        var mesh = new MeshBuilder();
        var silk = Hex(0x1C1B20);
        mesh.Tube(new(0, 0, 0), new(0, 0.018f, 0), 0.165f, 0.165f, 16, silk);
        mesh.Tube(new(0, 0.018f, 0), new(0, 0.07f, 0), 0.107f, 0.108f, 16, Hex(0xC8C4BE));
        mesh.Tube(new(0, 0.07f, 0), new(0, 0.25f, 0), 0.106f, 0.120f, 16, silk);
        return mesh;
    }

    public void Dispose()
    {
        foreach (var mesh in new[] { _seat, _veil, _topHat })
        {
            if (mesh is { } uploaded) Raylib.UnloadMesh(uploaded);
        }
        _seat = _veil = _topHat = null;
    }
}
