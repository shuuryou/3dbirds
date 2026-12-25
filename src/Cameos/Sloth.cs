using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// A three-toed sloth, hanging from whatever its claws are hooked around. Nothing here carries the body: it is simply
/// always below the middle of the four claws. So to make it climb, move one paw at a time, and the rest follows.
/// Everything is in meters and in the world itself; +X is ahead. Built anew every frame, see <see
/// cref="FlexibleMesh"/>.
/// </summary>
public sealed class Sloth(float size) : IDisposable
{
    /// <summary>In meters per unit of all lengths here. Usually twice as long as in real life, for the smile.</summary>
    public const float UsualSize = 0.9f;
    const float RealSize = 0.45f;

    public static Sloth For(Stage stage) => new(stage.HasRealSizes ? RealSize : UsualSize);

    /// <summary>1, or less if it has its real size; for the distances from claw to claw.</summary>
    public float Shrinkage => size / UsualSize;

    /// <summary>Where the open hand hangs below the grip, in the middle of a move.</summary>
    public Vector3 OpenHand => new Vector3(0.05f, -0.20f, 0.10f) * size;

    public static readonly Vector3 Fur = Hex(0x675B4F);
    public static readonly Vector3 PaleFur = Hex(0x877C6D);
    public static readonly Vector3 DarkFur = Hex(0x453A31);
    static readonly Vector3 Algae = Hex(0x5F6E35);       // it moves so little that something green grows on it
    static readonly Vector3 Claw = Hex(0xD9CBA6);

    /// <summary>
    /// One hand or foot. Grip is where it holds on. Free says how far it has let go: 0 has its claws hooked around the
    /// liana, 1 is an open hand at the place <see cref="Hand"/>.
    /// </summary>
    public sealed class Paw
    {
        public Vector3 Grip;
        public Vector3 Hand;
        public float Free;

        public Vector3 Place => Vector3.Lerp(Grip, Hand, Free);
    }

    const float HeadSize = 1.22f;           // a bit more than nature gave it, so that we can see it smile

    readonly FlexibleMesh _mesh = new();
    float _breath;

    // ---- What the script sets -----------------------------------------------------------------------------

    /// <summary>Near is on the side of the viewer. The order in which it uses them, too.</summary>
    public Paw NearHand { get; } = new();
    public Paw FarFoot { get; } = new();
    public Paw FarHand { get; } = new();
    public Paw NearFoot { get; } = new();

    /// <summary>1 is rolled up asleep, 0 hangs at full length.</summary>
    public float Curl { get; set; } = 1;

    /// <summary>Radians: 0 looks at the viewer, a quarter turn looks ahead, half a turn hides the face.</summary>
    public float HeadYaw { get; set; } = MathF.PI;
    public float HeadPitch { get; set; }
    public float HeadRoll { get; set; }

    /// <summary>0 is how every sloth looks, which is already a smile. 1 is a smile.</summary>
    public float Smile { get; set; }

    /// <summary>1 is normal, 0 is shut, 1.4 is astonishment at its wildest.</summary>
    public float EyesOpen { get; set; } = 1;

    // ---- Where things are ---------------------------------------------------------------------------------

    Vector3 Middle
    {
        get
        {
            var sum = NearHand.Grip + FarHand.Grip + NearFoot.Grip + FarFoot.Grip;
            float hang = float.Lerp(0.98f, 0.62f, Curl);
            return sum / 4 - new Vector3(0, hang * size, 0);
        }
    }

    /// <summary>From lengths on a sloth of size 1, around the middle of its body, to a place in the world.</summary>
    Vector3 At(float ahead, float up, float near = 0) => Middle + new Vector3(ahead, up, near) * size;

    Vector3 Hips => At(float.Lerp(-0.36f, -0.20f, Curl), float.Lerp(0.02f, 0.05f, Curl));
    public Vector3 Shoulders => At(float.Lerp(0.34f, 0.20f, Curl), float.Lerp(0.02f, 0.05f, Curl));
    public Vector3 Head => At(float.Lerp(0.66f, 0.16f, Curl), float.Lerp(0.24f, 0.26f, Curl), 0.05f);

    /// <summary>Call after changing any of the above, once per frame.</summary>
    public void Update(float dt)
    {
        _breath = (_breath + dt / 5.5f) % 1;            // eleven breaths a minute
        _mesh.Reshape(Build);
    }

    public void Draw(Renderer renderer) => _mesh.Draw(renderer, Matrix4x4.Identity);

    public void Dispose() => _mesh.Dispose();

    // ---- Body ---------------------------------------------------------------------------------------------

    void Build(MeshBuilder mesh)
    {
        AddBody(mesh);
        AddLimb(mesh, NearHand, isArm: true, near: 1);
        AddLimb(mesh, FarHand, isArm: true, near: -1);
        AddLimb(mesh, NearFoot, isArm: false, near: 1);
        AddLimb(mesh, FarFoot, isArm: false, near: -1);
        var turn = Matrix4x4.CreateFromYawPitchRoll(HeadYaw, HeadPitch, HeadRoll);
        var place = Matrix4x4.CreateScale(size * HeadSize) * turn * Matrix4x4.CreateTranslation(Head);
        mesh.At(place, () => SlothHead.Add(mesh, Smile, EyesOpen));
    }

    void AddBody(MeshBuilder mesh)
    {
        // It hangs like a hammock: the back is at the bottom.
        float sag = float.Lerp(-0.13f, -0.08f, Curl);
        Vector3[] spine =
        [
            Hips + (Hips - Shoulders) * 0.26f + new Vector3(0, 0.10f, 0) * size, Hips, At(0, sag), Shoulders,
            Vector3.Lerp(Shoulders, Head, 0.55f), Head,
        ];
        float breath = 1 + 0.022f * MathF.Sin(_breath * MathF.Tau);
        float round = float.Lerp(0.27f, 0.33f, Curl) * breath;
        Vector2[] radii =
        [
            new(0.05f, 0.05f), new(round * 0.88f, round * 0.86f), new(round, round), new(round * 0.84f, round * 0.84f),
            new(0.17f, 0.17f), new(0.03f, 0.03f),
        ];
        for (int i = 0; i < radii.Length; i++)
            radii[i] *= size;
        mesh.AddLoft(spine, radii, sides: 15, Vector3.UnitZ, FurColor);
        AddShaggyCoat(mesh, spine, radii, strands: 330, length: 0.17f);
    }

    /// <summary>Up is 1 along the back, although that hangs underneath: a sloth is always the other way up.</summary>
    static Vector3 FurColor(float along, float up)
    {
        float streaks = Noise(along * 26, up * 5 + 3);
        var fur = Mix(DarkFur, PaleFur, 0.15f + 0.75f * streaks);
        return Mix(fur, Algae, 0.55f * SmoothStep(0.1f, 0.9f, up));
    }

    /// <summary>
    /// Fur that is seen against the sky needs an outline of loose hair. Every strand is one thin triangle that starts
    /// on the skin and hangs down. The places come from the golden angle and not from chance, so they are the same in
    /// every frame and the coat does not boil.
    /// </summary>
    void AddShaggyCoat(MeshBuilder mesh, Vector3[] spine, Vector2[] radii, int strands, float length,
        float start = 0.03f)
    {
        int last = spine.Length - 1;
        for (int i = 0; i < strands; i++)
        {
            float along = float.Lerp(start, 0.95f, (i + 0.5f) / strands);
            float place = along * last;
            float angle = i * 2.4f;
            var ahead = Vector3.Normalize(PointOnCurve(spine, place + 0.1f) - PointOnCurve(spine, place - 0.1f));
            var up = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, ahead));
            int index = Math.Min((int)place, last - 1);
            float radius = Vector2.Lerp(radii[index], radii[index + 1], SmoothStep(0, 1, place - index)).X;

            var outward = Vector3.UnitZ * MathF.Cos(angle) + up * MathF.Sin(angle);
            var root = PointOnCurve(spine, place) + outward * radius * 0.96f;
            float reach = length * size * (0.65f + 0.7f * Noise(i * 0.77f, 4));
            var tip = root + (outward * 0.45f - Vector3.UnitY * 0.8f - ahead * 0.25f) * reach;
            var half = ahead * 0.028f * size;
            var color = FurColor(along, MathF.Sin(angle)) * (0.82f + 0.36f * Noise(i * 1.7f, 9));
            // The hair takes its light from the skin it grows on, or every strand would be a dark stripe.
            mesh.Raw(root - half, outward, color, default);
            mesh.Raw(root + half, outward, color, default);
            mesh.Raw(tip, outward, color * 1.15f, default);
        }
    }

    // ---- Limbs --------------------------------------------------------------------------------------------

    /// <summary>From the place that a paw holds on to, to its wrist.</summary>
    Vector3 AtHook(int near) => new Vector3(0, -0.07f, near * 0.09f) * size;

    /// <param name="near">1 on the side of the viewer, -1 on the other side.</param>
    void AddLimb(MeshBuilder mesh, Paw paw, bool isArm, int near)
    {
        var joint = (isArm ? Shoulders : Hips) + new Vector3(0, 0.03f, near * 0.15f) * size;
        // Hooked on, the wrist is beside and just below the liana.
        var wrist = paw.Place + AtHook(near) * (1 - paw.Free);
        float upper = (isArm ? 0.50f : 0.42f) * size;
        float lower = (isArm ? 0.52f : 0.42f) * size;
        // Elbows point down and to the outside, knees back and to the outside.
        var bend = isArm ? new Vector3(0.45f, -0.5f, near * 0.7f) : new Vector3(-0.6f, -0.2f, near * 0.7f);
        var elbow = FindJoint(joint, wrist, upper, lower, bend);

        // It begins as a point deep inside the body and is at full width when it comes out: a round shoulder. The
        // other end is a round hand.
        var socket = joint - new Vector3(0, 0.10f, near * 0.07f) * size;
        var forearm = Vector3.Normalize(wrist - elbow);
        Vector3[] spine =
        [
            socket, joint, Vector3.Lerp(joint, elbow, 0.5f), elbow, Vector3.Lerp(elbow, wrist, 0.55f), wrist,
            wrist + forearm * 0.05f * size,
        ];
        float[] thickness = [0.02f, 0.115f, 0.115f, 0.095f, 0.088f, 0.062f, 0.02f];
        Vector2[] radii = [.. thickness.Select(radius => new Vector2(radius * size))];
        // The colors are those of a body lying down, so on a limb "up" stays in the middle: no algae.
        mesh.AddLoft(spine, radii, sides: 8, Vector3.UnitZ, (along, up) => FurColor(along + near, 0.3f + 0.2f * up));
        // Not at the shoulder, or its hair would come out through the skin of the body.
        AddShaggyCoat(mesh, spine, radii, strands: 40, length: 0.12f, start: 0.35f);
        AddClaws(mesh, paw, wrist, forearm, near);
    }

    /// <summary>Three claws as long as fingers: hooked over the liana, or open and pointing with the arm.</summary>
    void AddClaws(MeshBuilder mesh, Paw paw, Vector3 wrist, Vector3 forearm, int near)
    {
        // Where the hand would hold on. It goes along with the wrist as soon as that lets go.
        var hold = wrist - AtHook(near) * (1 - paw.Free);
        var sideways = Vector3.Normalize(Vector3.Cross(forearm, Vector3.UnitZ) + new Vector3(0.01f, 0, 0));
        for (int i = -1; i <= 1; i++)
        {
            // They go over the top at a slant, so that we see them curve.
            Vector3 Hooked(float up, float across, float ahead, float spread = 0.055f) =>
                hold + new Vector3(i * spread + ahead, up, near * across) * size;
            Vector3 Open(float reach, float curve) =>
                wrist + (forearm * reach + sideways * (i * (0.035f + 0.22f * reach)) + Vector3.UnitZ * curve) * size;

            Vector3[] claw =
            [
                Vector3.Lerp(Hooked(-0.07f, 0.09f, 0, spread: 0.035f), Open(0, 0), paw.Free),
                Vector3.Lerp(Hooked(0.04f, 0.115f, 0.005f), Open(0.07f, 0.02f), paw.Free),
                Vector3.Lerp(Hooked(0.125f, 0.02f, 0.04f), Open(0.14f, 0.03f), paw.Free),
                Vector3.Lerp(Hooked(0.07f, -0.10f, 0.055f), Open(0.20f, 0.02f), paw.Free),
                Vector3.Lerp(Hooked(-0.04f, -0.105f, 0.03f), Open(0.25f, 0.01f), paw.Free),
            ];
            float[] thickness = [0.026f, 0.024f, 0.021f, 0.016f, 0.004f];
            Vector2[] radii = [.. thickness.Select(radius => new Vector2(radius * size))];
            mesh.AddLoft(claw, radii, sides: 4, Vector3.UnitX, (along, _) => Claw * (0.85f + 0.15f * along));
        }
    }
}
