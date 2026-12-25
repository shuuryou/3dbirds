using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Shapeshifter;

/// <summary>A tanuki as nature made it: a dog, on paper. Round, low, and wearing its winter coat until June.</summary>
public sealed class Tanuki : TanukiShape
{
    public Tanuki() => Pose = TanukiPose.Sit;

    protected override void AddBody(MeshBuilder mesh)
    {
        Vector2[] radii =
        [
            new(0.03f, 0.03f), new(0.180f, 0.175f), new(0.245f, 0.235f), new(0.250f, 0.240f),
            new(0.205f, 0.215f), new(0.160f, 0.160f), new(0.08f, 0.08f),
        ];
        mesh.AddLoft(BodySpine(), radii, sides: 18, Vector3.UnitX, (along, up) =>
        {
            float shoulders = SmoothStep(0.52f, 0.64f, along) * SmoothStep(0.86f, 0.74f, along);
            var coat = Mix(Fur, DarkFur, SmoothStep(0.2f, 0.9f, up) * 0.7f);
            return Mix(up < -0.55f ? PaleFur : coat, Black, shoulders * 0.85f);
        });
    }

    protected override void AddHead(MeshBuilder mesh) => mesh.At(Matrix4x4.CreateScale(1.15f), () => AddFace(mesh));
}
