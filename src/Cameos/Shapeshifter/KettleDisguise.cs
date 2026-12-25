using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;

namespace Birds3D.Cameos.Shapeshifter;

/// <summary>
/// A tea kettle, more or less. There is a famous story in which a tanuki turns into one, does not get any further than
/// this, and has a splendid career in the circus.
/// </summary>
public sealed class KettleDisguise : TanukiShape
{
    const float KettleScale = 0.92f / Trickster.Size;       // as large as the real one next to it

    public KettleDisguise() => Pose = TanukiPose.KettleStand;

    /// <summary>On the lid, where the leaf goes.</summary>
    public Vector3 Lid => new(0, Pose.HipHeight - 0.09f + 0.69f * KettleScale, 0);

    protected override void AddBody(MeshBuilder mesh)
    {
        mesh.At(new Vector3(0, Pose.HipHeight - 0.09f, 0), yawDegrees: 0, KettleScale, () => TeaKettle.Add(mesh));
        // A neck, so that the head is not left behind.
        mesh.AddLoft([new(0, Head.Y - 0.08f, 0.2f), Vector3.Lerp(new(0, Head.Y - 0.08f, 0.2f), Head, 0.6f), Head],
            [new(0.13f), new(0.13f), new(0.10f)], sides: 12, Vector3.UnitX, (_, _) => Fur);
    }

    protected override void AddHead(MeshBuilder mesh) => mesh.At(Matrix4x4.CreateScale(1.12f), () => AddFace(mesh));
}
