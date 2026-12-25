using System.Numerics;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>
/// Renders a camera reflected across the water plane. The water shader distorts the result to simulate waves.
/// </summary>
public sealed class WaterMirror : IDisposable
{
    /// <summary>The waves blur it anyway, so half the size of the window is enough, and four times cheaper.</summary>
    const int Shrink = 2;

    RenderTexture2D _target;

    public uint Texture => _target.Texture.Id;

    /// <summary>Everything drawn between Begin and <see cref="End"/> lands in the mirror. Returns its camera.</summary>
    public Camera3D Begin(Camera3D camera, Water water, int width, int height)
    {
        Resize(width / Shrink, height / Shrink);
        // "Up" stays up, so the picture comes out upside down compared with a reflection. The shader turns it over.
        camera.Position.Y = 2 * water.Level - camera.Position.Y;
        camera.Target.Y = 2 * water.Level - camera.Target.Y;
        Raylib.BeginTextureMode(_target);
        Raylib.ClearBackground(Color.Blank);        // transparent: where nothing is drawn, the shader puts the sky
        Raylib.BeginMode3D(camera);
        if (water.Area is var (back, front)) SkipWhatNobodySees(camera, water, back, front);
        return camera;
    }

    /// <summary>
    /// A pond fills only a small part of the screen, and the rest of the mirror is never looked at. The scissor test
    /// tells the graphics card to leave everything outside a rectangle alone, which is a good deal of work saved.
    /// </summary>
    void SkipWhatNobodySees(Camera3D camera, Water water, Vector2 back, Vector2 front)
    {
        var (width, height) = (_target.Texture.Width, _target.Texture.Height);
        var forward = Vector3.Normalize(camera.Target - camera.Position);
        var low = new Vector2(float.MaxValue);
        var high = new Vector2(float.MinValue);
        foreach (var (x, z) in new[] { (back.X, back.Y), (front.X, back.Y), (back.X, front.Y), (front.X, front.Y) })
        {
            var corner = new Vector3(x, water.Level, z);
            // Behind the eye there is no place on the screen: then draw it all.
            if (Vector3.Dot(corner - camera.Position, forward) < 1) return;
            var place = Raylib.GetWorldToScreenEx(corner, camera, width, height);
            low = Vector2.Min(low, place);
            high = Vector2.Max(high, place);
        }
        // The waves look a little to the side, see reflectWorld in world.frag. This is the furthest they can.
        float steepestWave = 0.39f * water.Chop + 0.2f * water.Rain;
        var margin = new Vector2(width * (0.02f + 0.25f * steepestWave), height * (0.04f + 1.1f * steepestWave));
        low = Vector2.Max(low - margin, Vector2.Zero);
        high = Vector2.Min(high + margin, new Vector2(width, height));
        if (low.X >= high.X || low.Y >= high.Y) return;

        // Raylib counts from the top of the picture, OpenGL from the bottom.
        Rlgl.EnableScissorTest();
        Rlgl.Scissor((int)low.X, (int)(height - high.Y), (int)(high.X - low.X) + 1, (int)(high.Y - low.Y) + 1);
    }

    public void End()
    {
        Raylib.EndMode3D();
        Rlgl.DisableScissorTest();
        Raylib.EndTextureMode();
    }

    /// <summary>
    /// Like Raylib.LoadRenderTexture, but with 16 bits per color instead of 8. An ordinary picture ends at white; this
    /// one can remember that a lit window is five times brighter, and that is what makes it glitter in the water.
    /// </summary>
    unsafe void Resize(int width, int height)
    {
        width = Math.Max(width, 1);
        height = Math.Max(height, 1);
        if (_target.Texture.Width == width && _target.Texture.Height == height) return;
        Dispose();

        _target.Id = Rlgl.LoadFramebuffer();
        _target.Texture = new Texture2D
        {
            Id = Rlgl.LoadTexture(null, width, height, PixelFormat.UncompressedR16G16B16A16, 1),
            Width = width,
            Height = height,
            Mipmaps = 1,
            Format = PixelFormat.UncompressedR16G16B16A16,
        };
        _target.Depth.Id = Rlgl.LoadTextureDepth(width, height, useRenderBuffer: true);
        _target.Depth.Width = width;
        _target.Depth.Height = height;
        _target.Depth.Mipmaps = 1;

        Rlgl.EnableFramebuffer(_target.Id);
        Rlgl.FramebufferAttach(_target.Id, _target.Texture.Id, FramebufferAttachType.ColorChannel0,
            FramebufferAttachTextureType.Texture2D, 0);
        Rlgl.FramebufferAttach(_target.Id, _target.Depth.Id, FramebufferAttachType.Depth,
            FramebufferAttachTextureType.Renderbuffer, 0);
        if (!Rlgl.FramebufferComplete(_target.Id))
            throw new InvalidOperationException("Mirror framebuffer is incomplete.");
        Rlgl.DisableFramebuffer();
        Raylib.SetTextureFilter(_target.Texture, TextureFilter.Bilinear);
        Raylib.SetTextureWrap(_target.Texture, TextureWrap.Clamp);
    }

    /// <summary>Also unloads the texture and the depth buffer that belong to it.</summary>
    public void Dispose()
    {
        if (_target.Id != 0) Raylib.UnloadRenderTexture(_target);
        _target = default;
    }
}
