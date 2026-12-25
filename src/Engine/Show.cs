using System.Runtime;
using Birds3D.Cameos.Plane;
using Birds3D.Scenes;
using Birds3D.Shell;
using Birds3D.TimeOfDay;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>Schedules scene builds on a worker and handles transitions on the render thread.</summary>
public sealed class Show : IDisposable
{
    /// <summary>Limit simulation jumps after a stall or resume from sleep.</summary>
    public const float LongestStep = 0.05f;
    const float ShortestStep = 0.0001f;     // speed is distance divided by time, so the time may not be zero
    const float FadeSeconds = 1.8f;

    readonly Settings _settings;
    readonly Random _rng;
    readonly Clock _clock;
    readonly Renderer _renderer = new();
    readonly Queue<Scene> _upcoming = [];
    Scene? _lastPicked;
    Task<SceneRun>? _next;
    int _failuresInARow;
    float _fadeOut;                         // seconds since the current scene started to go dark

    /// <summary>Null during startup and between scenes while the screen is black.</summary>
    public SceneRun? Current { get; private set; }

    /// <summary>True during the first frame of a new scene.</summary>
    public bool JustChanged { get; private set; }
    public bool PreviousCameoShown { get; private set; }

    /// <summary>Increase shooting star frequency for screenshots and testing.</summary>
    public bool HasManyShootingStars { get; init; }

    /// <summary>Send a plane with a banner through every scene that has room for one.</summary>
    public bool AlwaysSendsPlane { get; init; }

    /// <param name="clock">Shared time source for scene construction and playback.</param>
    public Show(Settings settings, int seed, Clock clock)
    {
        _settings = settings;
        _clock = clock;
        _rng = new Random(seed);
        _next = PrepareNext();
    }

    /// <summary>Moves everything on and draws it. Call between BeginDrawing and EndDrawing.</summary>
    /// <param name="dt">Elapsed seconds since the previous frame.</param>
    public void Frame(float dt, int width, int height)
    {
        dt = Math.Clamp(dt, ShortestStep, LongestStep);
        JustChanged = false;
        _clock.Advance(dt);
        // The previous frame was fully black. Keep pumping window messages while the worker runs.
        if (_fadeOut >= FadeSeconds) RetireScene();
        if (_next is { IsFaulted: true }) TryAnotherScene(_next.Exception);
        if (_next is { IsCompletedSuccessfully: true }) StartScene(_next.Result);
        if (Current == null)
        {
            Raylib.ClearBackground(Color.Black);
            return;
        }

        // First draw uploads meshes and collects construction buffers under an opaque fade.
        if (!JustChanged) Current.Update(dt, _clock.Now);
        if (Current.Finished || _fadeOut > 0) _fadeOut += dt;
        Current.Draw(_renderer, width, height);
        DrawFade(Current.Time, width, height);
        if (JustChanged) CompactSceneHeap();
    }

    void RetireScene()
    {
        PreviousCameoShown = Current?.IsCameoDone ?? false;
        Current?.Dispose();
        Current = null;
        _renderer.ReleaseScene();
        _fadeOut = 0;
        CompactSceneHeap();
        _next = PrepareNext();
    }

    /// <summary>Compact only while the screen is fully black.</summary>
    static void CompactSceneHeap()
    {
        // Compact large mesh arrays and release unused segments to the OS.
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
    }

    /// <summary>Skip failed builds and bound retries if scene preparation keeps failing.</summary>
    void TryAnotherScene(Exception problem)
    {
        CrashLog.Save(problem);
        _failuresInARow++;
        if (_failuresInARow > Scene.All.Length)
            throw new InvalidOperationException("None of the scenes can be built.", problem);
        _next = PrepareNext();
    }

    void StartScene(SceneRun next)
    {
        JustChanged = true;
        _failuresInARow = 0;
        Current = next;
        if (HasManyShootingStars) Current.ShootingStars.HurryUp();
        if (AlwaysSendsPlane) SendPlane(Current);
        _next = null;
    }

    void SendPlane(SceneRun run) =>
        run.SendPlane(BannerMessages.Pick(_settings.BannerMessages, _rng) ?? BannerMessages.BuiltIn);

    /// <summary>The scene is picked here and only built in the background, because Random is not thread-safe.</summary>
    Task<SceneRun> PrepareNext()
    {
        var (scene, seed) = PickScene();
        var now = _clock.Now;
        return Task.Run(() =>
        {
            var run = new SceneRun(scene, _settings, seed, now: now);
            run.PrepareGeometry();
            return run;
        });
    }

    (Scene Scene, int Seed) PickScene()
    {
        if (_upcoming.Count == 0) Shuffle();
        _lastPicked = _upcoming.Dequeue();
        return (_lastPicked, _rng.Next());
    }

    /// <summary>Avoid a repeat at the shuffle boundary when multiple scenes are enabled.</summary>
    void Shuffle()
    {
        var enabled = Scene.All.Where(scene => !_settings.DisabledScenes.Contains(scene.Id)).ToList();
        if (enabled.Count == 0) enabled = [.. Scene.All];
        var order = enabled.OrderBy(_ => _rng.Next()).ToList();
        if (order.Count > 1 && order[0] == _lastPicked) (order[0], order[1]) = (order[1], order[0]);
        foreach (var scene in order)
            _upcoming.Enqueue(scene);
    }

    /// <summary>Overlay black during the incoming and outgoing fades.</summary>
    void DrawFade(float sceneTime, int width, int height)
    {
        float fadeIn = 1 - sceneTime / FadeSeconds;
        float darkness = MathF.Max(fadeIn, _fadeOut / FadeSeconds);
        if (darkness <= 0) return;
        byte opacity = (byte)(Math.Clamp(darkness, 0, 1) * 255);
        Raylib.DrawRectangle(0, 0, width, height, new Color((byte)0, (byte)0, (byte)0, opacity));
    }

    /// <summary>Release GPU resources before closing the window. The pending scene has CPU data only.</summary>
    public void Dispose()
    {
        Current?.Dispose();
        _renderer.Dispose();
    }
}
