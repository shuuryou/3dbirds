using System.Numerics;
using System.Text.RegularExpressions;
using Birds3D.Engine;
using Birds3D.Species;
using Birds3D.TimeOfDay;

namespace Birds3D.Tools;

/// <summary>Check the vertex layout in ARCHITECTURE.md without opening a graphics context.</summary>
static class VertexLayoutCheck
{
    public static IEnumerable<CheckResult> Run()
    {
        var errors = new List<string>();
        var vertex = ShaderProgram.ReadSource("world.vert");
        var fragment = ShaderProgram.ReadSource("world.frag");
        var prints = ShaderProgram.ReadSource("prints.frag");

        void Expect(string source, string pattern, string message)
        {
            if (!Regex.IsMatch(source, pattern)) errors.Add(message);
        }

        void Constant(string source, string name, int value, string file)
        {
            Expect(source, $@"\bconst\s+int\s+{name}\s*=\s*{value}\s*;", $"{file} expects {name} = {value}");
        }

        foreach (var kind in Enum.GetValues<SurfaceKind>())
        {
            string name = kind.ToString().ToUpperInvariant();
            Constant(fragment, name, (int)kind, "world.frag");
            if (kind != SurfaceKind.Halo) Constant(vertex, name, (int)kind, "world.vert");
        }
        foreach (var shape in Enum.GetValues<PrintShape>())
        {
            // Runner is the final fallback in prints.frag.
            if (shape != PrintShape.Runner)
                Constant(prints, shape.ToString().ToUpperInvariant(), (int)shape, "prints.frag");
        }
        Constant(vertex, "BODY", (int)BirdPart.Body, "world.vert");
        Constant(vertex, "WING", (int)BirdPart.Wing, "world.vert");
        Constant(vertex, "LEFT_LEG", (int)BirdPart.LeftLeg, "world.vert");
        Constant(vertex, "RIGHT_LEG", (int)BirdPart.RightLeg, "world.vert");
        Constant(vertex, "NO_SWITCH", Switchboard.NoSwitch, "world.vert");
        Constant(vertex, "PANE", Switchboard.Pane, "world.vert");
        Expect(vertex, $@"uniform\s+float\s+uSwitches\[{Switchboard.Most}\]", "Switch array size");
        int vectors = FlockBatch.Capacity * FlockBatch.Stride;
        Expect(vertex, $@"uniform\s+vec4\s+uBirds\[{vectors}\]", "Flock array size");
        Expect(vertex, $@"gl_InstanceID\s*\*\s*{FlockBatch.Stride}\s*;", "Flock instance stride");
        CheckPacking(errors);
        CheckPose(errors);
        yield return new(errors.Count == 0, "Shader IDs, instance layout, switch bytes and normal transform", errors);
    }

    static void CheckPacking(List<string> errors)
    {
        var mesh = new MeshBuilder { Transform = Matrix4x4.CreateScale(2, 1, 0.5f) };
        var normal = mesh.ToWorldNormal(new Vector3(1, 0, 1));
        var tangent = Vector3.TransformNormal(new Vector3(1, 0, -1), mesh.Transform);
        if (!(MathF.Abs(Vector3.Dot(normal, tangent)) < 1e-5f && MathF.Abs(normal.Length() - 1) < 1e-5f))
            errors.Add("Scaled normal must be unit length and perpendicular to the transformed surface");
        mesh.Raw(default, default, Vector3.One, default);
        mesh.Switch = new LightSwitch(Switchboard.Most - 1, new LightHours());
        mesh.Raw(default, default, Vector3.One, default);
        mesh.IsPane = true;
        mesh.Raw(default, default, Vector3.One, default);
        if (mesh.PackedColor(0).A != 255 || mesh.PackedColor(1).A != 126 || mesh.PackedColor(2).A != 254)
            errors.Add("Incorrect alpha byte for unlit, switched or pane vertices");
    }

    // A horizontal patch unfolds into a vertical one. Distinct axes expose swapped normal components.
    static void CheckPose(List<string> errors)
    {
        var patch = new PosedMesh(BirdDetail.Coarse);
        patch.Sheet(1, 1, (row, column) => new PosedPoint(
            new Vector3(row, 0, column), new Vector3(row, column, 2), 0.75f),
            (_, _) => Vector3.One, isTube: false, part: BirdPart.LeftLeg);
        var mesh = patch.Vertices;
        if (mesh.VertexCount != 6 || mesh.Positions[0] != Vector3.Zero || mesh.Normals[0] != new Vector3(0, 0, 2)
            || mesh.Extras[0] != new Vector2(2, 0.75f) || mesh.Tangents[0] != new Vector4(0, -1, 0, 1)
            || mesh.MoreExtras[0] != Vector2.Zero)
            errors.Add("Perched and flying vertex data do not match the bird shader layout");
        mesh.Clear();
        if (mesh.Tangents.Count != 0 || mesh.MoreExtras.Count != 0)
            errors.Add("Reusing a mesh retained old animation attributes");
    }

    public static List<string> CheckBird(BirdModel model)
    {
        var errors = new List<string>();
        CheckStreams(model.Mesh, "near", errors);
        CheckStreams(model.FarMesh, "far", errors);
        if (model.Feeding is { } feeding)
        {
            CheckStreams(feeding.Mesh, "feeding near", errors);
            CheckStreams(feeding.FarMesh, "feeding far", errors);
        }
        return errors;
    }

    static void CheckStreams(MeshBuilder mesh, string pose, List<string> errors)
    {
        int count = mesh.VertexCount;
        if (count == 0 || count % 3 != 0 || mesh.Normals.Count != count || mesh.Colors.Count != count
            || mesh.Extras.Count != count || mesh.Tangents.Count != count || mesh.MoreExtras.Count != count)
        {
            errors.Add($"{pose} has incomplete vertex streams");
            return;
        }
        for (int i = 0; i < count; i++)
        {
            float part = mesh.Extras[i].X;
            float follow = mesh.Extras[i].Y;
            var tangent = mesh.Tangents[i];
            var flying = new Vector3(mesh.MoreExtras[i], tangent.W);
            if (float.IsFinite(mesh.Positions[i].LengthSquared()) && float.IsFinite(mesh.Normals[i].LengthSquared())
                && part == (int)part && Enum.IsDefined((BirdPart)(int)part) && float.IsFinite(follow)
                && float.IsFinite(tangent.LengthSquared()) && float.IsFinite(flying.LengthSquared())
                && mesh.PackedColor(i).A == Switchboard.NoSwitch) continue;
            errors.Add($"{pose} vertex {i} has invalid animation attributes or color alpha");
            return;
        }
    }
}
