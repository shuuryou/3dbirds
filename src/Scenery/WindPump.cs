using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The windmill of the American plains: a steel tower with a wheel of many small blades, which pumps up water for the
/// cattle. Many blades turn slowly but pull hard from the start, and a pump needs just that.
/// </summary>
public static class WindPump
{
    const int Blades = 18;
    const float WheelRadius = 1.9f;

    static readonly Vector3 Steel = Hex(0x8C8580);
    static readonly Vector3 Rust = Hex(0x7A4A36);

    /// <param name="yaw">Degrees: 0 turns the wheel toward the viewer, more turns it to the right.</param>
    public static void Add(Stage stage, Vector3 at, float height, float yaw)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1, () =>
        {
            AddTower(mesh, height);
            AddTail(mesh, height);
            AddTank(mesh);
        });

        var wheel = new MeshBuilder();
        AddWheel(wheel);
        var hub = Matrix4x4.CreateTranslation(0, height, 0.55f)
            * Matrix4x4.CreateRotationY(yaw * MathF.PI / 180)
            * Matrix4x4.CreateTranslation(at);
        // The evening wind comes and goes: the wheel never stands still, but it does think about it.
        stage.Props.Add(new Prop(wheel, time =>
            Matrix4x4.CreateRotationZ(-(time * 0.75f + 1.3f * MathF.Sin(time * 0.17f))) * hub));
    }

    static void AddTower(MeshBuilder mesh, float height)
    {
        const float halfFoot = 1.25f;
        const float halfTop = 0.16f;
        const int stories = 5;

        Vector3 Corner(int corner, float share)
        {
            float half = float.Lerp(halfFoot, halfTop, share);
            var (x, z) = corner switch { 0 => (-1, -1), 1 => (1, -1), 2 => (1, 1), _ => (-1, 1) };
            return new Vector3(x * half, share * height, z * half);
        }

        for (int corner = 0; corner < 4; corner++)
        {
            int next = (corner + 1) % 4;
            mesh.Tube(Corner(corner, -0.02f), Corner(corner, 1), 0.055f, 0.045f, 4, Steel);
            for (int story = 0; story < stories; story++)
            {
                float low = story / (float)stories;
                float high = (story + 1f) / stories;
                mesh.Tube(Corner(corner, low), Corner(next, high), 0.022f, 0.022f, 3, Steel, caps: false);
                mesh.Tube(Corner(next, low), Corner(corner, high), 0.022f, 0.022f, 3, Steel, caps: false);
                mesh.Tube(Corner(corner, high), Corner(next, high), 0.03f, 0.03f, 3, Steel, caps: false);
            }
        }
        mesh.Tube(new(0, 0, 0), new(0, height, 0), 0.03f, 0.03f, 4, Rust);            // the pump rod
        mesh.Box(new(0, height * 0.86f, 0), new(1.1f, 0.06f, 1.1f), Rust);            // where the mechanic stands
        mesh.Tube(new(0, height, -0.35f), new(0, height, 0.55f), 0.17f, 0.13f, 8, Rust);
    }

    static void AddTail(MeshBuilder mesh, float height)
    {
        var red = Hex(0x9C3B2C);
        mesh.Tube(new(0, height, -0.3f), new(0, height, -2.6f), 0.035f, 0.035f, 4, Steel);
        mesh.Quad(new(0, height - 0.28f, -1.5f), new(0, height + 0.28f, -1.5f), new(0, height + 0.55f, -2.9f),
            new(0, height - 0.55f, -2.9f), red);
    }

    /// <summary>A low round basin beside the tower, full to the brim, and the pipe that fills it.</summary>
    static void AddTank(MeshBuilder mesh)
    {
        var middle = new Vector3(3.4f, 0, 0.8f);
        mesh.Tube(middle - new Vector3(0, 0.2f, 0), middle + new Vector3(0, 0.75f, 0), 1.6f, 1.6f, 18, Steel);
        mesh.Tube(middle + new Vector3(0, 0.76f, 0), middle + new Vector3(0, 0.77f, 0), 1.48f, 1.48f, 18,
            Hex(0xC98A64));
        mesh.Tube(new(0, 0.95f, 0), new(2.3f, 0.95f, 0.6f), 0.05f, 0.05f, 5, Rust);
    }

    /// <summary>The blades are set at an angle, and two rings hold them.</summary>
    static void AddWheel(MeshBuilder mesh)
    {
        for (int i = 0; i < Blades; i++)
        {
            float angle = i * MathF.Tau / Blades;
            mesh.At(Matrix4x4.CreateRotationZ(angle), () =>
            {
                float inner = WheelRadius * 0.42f;
                mesh.Quad(new(-0.10f, inner, 0.05f), new(0.10f, inner, -0.05f), new(0.24f, WheelRadius, -0.10f),
                    new(-0.24f, WheelRadius, 0.10f), Steel.Jitter(new Random(i), 0.15f));
                if (i % 3 == 0) mesh.Tube(default, new(0, WheelRadius, 0), 0.025f, 0.02f, 3, Rust);
            });
            foreach (float radius in new[] { WheelRadius * 0.45f, WheelRadius * 0.84f })
            {
                var from = new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0) * radius;
                float nextAngle = angle + MathF.Tau / Blades;
                var to = new Vector3(MathF.Cos(nextAngle), MathF.Sin(nextAngle), 0) * radius;
                mesh.Tube(from, to, 0.02f, 0.02f, 3, Rust, caps: false);
            }
        }
        mesh.Tube(new(0, 0, -0.1f), new(0, 0, 0.12f), 0.16f, 0.12f, 8, Rust);
    }
}
