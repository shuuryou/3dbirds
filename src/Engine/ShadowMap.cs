using System.Numerics;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>
/// Stores depth from the light's viewpoint. Update the light direction every frame around a fixed scene center.
/// At low sun angles, even small discrete rotations cause visible jumps in long shadows.
/// </summary>
public sealed class ShadowMap : IDisposable
{
    public const int Size = 4096;           // pixels
    const float CoveredWidth = 74f;         // meters; things outside have no shadow
    const float SunDistance = 90f;
    const float NearPlane = 1f;
    const float FarPlane = 220f;

    static readonly Vector3 Center = new(0, 3, -4);

    readonly RenderTexture2D _target;

    /// <summary>
    /// Turns a point in the world into a point on the shadow map. In raylib's matrix layout, ready for the shader.
    /// </summary>
    public Matrix4x4 LightMatrix { get; private set; }

    public uint DepthTexture => _target.Depth.Id;

    /// <summary>
    /// A framebuffer is a canvas on the graphics card to draw on instead of the window. Raylib's LoadRenderTexture
    /// makes one with colors; we need only the depth, as a texture that a shader can read, so it is put together here
    /// with rlgl, the thin layer beneath raylib.
    /// </summary>
    public ShadowMap()
    {
        _target.Id = Rlgl.LoadFramebuffer();
        _target.Texture.Width = Size;
        _target.Texture.Height = Size;
        _target.Depth.Id = Rlgl.LoadTextureDepth(Size, Size, false);
        _target.Depth.Width = Size;
        _target.Depth.Height = Size;
        _target.Depth.Mipmaps = 1;

        Rlgl.EnableFramebuffer(_target.Id);
        Rlgl.FramebufferAttach(_target.Id, _target.Depth.Id, FramebufferAttachType.Depth,
            FramebufferAttachTextureType.Texture2D, 0);
        if (!Rlgl.FramebufferComplete(_target.Id))
            throw new InvalidOperationException("Shadow framebuffer is incomplete.");
        Rlgl.DisableFramebuffer();
    }

    /// <summary>Everything drawn between Begin and <see cref="End"/> lands on the shadow map.</summary>
    /// <param name="sunDirection">Of length 1, pointing toward the sun.</param>
    public void Begin(Vector3 sunDirection)
    {
        // The sun is so far away that its rays are parallel. "Orthographic" is a camera without perspective, and for
        // such a camera the field of view is a width in meters instead of an angle.
        var sun = new Camera3D(Center + sunDirection * SunDistance, Center, Vector3.UnitY, CoveredWidth,
            CameraProjection.Orthographic);
        Rlgl.SetClipPlanes(NearPlane, FarPlane);
        Raylib.BeginTextureMode(_target);
        Raylib.ClearBackground(Color.White);
        Raylib.BeginMode3D(sun);
        LightMatrix = Raymath.MatrixMultiply(Rlgl.GetMatrixModelview(), Rlgl.GetMatrixProjection());
    }

    public void End()
    {
        Raylib.EndMode3D();
        Raylib.EndTextureMode();
    }

    /// <summary>Unloading a framebuffer also unloads the depth texture attached to it.</summary>
    public void Dispose() => Rlgl.UnloadFramebuffer(_target.Id);
}
