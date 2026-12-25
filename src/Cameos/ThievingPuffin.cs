using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Species.Families;

namespace Birds3D.Cameos;

/// <summary>
/// A puffin that is furnishing its burrow. Puffins really do collect grass, feathers and whatever else is soft. This
/// one goes on foot, and may come back better dressed.
/// </summary>
public sealed class ThievingPuffin : SoloBird, IDisposable
{
    const float Scale = 0.45f;              // the size of the puffins on their cliff, also when it is not at home
    const float WalkSpeed = 0.55f;          // meters per second; a puffin in a hurry

    readonly Jumper _jumper = new(OnBody);
    readonly Queue<Vector3> _way = new();   // the places that it still has to pass, on foot

    public ThievingPuffin(Stage stage, Random rng) : base(stage, Auks.Puffin, rng, Scale) { }

    public bool WearsJumper { get; private set; }
    public bool IsWalking => _way.Count > 0;
    public Vector3 BillTip => Bird.BillTip;
    public Vector3 Feet => Bird.Position - new Vector3(0, Bird.FootDrop, 0);

    /// <summary>
    /// The barrel shape of a standing puffin with its wings closed, in body lengths, with some room to breathe.
    /// </summary>
    static Vector3 OnBody(float along, float angle)
    {
        float place = float.Lerp(-0.34f, 0.40f, along);                                 // on its axis, tail to neck
        float barrel = MathF.Sqrt(MathF.Max(1 - MathF.Pow((place + 0.02f) / 0.60f, 2), 0));
        float width = 0.375f * barrel;
        float depth = 0.350f * barrel;
        var flying = new Vector3(MathF.Cos(angle) * width, MathF.Sin(angle) * depth, place);
        return Auks.Puffin.Shape.SitUp(flying);
    }

    public void PutOnJumper()
    {
        WearsJumper = true;
        _jumper.Reshape();
    }

    /// <summary>Bows down to pick at something.</summary>
    public void Peck() => Bird.Peck = 1;

    /// <param name="way">One place for its feet after the other. They may lead downhill, as into a burrow.</param>
    public void Walk(params ReadOnlySpan<Vector3> way)
    {
        _way.Clear();
        foreach (var place in way)
            _way.Enqueue(place);
        Bird.HeadYawGoal = 0;
    }

    /// <param name="yaw">In radians; 0 is toward the viewer.</param>
    public void Turn(float yaw) => Bird.SittingYaw = yaw;

    /// <summary>Comes out of a hole: there at once, but in the dark.</summary>
    public void Emerge(Vector3 from, float yaw) => Appear(from, yaw);

    public override void Update(float dt)
    {
        if (!IsHere) return;
        base.Update(dt);
        float distance = 0;
        if (_way.TryPeek(out var goal))
        {
            var toGoal = goal - Feet;
            float left = toGoal.Length();
            Bird.SittingYaw = MathF.Atan2(toGoal.X, toGoal.Z);
            // Turns first, and walks only as far as it is facing the right way.
            var ahead = Vector3.Transform(Vector3.UnitZ, Bird.Rotation);
            float facing = MathF.Max(Vector3.Dot(ahead, toGoal / MathF.Max(left, 1e-4f)), 0);
            // A real puffin has short legs and a long way to go: half slower, half quicker on its feet.
            float speed = WalkSpeed * MathF.Sqrt(Bird.Shrinkage);
            distance = MathF.Min(speed * facing * dt, left);
            if (left < 0.03f) _way.Dequeue();
            else Bird.Position += toGoal / left * distance;
        }
        Bird.WalkShare = Mathematics.EaseToward(Bird.WalkShare, IsWalking ? 1 : 0, rate: 9, dt);
        Bird.StepsWalked += distance / (0.40f * Bird.Size);
    }

    public override void Draw(Renderer renderer)
    {
        base.Draw(renderer);
        if (IsHere && WearsJumper) _jumper.Draw(renderer, Bird.Transform);
    }

    public void Dispose() => _jumper.Dispose();
}
