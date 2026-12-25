using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;

namespace Birds3D.Cameos.Shapeshifter;

/// <summary>
/// What the trick is made of: three bodies, of which one is drawn at a time, a puff of smoke to change behind, and the
/// leaf on its head. The story is in <see cref="LanternThief"/>.
/// </summary>
/// <param name="lantern">What it is at the beginning.</param>
/// <param name="dumplings">The near end of the stick that it is after.</param>
public abstract class Trickster(LanternDisguise lantern, Vector3 dumplings) : AnimalCameo(lantern, Size)
{
    const float LeafLength = 0.40f;         // animal units
    const float PetalSize = 0.11f;          // meters

    /// <summary>Meters per animal unit; the same as the scale of the real lanterns.</summary>
    public const float Size = 1.2f;

    readonly FlexibleMesh _leaf = new();
    readonly FlexibleMesh _petal = new();

    protected Trickster(Vector3 dumplings) : this(new LanternDisguise(), dumplings) { }

    protected LanternDisguise Lantern => lantern;
    protected KettleDisguise Kettle { get; } = new();
    protected Tanuki RealSelf { get; } = new();
    protected Poof Smoke { get; } = new();

    /// <summary>For a sneeze to blow about.</summary>
    protected Flutter? LoosePetals { get; private set; }

    /// <summary>The one petal that has come for its nose, in meters.</summary>
    protected Vector3? PetalOnNose { get; set; }

    /// <summary>Where the leaf is, while it is on nobody's head.</summary>
    protected Vector3? LeafInTheAir { get; set; }

    protected int DumplingsLeft { get; set; } = Dango.Count;
    protected bool HasStick { get; set; }
    protected bool IsGone { get; set; }

    /// <summary>The near end of the stick on the plate.</summary>
    protected Vector3 Dumplings => dumplings;

    public override Vector3 Position => Spot + new Vector3(0, 0.65f * Size, 0);

    protected bool IsLantern => ReferenceEquals(Animal, lantern);

    public override void Start(Stage stage, Random rng)
    {
        base.Start(stage, rng);
        if (stage.LooseLeaves is { } style) LoosePetals = new Flutter(stage, style, count: 220, rng);
        _leaf.Reshape(mesh => BroadLeaf.Add(mesh, default, yaw: MathF.Tau / 4, rise: 0.45f, LeafLength,
            LeafKind.Heart, Paint.Hex(0x58A02C)));
        _petal.Reshape(mesh => mesh.Quad(new(-1, 0, 0), new(0, 0.6f, 0.2f), new(1, 0, 0), new(0, -0.6f, 0.2f),
            Blossom.PetalColors[^1]));
        lantern.TailOut = 0;
        lantern.Reshape();
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        Smoke.Update(dt);
        LoosePetals?.Update(dt);
    }

    /// <summary>The tail is happy whenever the rest is on the move.</summary>
    protected override void Fidget(float dt)
    {
        bool isWalking = PoseGoal.StepLength > 0;
        Animal.TailSwing = isWalking ? 0.07f * MathF.Sin(Time * 9) : 0.05f * MathF.Sin(Time * 2);
        bool isChewing = DumplingsLeft < Dango.Count;
        if (isWalking) Roll = 0.045f * MathF.Sin(Animal.StepPhase * MathF.Tau);
        else if (IsLantern && PetalOnNose == null && !isChewing) Roll *= 0.8f;
    }

    // ---- From animal to world, and back -------------------------------------------------------------------

    protected Vector3 ToWorld(Vector3 animal) => Vector3.Transform(animal, Placement);

    protected Vector3 ToAnimal(Vector3 world) =>
        Matrix4x4.Invert(Placement, out var inverse) ? Vector3.Transform(world, inverse) : default;

    /// <summary>In a row from tail to nose, which is from left to right for us.</summary>
    protected Vector3 SeatOnCap(float meters) => ToWorld(lantern.OnCap(meters / Size));

    /// <summary>A place on the head, turned along with it. In animal units from the middle of the head.</summary>
    Vector3 OnHead(Vector3 place) => Animal.Head + Vector3.Transform(place, Matrix4x4.CreateRotationY(Animal.HeadYaw));

    protected Vector3 Nose => ToWorld(OnHead(new(0, -0.02f, 0.24f)));

    protected Vector3 CrownOfHead => OnHead(new(0, 0.135f, 0));

    // ---- Drawing ------------------------------------------------------------------------------------------

    public override void Draw(Renderer renderer)
    {
        if (IsGone) return;
        base.Draw(renderer);
        DrawLeaf(renderer);
        DrawStick(renderer);
        DrawPetal(renderer);
        LoosePetals?.Draw(renderer);
        Smoke.Draw(renderer);
    }

    void DrawLeaf(Renderer renderer)
    {
        // The mesh begins at the stalk; its middle has to be on top of the head.
        var middle = Matrix4x4.CreateTranslation(0, 0, -LeafLength * 0.45f);
        if (LeafInTheAir is { } falling)
        {
            float rock = 0.7f * MathF.Sin(Time * 4);
            _leaf.Draw(renderer, middle * Matrix4x4.CreateScale(Size) * Matrix4x4.CreateRotationZ(rock)
                * Matrix4x4.CreateRotationY(1) * Matrix4x4.CreateTranslation(falling));
            return;
        }
        var top = Animal switch
        {
            LanternDisguise => lantern.OnCap(0),
            KettleDisguise kettle => kettle.Lid,
            _ => CrownOfHead,
        };
        _leaf.Draw(renderer, middle * Matrix4x4.CreateTranslation(top) * Placement);
    }

    void DrawPetal(Renderer renderer)
    {
        if (PetalOnNose is not { } petal) return;
        _petal.Draw(renderer, Matrix4x4.CreateScale(PetalSize) * Matrix4x4.CreateRotationZ(Time * 2.5f)
            * Matrix4x4.CreateTranslation(petal));
    }

    void DrawStick(Renderer renderer)
    {
        var (near, direction) = FindStick();
        direction = Vector3.Normalize(direction);
        foreach (var (spot, color) in Dango.Dumplings(near, direction).Take(DumplingsLeft))
        {
            var place = Matrix4x4.CreateScale(Dango.Radius) * Matrix4x4.CreateTranslation(spot);
            renderer.DrawBall(place, new Vector4(color, 1));
        }
        renderer.DrawRod(near, near + direction * Dango.Length, 0.014f, Dango.StickColor);
    }

    /// <summary>On the plate, in the hand, and later crosswise in the mouth, as one carries a stick.</summary>
    (Vector3 Near, Vector3 Direction) FindStick()
    {
        if (!HasStick) return (dumplings, new Vector3(0.12f, 0, -1));
        if (IsLantern) return (ToWorld(lantern.Hand) - new Vector3(0, 0.12f, 0), new Vector3(0.25f, 1, 0.1f));
        var near = ToWorld(OnHead(new(0.13f, -0.085f, 0.19f)));
        var far = ToWorld(OnHead(new(-1, -0.085f, 0.19f)));
        return (near, far - near);
    }

    /// <summary>All three bodies, not only the one that it happens to be in.</summary>
    public override void Dispose()
    {
        lantern.Dispose();
        RealSelf.Dispose();
        Kettle.Dispose();
        _leaf.Dispose();
        _petal.Dispose();
        LoosePetals?.Dispose();
    }
}
