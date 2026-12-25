using System.Numerics;
using Birds3D.Species;
using Birds3D.TimeOfDay;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>
/// Renders shadows, optional reflections, opaque geometry, sky and transparency. The OpenGL context must remain
/// active through disposal.
/// </summary>
public sealed partial class Renderer : IDisposable
{
    /// <summary>
    /// Clip distances in meters. A smaller near distance reduces depth precision and increases distant
    /// z-fighting.
    /// </summary>
    const double NearPlane = 0.5;
    const double FarPlane = 900;

    /// <summary>
    /// Projected body height as a fraction of viewport height below which the renderer uses the coarse mesh.
    /// </summary>
    const float SmallBird = 0.028f;

    /// <summary>
    /// How far a head goes forward on its way down to the water, in body lengths. A blend moves everything in a
    /// straight line, and would pull the head down right through the neck; this turns the line into an arc.
    /// </summary>
    const float HeadSwing = 0.55f;

    // The elements of an array in a shader each have a name of their own.
    static readonly string[] WakeNames = [.. Enumerable.Range(0, Wake.Most).Select(i => $"uWakes[{i}]")];

    /// <summary>Raylib uses the lower slots for the textures of a material.</summary>
    const int ShadowTextureSlot = 10;
    const int MirrorTextureSlot = 11;

    /// <summary>Active rendering pass.</summary>
    enum Pass { Shadow, Mirror, Main }

    readonly ShaderProgram _worldShader;
    readonly ShaderProgram _mirrorShader;
    readonly ShaderProgram _printShader;
    readonly ShaderProgram _depthShader;
    readonly ShaderProgram _skyShader;
    readonly ShadowMap _shadowMap = new();
    readonly WaterMirror _mirror = new();
    readonly Mesh _screenQuad;
    readonly Mesh _unitTube;
    readonly Mesh _unitBall;
    // Comparing by reference avoids hashing all the numbers of a species for every bird in every frame.
    readonly Dictionary<BirdSpecies, BirdMeshes> _birds = new(ReferenceEqualityComparer.Instance);
    Pass _pass = Pass.Main;
    Vector3 _eye;
    float _viewHeight;      // of what the camera sees, in meters, at one meter distance

    readonly record struct BirdMeshes(Mesh Near, Mesh Far, (Mesh Near, Mesh Far)? Feeding, Vector3 Neck);

    public Renderer()
    {
        string worldVertex = ShaderProgram.ReadSource("world.vert");
        // Prepend shared GLSL and enable texture gather where the driver supports it.
        string shared = "#version 330\n#extension GL_ARB_texture_gather : enable\n"
            + ShaderProgram.ReadSource("common.glsl");
        string worldPixels = ShaderProgram.ReadSource("world.frag");
        _worldShader = new ShaderProgram(worldVertex, shared + worldPixels,
            probe: "uSunDirection");
        // The same program again with a few lines more: "#ifdef IN_MIRROR" in world.frag asks for this word.
        _mirrorShader = new ShaderProgram(worldVertex,
            shared + "#define IN_MIRROR\n" + worldPixels, probe: "uWaterLevel");
        _printShader = new ShaderProgram(ShaderProgram.ReadSource("prints.vert"),
            shared + "#define IN_PRINTS\n" + worldPixels + ShaderProgram.ReadSource("prints.frag"), probe: "uPrints");
        _depthShader = new ShaderProgram(worldVertex, ShaderProgram.ReadSource("depth.frag"), probe: "uKind");
        _skyShader = new ShaderProgram(ShaderProgram.ReadSource("sky.vert"),
            shared + ShaderProgram.ReadSource("sky.frag"), probe: "uCameraForward");

        _screenQuad = UnitShapes.UploadScreenQuad();
        _unitTube = UnitShapes.UploadTube();
        _unitBall = UnitShapes.UploadBall();
    }

    // ---- A frame ------------------------------------------------------------------------------------------

    /// <summary>Call between Raylib.BeginDrawing and EndDrawing.</summary>
    /// <param name="time">Seconds since the scene started; moves the water, clouds, wind and snow.</param>
    /// <param name="drawWorld">Called twice: once from the sun for the shadows, once from the camera for real.</param>
    /// <param name="drawTransparent">Water, smoke and snow. Called last, see <see cref="DrawTransparent"/>.</param>
    /// <param name="mirror">The water, if it reflects the world. DrawWorld is then called again.</param>
    /// <param name="wakes">Whoever makes waves in the water at this moment.</param>
    /// <param name="hasSoftGround">If <see cref="DrawPrints"/> is going to be called.</param>
    /// <param name="lights">For a scene that follows the clock: which of its lights are on.</param>
    public void DrawFrame(Look look, Camera3D camera, int width, int height, float time,
        Action<Renderer> drawWorld, Action<Renderer> drawTransparent,
        IReadOnlyList<Lamp>? lamps = null, Water? mirror = null, IReadOnlyList<Wake>? wakes = null,
        bool hasSoftGround = false, Switchboard? lights = null, ShootingStar? shootingStar = null)
    {
        var sunDirection = Vector3.Normalize(look.SunDirection);
        _eye = camera.Position;
        _viewHeight = 2 * MathF.Tan(camera.FovY * MathF.PI / 360f);
        DrawShadows(sunDirection, time, drawWorld);

        Rlgl.SetClipPlanes(NearPlane, FarPlane);
        if (mirror != null)
        {
            LightUniforms.SetSky(_mirrorShader, look, sunDirection, time);
            if (lights != null) _mirrorShader.Set("uSwitches", lights.Levels);
            DrawReflection(look, lamps ?? [], camera, mirror, width, height, time, drawWorld);
        }
        else if (_mirror.Texture != 0)
        {
            _mirror.Dispose();
        }
        Raylib.ClearBackground(Color.Black);
        Raylib.BeginMode3D(camera);
        ShowBackFaces();
        LightUniforms.SetSky(_skyShader, look, sunDirection, time);
        LightUniforms.SetSky(_worldShader, look, sunDirection, time);
        SetWorldUniforms(_worldShader, look, lamps ?? [], camera.Position, time);
        SetWaterUniforms(mirror != null, width, height);
        SetWakes(wakes ?? []);
        if (lights != null) _worldShader.Set("uSwitches", lights.Levels);
        if (hasSoftGround)
        {
            LightUniforms.SetSky(_printShader, look, sunDirection, time);
            SetWorldUniforms(_printShader, look, lamps ?? [], camera.Position, time);
        }
        drawWorld(this);
        DrawSky(look, camera, width / (float)height, shootingStar);
        DrawTransparent(drawTransparent);
        Raylib.EndMode3D();
    }

    void DrawShadows(Vector3 sunDirection, float time, Action<Renderer> drawWorld)
    {
        _shadowMap.Begin(sunDirection);
        ShowBackFaces();
        _depthShader.Set("uTime", time);
        _pass = Pass.Shadow;
        drawWorld(this);
        _pass = Pass.Main;
        _shadowMap.End();
    }

    void DrawReflection(Look look, IReadOnlyList<Lamp> lamps, Camera3D camera, Water water, int width, int height,
        float time, Action<Renderer> drawWorld)
    {
        var mirrored = _mirror.Begin(camera, water, width, height);
        ShowBackFaces();
        SetWorldUniforms(_mirrorShader, look, lamps, mirrored.Position, time);
        _mirrorShader.Set("uWaterLevel", water.Level);
        _pass = Pass.Mirror;
        drawWorld(this);
        _pass = Pass.Main;
        _mirror.End();
    }

    /// <summary>
    /// Leaves, wings and open surfaces need both faces. Outward-wound scenery opts into culling per batch.
    /// </summary>
    static void ShowBackFaces() => Rlgl.DisableBackfaceCulling();

    /// <summary>
    /// The sky is a rectangle over the whole screen. For every pixel the shader works out in which direction it
    /// looks, and paints the sky there. It lies behind everything (see sky.vert), yet it comes after the solid things:
    /// clouds and stars are a lot of work, and this way only for the pixels where nothing stands in front of them.
    /// </summary>
    void DrawSky(Look look, Camera3D camera, float aspect, ShootingStar? shootingStar)
    {
        var forward = Vector3.Normalize(camera.Target - camera.Position);
        var right = Vector3.Normalize(Vector3.Cross(forward, camera.Up));
        var up = Vector3.Cross(right, forward);
        float halfHeight = MathF.Tan(camera.FovY * MathF.PI / 360f);    // of the view, one meter in front of the eye
        _skyShader.Set("uCameraForward", forward);
        _skyShader.Set("uCameraRight", right * halfHeight * aspect);
        _skyShader.Set("uCameraUp", up * halfHeight);
        _skyShader.Set("uClouds", look.Clouds);
        _skyShader.Set("uStars", look.Stars);
        _skyShader.Set("uShootingStar", shootingStar is { } star
            ? new Vector4(star.Head, star.Brightness)
            : Vector4.Zero);
        _skyShader.Set("uShootingTail", shootingStar?.Tail ?? Vector3.Zero);

        Rlgl.DisableDepthMask();
        Raylib.DrawMesh(_screenQuad, _skyShader.Material, Matrix4x4.Identity);
        Rlgl.EnableDepthMask();
    }

    /// <summary>
    /// Solid things can be drawn in any order: the depth buffer remembers how far away each pixel is, and rejects
    /// whatever lies behind it. Transparent things must blend with what is already there, so they come last. And they
    /// only read the depth buffer: if a puff of smoke wrote to it, the puff behind it would disappear.
    /// </summary>
    void DrawTransparent(Action<Renderer> drawTransparent)
    {
        Rlgl.DisableDepthMask();
        drawTransparent(this);
        Rlgl.EnableDepthMask();
        Rlgl.ActiveTextureSlot(0);
    }

    void SetWorldUniforms(ShaderProgram shader, Look look, IReadOnlyList<Lamp> lamps, Vector3 eye,
        float time)
    {
        LightUniforms.SetAir(shader, look, lamps, eye, time);
        shader.Set("uShadowTexel", 1f / ShadowMap.Size);
        shader.SetRaylibMatrix("uLightMatrix", _shadowMap.LightMatrix);
        shader.SetTexture("uShadowMap", _shadowMap.DepthTexture, ShadowTextureSlot);
    }

    void SetWaterUniforms(bool hasMirror, int width, int height)
    {
        _worldShader.Set("uHasMirror", hasMirror ? 1 : 0);
        if (!hasMirror) return;
        _worldShader.Set("uScreenSize", new Vector2(width, height));
        _worldShader.SetTexture("uMirror", _mirror.Texture, MirrorTextureSlot);
    }

    void SetWakes(IReadOnlyList<Wake> wakes)
    {
        int count = Math.Min(wakes.Count, Wake.Most);
        _worldShader.Set("uWakeCount", count);
        for (int i = 0; i < count; i++)
        {
            var (place, velocity) = wakes[i];
            _worldShader.Set(WakeNames[i], new Vector4(place.X, place.Z, velocity.X, velocity.Z));
        }
    }

    // ---- Things to draw -----------------------------------------------------------------------------------

    /// <summary>True while the sun looks at the scene. Whatever throws no shadow can be left out then.</summary>
    public bool IsDrawingShadows => _pass == Pass.Shadow;

    ShaderProgram CurrentShader => _pass switch
    {
        Pass.Shadow => _depthShader,
        Pass.Mirror => _mirrorShader,
        _ => _worldShader,
    };

    /// <summary>Draws a mesh with an ordinary System.Numerics transform.</summary>
    /// <param name="tint">Multiplies the colors of the mesh; the fourth number is the opacity.</param>
    public void Draw(Mesh mesh, Matrix4x4 transform, SurfaceKind kind = SurfaceKind.Solid, Vector4? tint = null)
    {
        var shader = CurrentShader;
        shader.Set("uKind", (int)kind);
        if (_pass != Pass.Shadow) shader.Set("uTint", tint ?? Vector4.One);

        // Both libraries call it Matrix4x4, but System.Numerics keeps the position in the bottom row and raylib in
        // the right-hand column. Transpose swaps rows and columns. This is the only place that has to know.
        Raylib.DrawMesh(mesh, shader.Material, Matrix4x4.Transpose(transform));
    }

    /// <param name="pose">See <see cref="Flocking.Bird.Pose"/>.</param>
    /// <param name="wingRig">See <see cref="Flocking.Bird.WingRig"/>.</param>
    /// <param name="gait">Where the feet and the head are, for a bird that walks.</param>
    /// <param name="isHeadDown">Takes the mesh with the head in the water, if the species has one.</param>
    public void DrawBird(BirdSpecies species, Matrix4x4 transform, Vector4 pose, Vector4 wingRig, Gait gait = default,
        bool isHeadDown = false)
    {
        var bird = MeshesFor(species);
        var shader = CurrentShader;
        shader.Set("uPose", pose);
        shader.Set("uWing", wingRig);
        shader.Set("uNeck", bird.Neck);
        shader.Set("uNod", gait.Nod);
        shader.Set("uFeet", new Vector4(gait.LeftFoot, gait.RightFoot.X, gait.RightFoot.Y));
        shader.Set("uReach", isHeadDown && !species.Flight.CallsOut ? HeadSwing : 0);
        Draw(SelectMesh(species, bird, transform, isHeadDown), transform, SurfaceKind.Bird);
    }

    BirdMeshes MeshesFor(BirdSpecies species)
    {
        if (!_birds.TryGetValue(species, out var bird))
        {
            var model = BirdModel.For(species);
            (Mesh, Mesh)? feeding = model.Feeding is var (down, farDown) ? (down.Upload(), farDown.Upload()) : null;
            bird = new BirdMeshes(model.Mesh.Upload(), model.FarMesh.Upload(), feeding, model.Rig.Neck);
            _birds[species] = bird;
        }
        return bird;
    }

    Mesh SelectMesh(BirdSpecies species, BirdMeshes bird, Matrix4x4 transform, bool isHeadDown)
    {
        bool isNear = _pass == Pass.Main && ShareOfScreen(species.Scale, transform.Translation) > SmallBird;
        var (near, far) = isHeadDown && bird.Feeding is { } pair ? pair : (bird.Near, bird.Far);
        return isNear ? near : far;
    }

    /// <summary>How much of the height of the screen something fills: less from afar, more when zoomed in.</summary>
    float ShareOfScreen(float size, Vector3 position) => size / (Vector3.Distance(position, _eye) * _viewHeight);

    /// <summary>
    /// Water comes with the transparent things but is not see-through; it only has to be there before the smoke. It
    /// does write to the depth buffer.
    /// </summary>
    public void DrawWater(Mesh mesh, Water water)
    {
        Rlgl.EnableDepthMask();
        // Water has no use for a tint, so it carries these three.
        var character = new Vector4(water.Sheen, water.Chop, water.Rain, 1);
        Draw(mesh, Matrix4x4.Identity, SurfaceKind.Water, character);
        Rlgl.DisableDepthMask();
    }

    /// <summary>
    /// Draws something invisible that still hides what comes after it: it writes to the depth buffer but not to the
    /// picture. Water is drawn after everything solid, so a lid over a boat keeps the water out of it, while whatever
    /// is already in the boat remains to be seen. Draw it after everything that belongs underneath.
    /// </summary>
    public void DrawLid(Mesh mesh, Matrix4x4 transform)
    {
        if (_pass != Pass.Main) return;         // it throws no shadow, and nobody looks into a boat from below
        Rlgl.ColorMask(false, false, false, false);
        Draw(mesh, transform);
        Rlgl.ColorMask(true, true, true, true);
    }

    /// <summary>
    /// Draws something see-through that has a front and a back, such as a hollow figure of thin cloth. Blending means:
    /// take a share of the new color, and leave the rest of what is on the screen. So the order matters, and it has
    /// to be the order of the world: what is further away comes first. Within one mesh nobody sorts the triangles, but
    /// drawing it twice will do: first only the side that faces away from us, and then the side in front of it.
    /// <para>Whoever draws several of these starts with the one furthest from the camera.</para>
    /// </summary>
    /// <param name="tint">The fourth number is the opacity of one layer of cloth, seen straight on.</param>
    public void DrawSheer(Mesh mesh, Matrix4x4 transform, Vector4 tint)
    {
        const int skipFront = 0;
        const int skipBack = 1;
        Rlgl.EnableBackfaceCulling();
        Rlgl.SetCullFace(skipFront);
        Draw(mesh, transform, SurfaceKind.Sheer, tint);
        Rlgl.SetCullFace(skipBack);
        Draw(mesh, transform, SurfaceKind.Sheer, tint);
        ShowBackFaces();
    }

    /// <summary>All footprints at once. They lie on the ground, so they come before anything else that is see-through.
    /// </summary>
    public void DrawPrints(Mesh mesh, Footprints prints)
    {
        _printShader.Set("uPrints", new Vector4(prints.Clock, prints.Lasts, prints.Pressed, Footprints.Most));
        _printShader.Set("uGroundColor", prints.Color);
        _printShader.Set("uKind", (int)SurfaceKind.Solid);
        Raylib.DrawMesh(mesh, _printShader.Material, Matrix4x4.Identity);
    }

    /// <summary>The shader moves every flake by itself and wraps it around inside the box, for ever.</summary>
    /// <param name="fall">In meters per second.</param>
    public void DrawFlakes(Mesh mesh, Vector3 boxCorner, Vector3 boxSize, Vector3 fall, float opacity)
    {
        _worldShader.Set("uBoxCorner", boxCorner);
        _worldShader.Set("uBoxSize", boxSize);
        _worldShader.Set("uFall", fall);
        Draw(mesh, Matrix4x4.Identity, SurfaceKind.Flakes, new Vector4(1, 1, 1, opacity));
    }

    /// <summary>A colored ball of radius 1 around the origin, before the transform.</summary>
    public void DrawBall(Matrix4x4 transform, Vector4 tint, SurfaceKind kind = SurfaceKind.Solid)
    {
        bool cull = kind is SurfaceKind.Solid or SurfaceKind.Glossy && transform.GetDeterminant() > 0;
        if (cull) Rlgl.EnableBackfaceCulling();
        Draw(_unitBall, transform, kind, tint);
        if (cull) ShowBackFaces();
    }

    /// <summary>
    /// A colored rod between two points, for things that move (legs, cranks). One upright tube of length 1 serves
    /// for all of them: each row of the matrix says where one axis of the tube ends up.
    /// </summary>
    public void DrawRod(Vector3 start, Vector3 end, float radius, Vector3 color)
    {
        var axis = end - start;
        float length = axis.Length();
        if (length < 1e-5f) return;
        axis /= length;

        var helper = MathF.Abs(axis.Z) > 0.9f ? Vector3.UnitX : Vector3.UnitZ;     // must not be parallel to the axis
        var across = Vector3.Normalize(Vector3.Cross(axis, helper));
        var around = Vector3.Cross(across, axis);
        var transform = new Matrix4x4(
            across.X * radius, across.Y * radius, across.Z * radius, 0,
            axis.X * length, axis.Y * length, axis.Z * length, 0,
            around.X * radius, around.Y * radius, around.Z * radius, 0,
            start.X, start.Y, start.Z, 1);
        Draw(_unitTube, transform, SurfaceKind.Solid, new Vector4(color, 1));
    }

    /// <summary>
    /// Memory on the graphics card is not garbage collected. Free it exactly once, and before Raylib.CloseWindow:
    /// closing the window ends the connection to the card, and unloading after that corrupts memory.
    /// </summary>
    public void Dispose()
    {
        ReleaseScene();
        Raylib.UnloadMesh(_screenQuad);
        Raylib.UnloadMesh(_unitTube);
        Raylib.UnloadMesh(_unitBall);
        _shadowMap.Dispose();
        _worldShader.Dispose();
        _mirrorShader.Dispose();
        _printShader.Dispose();
        _depthShader.Dispose();
        _skyShader.Dispose();
    }

    /// <summary>Release per-scene GPU resources before constructing the next scene.</summary>
    internal void ReleaseScene()
    {
        _mirror.Dispose();
        foreach (var bird in _birds.Values)
        {
            Raylib.UnloadMesh(bird.Near);
            Raylib.UnloadMesh(bird.Far);
            if (bird.Feeding is not var (near, far)) continue;
            Raylib.UnloadMesh(near);
            Raylib.UnloadMesh(far);
        }
        _flockBatches.Clear();
        _birds.Clear();
    }
}
