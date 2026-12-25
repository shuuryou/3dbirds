using System.Numerics;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>Owns a raylib shader and material and caches uniform locations for repeated draws.</summary>
public sealed class ShaderProgram : IDisposable
{
    readonly Shader _shader;
    readonly Dictionary<string, int> _locations = [];

    /// <summary>Default raylib material bound to this shader.</summary>
    public Material Material { get; }

    /// <param name="probe">The name of a uniform the shader must have, to find out whether it compiled.</param>
    public ShaderProgram(string vertexSource, string fragmentSource, string probe)
    {
        _shader = Raylib.LoadShaderFromMemory(vertexSource, fragmentSource);
        // If a compile fails, raylib quietly falls back to its built-in shader, which would look like a blank world.
        if (Raylib.GetShaderLocation(_shader, probe) < 0)
            throw new GraphicsException($"Shader failed to compile ({probe}).\n{RaylibWindow.Diagnostics}");

        var material = Raylib.LoadMaterialDefault();
        material.Shader = _shader;
        Material = material;
    }

    /// <summary>Reads a file from the Shaders folder.</summary>
    public static string ReadSource(string fileName)
    {
        using var stream = typeof(ShaderProgram).Assembly.GetManifestResourceStream(fileName)
            ?? throw new FileNotFoundException("Shader is missing from the program.", fileName);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public void Set(string name, float value) =>
        Raylib.SetShaderValue(_shader, Location(name), value, ShaderUniformDataType.Float);

    public void Set(string name, int value) =>
        Raylib.SetShaderValue(_shader, Location(name), value, ShaderUniformDataType.Int);

    public void Set(string name, Vector2 value) =>
        Raylib.SetShaderValue(_shader, Location(name), value, ShaderUniformDataType.Vec2);

    public void Set(string name, Vector3 value) =>
        Raylib.SetShaderValue(_shader, Location(name), value, ShaderUniformDataType.Vec3);

    public void Set(string name, Vector4 value) =>
        Raylib.SetShaderValue(_shader, Location(name), value, ShaderUniformDataType.Vec4);

    /// <summary>A whole array at once. It goes by the name of its first element.</summary>
    public void Set(string name, float[] values) =>
        Raylib.SetShaderValueV<float>(_shader, Location(name), values, ShaderUniformDataType.Float, values.Length);

    public void SetVectors(string name, Vector4[] values, int count) =>
        Raylib.SetShaderValueV<Vector4>(_shader, Location(name), values, ShaderUniformDataType.Vec4, count);

    public void Enable() => Rlgl.EnableShader(_shader.Id);

    /// <summary>Expects raylib's matrix layout; see <see cref="Renderer.Draw"/>.</summary>
    public void SetRaylibMatrix(string name, Matrix4x4 value) =>
        Raylib.SetShaderValueMatrix(_shader, Location(name), value);

    /// <summary>
    /// Shaders do not hold textures. The card has numbered slots; a texture is put in a slot, and the shader is told
    /// the number.
    /// </summary>
    public unsafe void SetTexture(string name, uint textureId, int slot)
    {
        Rlgl.EnableShader(_shader.Id);
        Rlgl.ActiveTextureSlot(slot);
        Rlgl.EnableTexture(textureId);
        Rlgl.SetUniform(Location(name), &slot, (int)ShaderUniformDataType.Int, 1);
    }

    /// <summary>Cache uniform locations per linked program.</summary>
    int Location(string name)
    {
        if (!_locations.TryGetValue(name, out int location))
        {
            location = Raylib.GetShaderLocation(_shader, name);
            _locations[name] = location;
        }
        return location;
    }

    /// <summary>Unloading a material also unloads the shader inside it.</summary>
    public void Dispose() => Raylib.UnloadMaterial(Material);
}
