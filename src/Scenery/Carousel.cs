using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A small old carousel with wooden horses. The platform and the roof are one mesh that turns; every horse is a mesh
/// of its own, because it also goes up and down. A horse has no idea of the turning. It only knows its place on the
/// platform, and its matrix is multiplied by that of the platform: "wherever you go, I go too".
/// </summary>
public sealed class Carousel : IInhabitant
{
    public const float Height = 5.4f;       // meters, up to the ball on top
    public const float DeckHeight = 0.50f;
    const float DeckRadius = 3.05f;
    const float RoofRadius = 3.35f;
    const float RoofEdge = 3.45f;
    const float HorseRing = 2.25f;          // meters from the middle to a horse
    const int Seats = 8;
    const float TurnsPerMinute = 3.6f;

    static readonly Vector3 Red = Hex(0xB02A2C);
    static readonly Vector3 Cream = Hex(0xF2E2BE);
    static readonly Vector3 Gold = Hex(0xE0A83C);
    static readonly Vector3 BulbLight = Hex(0xFFCB74);

    readonly Vector3 _foot;
    readonly Movable _platform;
    readonly Movable?[] _horses = new Movable?[Seats];
    float _angle;                           // radians
    float _pace = 1;
    float _time;

    Carousel(Stage stage, Vector3 foot, int[] freeSeats)
    {
        _foot = foot;
        _platform = new Movable(BuildPlatform(), Matrix4x4.CreateTranslation(foot));
        stage.Movables.Add(_platform);
        for (int seat = 0; seat < Seats; seat++)
        {
            if (freeSeats.Contains(seat)) continue;
            var horse = new Movable(CarouselHorse.Build(seat), Matrix4x4.Identity);
            _horses[seat] = horse;
            stage.Movables.Add(horse);
        }
        Update(0);
    }

    /// <summary>1 turns, 0 stands still. It is heavy, so it needs a few seconds to change its mind.</summary>
    public float PaceGoal { get; set; } = 1;

    /// <param name="freeSeats">Numbers from 0 to 7 where no horse is, but room for a guest.</param>
    /// <param name="lampPower">Of the lamp under its roof.</param>
    public static Carousel Add(Stage stage, Vector3 at, int[] freeSeats, float lampPower)
    {
        var mesh = stage.Solid;
        const float radius = DeckRadius * 0.96f;
        mesh.Tube(at - new Vector3(0, 0.2f, 0), at + new Vector3(0, 0.26f, 0), radius, radius, 32, Hex(0x5A3A2A));
        var carousel = new Carousel(stage, at, freeSeats);
        stage.Inhabitants.Add(carousel);
        stage.Lamps.Add(new Lamp(at + new Vector3(0, 2.75f, 1.2f), BulbLight, lampPower, Reach: 10));
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 2.6f, 0), new(3.5f, 3.3f, 3.5f)));
        return carousel;
    }

    public void Update(float dt)
    {
        _pace = EaseToward(_pace, PaceGoal, rate: 1.1f, dt);
        dt *= _pace;
        _time += dt;
        _angle = (_angle + dt * TurnsPerMinute * MathF.Tau / 60) % MathF.Tau;
        _platform.Place = Matrix4x4.CreateRotationY(_angle) * Matrix4x4.CreateTranslation(_foot);
        for (int seat = 0; seat < Seats; seat++)
        {
            if (_horses[seat] is { } horse) horse.Place = Matrix4x4.CreateTranslation(0, Bob(seat), 0) * PlaceOf(seat);
        }
    }

    /// <summary>
    /// Standing on the platform at this seat, in the world, facing the way it turns. Whatever is drawn with this matrix
    /// rides along.
    /// </summary>
    public Matrix4x4 PlaceOf(int seat)
    {
        // Seen from above it turns to the left, so what is on our side of it goes to the right.
        float around = seat * MathF.Tau / Seats;
        return Matrix4x4.CreateTranslation(-HorseRing, DeckHeight, 0)
            * Matrix4x4.CreateRotationY(around)
            * _platform.Place;
    }

    /// <summary>
    /// On the back of the horse at this seat, going up and down with it. Behind the pole, where there is room.
    /// </summary>
    public Matrix4x4 SaddleOf(int seat) => Matrix4x4.CreateTranslation(0, Bob(seat) + 1.09f, -0.20f) * PlaceOf(seat);

    /// <summary>For a moment in every round the drum in the middle hides this seat from the viewer.</summary>
    public bool IsBehindDrum(int seat)
    {
        var place = PlaceOf(seat).Translation - _foot;
        return place.Z < 0 && MathF.Abs(place.X) < 0.25f;
    }

    /// <summary>Every other horse is up while its neighbors are down.</summary>
    float Bob(int seat) => 0.20f + 0.16f * MathF.Sin(_time * 1.9f + seat * MathF.PI);

    // ---- What turns ---------------------------------------------------------------------------------------

    static MeshBuilder BuildPlatform()
    {
        var mesh = new MeshBuilder();
        mesh.Tube(new(0, 0.22f, 0), new(0, DeckHeight, 0), DeckRadius, DeckRadius, 32, Hex(0x8A5A34));
        mesh.Tube(new(0, 0.30f, 0), new(0, 0.42f, 0), DeckRadius + 0.03f, DeckRadius + 0.03f, 32, Gold);
        AddDrum(mesh);
        AddPoles(mesh);
        AddRoof(mesh);
        return mesh;
    }

    /// <summary>Mirrors in golden frames hide the motor, and make a small carousel twice as large.</summary>
    static void AddDrum(MeshBuilder mesh)
    {
        const int sides = 8;
        const float radius = 0.95f;
        for (int i = 0; i < sides; i++)
        {
            Vector3 Corner(float share, float y) => OnCircle((i + share) * MathF.Tau / sides, radius, y);
            mesh.Glow = 0.30f;
            mesh.Quad(Corner(0, DeckHeight), Corner(1, DeckHeight), Corner(1, 3.4f), Corner(0, 3.4f),
                i % 2 == 0 ? Red : Cream);
            mesh.Glow = 0.75f;
            var inFront = new Vector3(1.03f, 1, 1.03f);
            mesh.Quad(Corner(0.2f, 1.2f) * inFront, Corner(0.8f, 1.2f) * inFront, Corner(0.8f, 2.9f) * inFront,
                Corner(0.2f, 2.9f) * inFront, Hex(0xFFDC9A));
            mesh.Glow = 0.2f;
            mesh.Tube(Corner(0, DeckHeight), Corner(0, 3.4f), 0.055f, 0.055f, 5, Gold, caps: false);
        }
        mesh.Glow = 0;
    }

    static void AddPoles(MeshBuilder mesh)
    {
        mesh.Glow = 0.15f;
        for (int seat = 0; seat < Seats; seat++)
        {
            var foot = Vector3.Transform(new Vector3(-HorseRing, DeckHeight, 0),
                Matrix4x4.CreateRotationY(seat * MathF.Tau / Seats));
            mesh.Tube(foot, foot with { Y = RoofEdge + 0.3f }, 0.032f, 0.032f, 6, Gold, caps: false);
        }
        mesh.Glow = 0;
    }

    static void AddRoof(MeshBuilder mesh)
    {
        const int segments = 16;
        var top = new Vector3(0, 4.85f, 0);
        for (int i = 0; i < segments; i++)
        {
            Vector3 Edge(float share, float radius, float y) => OnCircle((i + share) * MathF.Tau / segments, radius, y);
            var color = i % 2 == 0 ? Red : Cream;
            // Two quads from the edge to the top, so that the cloth hangs a little.
            mesh.Glow = 0.16f;
            mesh.Quad(Edge(0, RoofRadius, RoofEdge), Edge(1, RoofRadius, RoofEdge), Edge(1, 1.6f, 4.0f),
                Edge(0, 1.6f, 4.0f), color);
            mesh.Tri(Edge(0, 1.6f, 4.0f), Edge(1, 1.6f, 4.0f), top, color);
            // The ceiling is where the light is.
            mesh.Glow = 0.55f;
            mesh.Tri(Edge(0, RoofRadius, RoofEdge), Edge(1, RoofRadius, RoofEdge), new(0, RoofEdge + 0.25f, 0),
                Hex(0xE8B060));
            mesh.Glow = 0.35f;
            var bottom = Edge(0.5f, RoofRadius + 0.02f, RoofEdge - 0.42f);
            mesh.Quad(Edge(0, RoofRadius, RoofEdge), Edge(1, RoofRadius, RoofEdge),
                Edge(1, RoofRadius, RoofEdge - 0.22f), Edge(0, RoofRadius, RoofEdge - 0.22f),
                i % 2 == 0 ? Cream : Red);
            mesh.Tri(Edge(0, RoofRadius, RoofEdge - 0.22f), Edge(1, RoofRadius, RoofEdge - 0.22f), bottom,
                i % 2 == 0 ? Cream : Red);
            mesh.Glow = 2.4f;
            foreach (float share in new[] { 0.0f, 0.5f })
                mesh.Ball(Edge(share, RoofRadius + 0.06f, RoofEdge + 0.02f), new(0.062f), detail: 0, BulbLight);
        }
        mesh.Glow = 0.4f;
        mesh.Tube(top - new Vector3(0, 0.1f, 0), top + new Vector3(0, 0.3f, 0), 0.10f, 0.05f, 8, Gold);
        mesh.Ball(top + new Vector3(0, 0.42f, 0), new(0.16f), detail: 2, Gold);
        mesh.Glow = 0;
    }
}
