using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos;

/// <summary>
/// The skeleton that a cat, a fox, a sheep and even a moose share, able to take any <see cref="AnimalPose"/>. It
/// decides where the bones are; the animals themselves say how thick everything is and what color. They face +Z with
/// the ground at height 0, in animal units; about 0.6 from hip to shoulder. The whole animal is built anew every
/// frame, see <see cref="FlexibleMesh"/>.
/// </summary>
public abstract class FourLegged : IDisposable
{
    const float ShareOnGround = 0.62f;      // of each step; the rest of the time that paw is in the air
    const float UsualLift = 0.16f;

    readonly FlexibleMesh _mesh = new();

    /// <summary>Lengths of the bones, from the top down. The front legs have an elbow instead of a knee.</summary>
    protected readonly record struct Bones(float Thigh, float Shin, float UpperArm, float Forearm);

    protected abstract Bones Legs { get; }

    /// <summary>
    /// How much later a front paw lands than the hind paw on the same side, as a share of the whole cycle. 0.75 is a
    /// walk, one paw after the other; 0.5 is a trot, in which the paws land in pairs across the body.
    /// </summary>
    protected virtual float FrontPawDelay => 0.75f;

    // ---- What the script sets ------------------------------------------------------------------------------
    public AnimalPose Pose { get; set; }

    /// <summary>Runs from 0 to 1 through one cycle of the four legs.</summary>
    public float StepPhase { get; set; }

    /// <summary>Radians; positive is to its left.</summary>
    public float HeadYaw { get; set; }

    /// <summary>Radians on top of the pitch of the pose; positive is down.</summary>
    public float ExtraHeadPitch { get; set; }

    /// <summary>Radians; the head tilted toward a shoulder.</summary>
    public float HeadRoll { get; set; }

    /// <summary>The hindquarters, sideways.</summary>
    public float HipShift { get; set; }

    /// <summary>Radians that the tail is bent aside at each joint, on top of the pose.</summary>
    public float TailSwing { get; set; }

    /// <summary>
    /// A front paw that is needed elsewhere: which one (-1 right, 1 left), where, and how much it is there (0..1).
    /// </summary>
    public int BusySide { get; set; } = 1;
    public Vector3 BusyPaw { get; set; }
    public float BusyShare { get; set; }

    /// <summary>How high a paw is lifted in a step, as a share of the length of that step. More is a parade.</summary>
    public float StepLift { get; set; } = UsualLift;

    readonly Vector3[] _pawShift = new Vector3[4];
    readonly Vector3[] _paws = new Vector3[4];

    /// <summary>Holds one paw somewhere else than the pose wants it, for whoever stands on fewer than four.</summary>
    /// <param name="side">-1 right, 1 left.</param>
    public void ShiftPaw(int side, bool isFront, Vector3 shift) => _pawShift[PawNumber(side, isFront)] = shift;

    static int PawNumber(int side, bool isFront) => (side > 0 ? 1 : 0) + (isFront ? 2 : 0);

    protected Vector3 Hip => new(HipShift, Pose.HipHeight, -Pose.Length / 2);
    protected Vector3 Shoulder => new(0, Pose.ShoulderHeight, Pose.Length / 2);
    public Vector3 Head => Shoulder + new Vector3(0, Pose.HeadUp, Pose.HeadForward);

    // ---- What it leaves in the snow ------------------------------------------------------------------------

    /// <summary>Paws, and for whoever is not quite an animal, anything else that it stands on.</summary>
    public virtual int SoleCount => _paws.Length;

    /// <summary>
    /// Where the middle of a sole is, since the last <see cref="Reshape"/>, and what it leaves there. In animal units.
    /// </summary>
    public virtual (PrintShape Shape, Vector3 Place, float Size) Sole(int number)
    {
        var middle = new Vector3(0, 0, 0.035f);     // the paw is where the ankle meets it
        return (PawPrint.Shape, _paws[number] + middle, PawPrint.Size);
    }

    /// <summary>The print of one paw, and its length in animal units.</summary>
    protected abstract (PrintShape Shape, float Size) PawPrint { get; }

    /// <summary>Where the last joint of the tail is, since the last <see cref="Reshape"/>.</summary>
    public Vector3 TailTip { get; private set; }

    /// <summary>Call after changing any of the above, once per frame.</summary>
    public void Reshape() => _mesh.Reshape(Build);

    public void Draw(Renderer renderer, Matrix4x4 place) => _mesh.Draw(renderer, place);

    public void Dispose() => _mesh.Dispose();

    void Build(MeshBuilder mesh)
    {
        AddBody(mesh);
        AddTail(mesh);
        foreach (int side in new[] { -1, 1 })
        {
            AddLeg(mesh, HindLeg(side), isFront: false);
            AddLeg(mesh, FrontLeg(side), isFront: true);
        }
        var turn = Matrix4x4.CreateFromYawPitchRoll(HeadYaw, Pose.HeadPitch + ExtraHeadPitch, HeadRoll);
        mesh.At(turn * Matrix4x4.CreateTranslation(Head), () => AddHead(mesh));
    }

    // ---- What makes it a cat or a fox ----------------------------------------------------------------------

    protected abstract void AddBody(MeshBuilder mesh);
    protected abstract void AddTail(MeshBuilder mesh);

    /// <param name="spine">Seven points from the hip or shoulder down to the toes.</param>
    protected abstract void AddLeg(MeshBuilder mesh, Vector3[] spine, bool isFront);

    /// <summary>Around its own middle, looking along +Z.</summary>
    protected abstract void AddHead(MeshBuilder mesh);

    // ---- Bones ---------------------------------------------------------------------------------------------

    /// <summary>Seven points from the root of the tail to the middle of the head.</summary>
    protected Vector3[] BodySpine()
    {
        var back = Vector3.Normalize(Hip - Shoulder);
        var middle = (Hip + Shoulder) / 2 + new Vector3(0, Pose.Arch, 0);
        var neck = Vector3.Lerp(Shoulder, Head, 0.55f);
        return
        [
            Hip + back * 0.13f - new Vector3(0, 0.03f, 0), Hip + back * 0.06f, Hip - back * 0.08f,
            middle, Shoulder + back * 0.05f, neck, Head,
        ];
    }

    /// <summary>
    /// A chain: every joint starts where the last one ended and adds its own bend. Wherever the chain would go
    /// through the ground, it lies on it.
    /// </summary>
    protected Vector3[] TailSpine(int joints, float jointLength, float thickness)
    {
        var spine = new Vector3[joints];
        var point = Hip + Vector3.Normalize(Hip - Shoulder) * 0.08f + new Vector3(0, 0.03f, 0);
        for (int i = 0; i < joints; i++)
        {
            spine[i] = point;
            float rise = Pose.TailRise + Pose.TailCurl * i;
            float aside = (Pose.TailTurn + TailSwing) * i;
            point += jointLength * new Vector3(
                MathF.Sin(aside) * MathF.Cos(rise),
                MathF.Sin(rise),
                -MathF.Cos(aside) * MathF.Cos(rise));
            point.Y = MathF.Max(point.Y, thickness);
        }
        TailTip = spine[^1];
        return spine;
    }

    /// <summary>
    /// Where a paw is within its step, relative to where it stands at rest. On the ground it moves back exactly as
    /// fast as the animal moves forward, so it stays put on the grass; then it swings to the front through the air.
    /// </summary>
    Vector3 Step(float phase)
    {
        phase -= MathF.Floor(phase);
        float reach = ShareOnGround * Pose.StepLength;
        if (phase < ShareOnGround) return new Vector3(0, 0, reach * (0.5f - phase / ShareOnGround));

        float swing = (phase - ShareOnGround) / (1 - ShareOnGround);
        float height = StepLift * Pose.StepLength * MathF.Sin(swing * MathF.PI);
        return new Vector3(0, height, reach * (SmoothStep(0, 1, swing) - 0.5f));
    }

    /// <summary>Left and right take turns, and the front paws follow the hind paws.</summary>
    float PhaseOffset(int side, bool isFront) => (side == 1 ? 0 : 0.5f) + (isFront ? FrontPawDelay : 0);

    /// <summary>How high the front paw on this side is off the ground because of its step.</summary>
    public float StepHeight(int side) => Step(StepPhase + PhaseOffset(side, isFront: true)).Y;

    Vector3[] HindLeg(int side)
    {
        var joint = Hip + new Vector3(side * 0.065f, -0.03f, 0.02f);
        var paw = new Vector3(side * 0.085f, Pose.HindPawLift, Hip.Z + Pose.HindPawForward)
            + Step(StepPhase + PhaseOffset(side, isFront: false)) + _pawShift[PawNumber(side, isFront: false)];
        _paws[PawNumber(side, isFront: false)] = paw;
        // What looks like a knee that bends the wrong way is the heel; cats and foxes stand on their toes.
        var heel = paw + Vector3.Lerp(new(0, 0.04f, -0.15f), new(0, 0.13f, -0.075f), Pose.HeelUp);
        float kneeUp = 0.2f + 1.3f * (1 - Pose.HeelUp);         // sitting, the knees stick up beside the belly
        var knee = FindJoint(joint, heel, Legs.Thigh, Legs.Shin, bendToward: new(side * 0.25f, kneeUp, 1));
        return
        [
            joint + Vector3.Normalize(joint - knee) * 0.06f, Vector3.Lerp(joint, knee, 0.35f), knee, heel,
            paw + new Vector3(0, 0.032f, -0.01f), paw + new Vector3(0, 0.030f, 0.045f),
            paw + new Vector3(0, 0.020f, 0.085f),
        ];
    }

    Vector3[] FrontLeg(int side)
    {
        var joint = Shoulder + new Vector3(side * 0.060f, -0.035f, 0);
        var paw = new Vector3(side * 0.060f, Pose.FrontPawLift, Shoulder.Z + Pose.FrontPawForward)
            + Step(StepPhase + PhaseOffset(side, isFront: true)) + _pawShift[PawNumber(side, isFront: true)];
        if (side == BusySide) paw = Vector3.Lerp(paw, BusyPaw, BusyShare);
        _paws[PawNumber(side, isFront: true)] = paw;
        var wrist = paw + new Vector3(0, 0.05f, -0.01f);
        var elbow = FindJoint(joint, wrist, Legs.UpperArm, Legs.Forearm, bendToward: new(side * 0.15f, 0, -1));
        return
        [
            joint + Vector3.Normalize(joint - elbow) * 0.05f, Vector3.Lerp(joint, elbow, 0.35f), elbow,
            Vector3.Lerp(elbow, wrist, 0.6f), wrist, paw + new Vector3(0, 0.030f, 0.035f),
            paw + new Vector3(0, 0.020f, 0.075f),
        ];
    }
}
