using Birds3D.Cameos;
using Birds3D.Cameos.Plane;
using Birds3D.Flocking;
using Birds3D.Scenes;
using Birds3D.Shell;
using Birds3D.TimeOfDay;

namespace Birds3D.Engine;

/// <summary>
/// Simulation and rendering state for one scene, including the flock and optional cameo. Times are in seconds.
/// </summary>
public sealed class SceneRun : IDisposable
{
    const float QuietMoment = 2.5f;         // how long everyone must sit before something may happen
    const float NoDepartures = 14;          // before the end; a crossing would not be finished in time
    const float LastChanceForCameo = 20;    // before the end
    const float LongestOvertime = 90;

    readonly int _cameoAfterCrossings;
    readonly LeafShower? _leafShower;
    readonly SwimmersTrace? _swimmersTrace;
    readonly FloatingNotes? _floatingNotes;
    BannerPlane? _plane;
    SceneMeshes? _meshes;
    (SceneryBatch Solid, SceneryBatch Backdrop, SceneryBatch Skyline)? _prepared;
    float _quietTime;

    public Scene Scene { get; }
    public Stage Stage { get; }
    public Flock Flock { get; }
    public float Duration { get; }
    public Cameo? Cameo { get; }
    public bool IsCameoRunning { get; private set; }
    public bool IsCameoDone { get; private set; }
    public float Time { get; set; }
    public ShootingStars ShootingStars { get; }

    /// <summary>Builds the scene. Touches no window, so it may run on a background thread.</summary>
    /// <param name="cameoAfter">
    /// Guarantees a cameo after this many crossings, if the scene has one; null leaves it to chance.
    /// </param>
    /// <param name="now">What time it is there, for a scene that follows the clock.</param>
    public SceneRun(Scene scene, Settings settings, int seed, int? cameoAfter = null, LocalTime? now = null)
    {
        var rng = new Random(seed);
        ShootingStars = new ShootingStars(new Random(seed + 1));
        Scene = scene;
        Stage = scene.Prepare(rng.Next(), now ?? LocalTime.OfPictures, settings.RealSizes);
        Flock = new Flock(Stage, rng, settings.FlockFactor);
        if (Stage.LooseLeaves is { } leaves) _leafShower = new LeafShower(Stage, leaves, Flock);
        if (Flock.Birds.Any(bird => bird.Species.Flight.SwimmingSpeed > 0))
            _swimmersTrace = new SwimmersTrace(Stage, Flock);
        if (Stage.Tune != null) _floatingNotes = new FloatingNotes(Stage, Flock);
        Duration = settings.MinutesPerScene * 60 * (0.88f + 0.24f * rng.NextSingle());
        if (cameoAfter != null || rng.NextSingle() < settings.CameoChance) Cameo = Cameo.Pick(scene.Cameos, rng);
        _cameoAfterCrossings = cameoAfter ?? 1 + rng.Next(2);
        Cameo?.Start(Stage, rng);
        _plane = BannerPlane.Perhaps(Stage, settings, new Random(seed + 2), Duration);
    }

    /// <summary>For whoever cannot wait (--plane): one that sets out at once, even at night.</summary>
    public void SendPlane(string message)
    {
        if (Stage.Airway is not { } airway) return;
        _plane?.Dispose();
        _plane = new BannerPlane(Stage, airway, message, wait: 0);
    }

    /// <summary>True once the time is up and everyone is sitting quietly.</summary>
    public bool Finished
    {
        get
        {
            bool isQuiet = !IsCameoRunning && !Flock.Traveling && !Flock.IsPerforming && _quietTime > QuietMoment;
            return Time > Duration && isQuiet || Time > Duration + LongestOvertime;
        }
    }

    /// <param name="now">
    /// What time it is. Leave it out, and the time since the last step has passed there as well.
    /// </param>
    public void Update(float dt, LocalTime? now = null)
    {
        Time += dt;
        Stage.Now = now ?? Stage.Now.Plus(dt);
        Stage.DayCycle?.Update(Stage);
        ShootingStars.Update(dt, Stage.Look.Stars, Stage.View);
        Flock.Hold = IsCameoRunning || !Flock.Traveling && Time > Duration - NoDepartures;
        Flock.Update(dt);
        Stage.Wakes.Clear();
        Stage.Footprints?.Update(dt);
        _swimmersTrace?.Update(dt);
        foreach (var loner in Stage.Loners)
            loner.Update(dt);
        foreach (var inhabitant in Stage.Inhabitants)
            inhabitant.Update(dt);
        _leafShower?.Update(dt);
        _floatingNotes?.Update(dt);
        _quietTime = Flock.Traveling || Flock.IsPerforming ? 0 : _quietTime + dt;
        if (Cameo != null) UpdateCameo(Cameo, dt);
        _plane?.Update(dt, mayStart: !IsCameoRunning && !Flock.IsPerforming, secondsLeft: Duration - Time);
    }

    void UpdateCameo(Cameo cameo, float dt)
    {
        bool isItsTurn = Flock.Crossings >= _cameoAfterCrossings || Time > Duration - LastChanceForCameo;
        if (!IsCameoRunning && !IsCameoDone && isItsTurn && _quietTime > QuietMoment)
        {
            IsCameoRunning = true;
            Flock.EndParade();
            cameo.Enter(Flock);
        }
        if (!IsCameoRunning)
        {
            if (cameo.IsAlwaysThere) cameo.Idle(dt);
            return;
        }

        cameo.Update(dt);
        Flock.Watch = cameo.IsNoticed ? cameo.Position : null;
        if (!cameo.Done) return;
        IsCameoRunning = false;
        IsCameoDone = true;
        Flock.Watch = null;
    }

    // Headless checks inspect the original triangles. Only pack runs intended for rendering.
    internal void PrepareGeometry() => _prepared ??= PackScenery();

    (SceneryBatch, SceneryBatch, SceneryBatch) PackScenery() =>
        (new(Stage.Solid), new(Stage.Backdrop), new(Stage.Skyline));

    SceneMeshes UploadGeometry()
    {
        var (solid, backdrop, skyline) = _prepared ?? PackScenery();
        var meshes = new SceneMeshes(Stage, solid, backdrop, skyline);
        _prepared = null;
        return meshes;
    }

    public void Draw(Renderer renderer, int width, int height)
    {
        var meshes = _meshes ??= UploadGeometry();
        renderer.DrawFrame(Stage.Look, Stage.View.CameraAt(Time, width, height), width, height, Time,
            drawWorld: r => DrawWorld(r, meshes),
            drawTransparent: r => DrawTransparent(r, meshes),
            Stage.Lamps,
            mirror: Stage.Water is { ReflectsWorld: true } water ? water : null,
            Stage.Wakes,
            hasSoftGround: Stage.Footprints != null,
            Stage.DayCycle?.Lights,
            ShootingStars.Current);
    }

    void DrawWorld(Renderer renderer, SceneMeshes meshes)
    {
        meshes.DrawSolid(renderer, Time);
        renderer.DrawFlock(Flock.Birds);
        foreach (var loner in Stage.Loners)
            loner.Draw(renderer);
        _leafShower?.Draw(renderer);
        _swimmersTrace?.Draw(renderer);
        _floatingNotes?.Draw(renderer);
        _plane?.Draw(renderer);
        if (IsCameoVisible) Cameo?.Draw(renderer);
    }

    bool IsCameoVisible => Cameo != null && (IsCameoRunning || Cameo.IsAlwaysThere);

    /// <summary>Draw mist before foreground cameo transparency.</summary>
    void DrawTransparent(Renderer renderer, SceneMeshes meshes)
    {
        meshes.DrawTransparent(renderer, Time);
        if (IsCameoVisible) Cameo?.DrawTransparent(renderer);
    }

    /// <summary>GPU resources are allocated lazily and may be absent in headless checks.</summary>
    public void Dispose()
    {
        _prepared = null;
        _meshes?.Dispose();
        _meshes = null;
        _leafShower?.Dispose();
        _swimmersTrace?.Dispose();
        _floatingNotes?.Dispose();
        _plane?.Dispose();
        Cameo?.Dispose();
    }
}
