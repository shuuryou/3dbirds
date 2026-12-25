using System.Numerics;
using Birds3D.Cameos.Plane;
using Birds3D.Flocking;
using Birds3D.Species;
using Birds3D.TimeOfDay;

namespace Birds3D.Engine;

/// <summary>
/// CPU scene data, safe to build without a graphics context. Units are roughly meters. +X points right, +Y up
/// and +Z toward the camera near Z = 36. The view spans approximately X = -25 to 25.
/// </summary>
public sealed class Stage(int seed)
{
    /// <summary>Scene identifier for diagnostics.</summary>
    public string SceneId { get; init; } = "unnamed";

    /// <summary>Seeded random source shared by scene builders.</summary>
    public Random Rng { get; } = new(seed);

    /// <summary>Simulation time supplied by the host.</summary>
    public LocalTime Now { get; set; } = LocalTime.OfPictures;

    /// <summary>Updates lighting each frame. Null for fixed lighting.</summary>
    public DayCycle? DayCycle { get; set; }

    public Look Look { get; set; } = new();
    public Viewpoint View { get; set; } = new();

    /// <summary>Ground elevation at world coordinates (x, z).</summary>
    public Func<float, float, float> Ground { get; set; } = (_, _) => 0;
    public Water? Water { get; set; }

    /// <summary>Static scenery, indexed in batches after scene construction.</summary>
    public MeshBuilder Solid { get; private set; } = new();

    /// <summary>The same, for what throws no shadow. Filled by <see cref="WithoutShadows"/>.</summary>
    public MeshBuilder Backdrop { get; } = new();

    /// <summary>
    /// What only throws a shadow while the sun is up. Filled by <see cref="WithShadowsByDay"/>.
    /// </summary>
    public MeshBuilder Skyline { get; } = new();
    public List<Prop> Props { get; } = [];
    public List<Movable> Movables { get; } = [];

    /// <summary>White water where the sea meets the rocks. Filled by <see cref="Scenery.Surf"/>.</summary>
    public MeshBuilder Surf { get; } = new();
    /// <summary>
    /// Everybody who disturbs the water at this moment. It is emptied before every frame, and whoever swims adds itself
    /// again.
    /// </summary>
    public List<Wake> Wakes { get; } = [];

    /// <summary>For a scene with snow, sand or mud. Null where nobody leaves a trace, and then it costs nothing.
    /// </summary>
    public Footprints? Footprints { get; set; }
    public List<SmokeSource> Smoke { get; } = [];
    public List<MistBank> MistBanks { get; } = [];
    public Flakes? Flakes { get; set; }

    /// <summary>What comes down where a bird takes off from a perch that sheds.</summary>
    public LooseLeaves? LooseLeaves { get; set; }

    /// <summary>For after dark, at most <see cref="Lamp.Most"/>. Lit windows need no lamp, only Glow.</summary>
    public List<Lamp> Lamps { get; } = [];

    /// <summary>The two places the flock commutes between: A on the left, B on the right.</summary>
    public List<Perch> SideA { get; } = [];
    public List<Perch> SideB { get; } = [];

    /// <summary>What the birds sit down as now and then, if there is a stave to sit on.</summary>
    public Tune? Tune { get; set; }

    /// <summary>Set it where a plane with a banner may come by; null where the sky belongs to the birds.</summary>
    public Airway? Airway { get; set; }

    /// <summary>What the birds steer around on the way.</summary>
    public List<Obstacle> Obstacles { get; } = [];
    public FlightPlan Flight { get; set; } = new();

    /// <summary>Who lives here and in what proportion. BirdCount is for the normal flock size.</summary>
    public (BirdSpecies Species, float Share)[] Residents { get; set; } = [];
    public int BirdCount { get; set; } = 30;

    /// <summary>
    /// How large the birds are here, compared with the <see cref="BirdSpecies.Scale"/> of their species. That was
    /// chosen so that they can be seen from afar, and next to a person it is far too large.
    /// </summary>
    public float BirdSize { get; set; } = 1;

    /// <summary>
    /// The user wants to see animals as small as they really are. Then neither <see cref="BirdSize"/> nor any other
    /// scale counts for a bird, only <see cref="BirdSpecies.RealLength"/>.
    /// </summary>
    public bool HasRealSizes { get; init; }

    /// <summary>Body length in meters.</summary>
    /// <param name="scale">For a guest that brings its own; otherwise <see cref="BirdSize"/>.</param>
    public float SizeOf(BirdSpecies species, float? scale = null) => HasRealSizes
        ? species.RealLength / BirdModel.For(species).Length
        : UsualSizeOf(species, scale);

    /// <summary>
    /// How large a bird is compared with its usual size here: 1, or less if the animals have their real sizes.
    /// </summary>
    public float ShrinkageOf(BirdSpecies species, float? scale = null) =>
        SizeOf(species, scale) / UsualSizeOf(species, scale);

    float UsualSizeOf(BirdSpecies species, float? scale) => species.Scale * (scale ?? BirdSize);

    /// <summary>Birds that live here but keep to themselves, such as an owl on its post.</summary>
    public List<SoloBird> Loners { get; } = [];

    /// <summary>Everybody else who lives here all the time, such as a colony of penguins.</summary>
    public List<IInhabitant> Inhabitants { get; } = [];

    /// <summary>A clear path across the foreground where a cameo can pass, if the scene has one.</summary>
    public (Vector3 From, Vector3 To)? Track { get; set; }

    /// <summary>
    /// Per side a strip of open ground without perches, where birds that march (see FlightStyle) have room to do it.
    /// </summary>
    public (Vector3 From, Vector3 To)[] ParadeGrounds { get; set; } = [];

    /// <summary>
    /// For the ground, and for hills in the distance: they receive shadows, but nobody would miss their own. The sun
    /// then has less to look at when the shadows are made (see <see cref="ShadowMap"/>), which saves time in every
    /// frame.
    /// </summary>
    public void WithoutShadows(Action build) => BuildInto(Backdrop, build);

    /// <summary>
    /// For the houses in the background of a scene that follows the clock. At night their shadows fall where nobody
    /// looks. But the sun goes around, and on a summer evening it stands behind them.
    /// </summary>
    public void WithShadowsByDay(Action build) => BuildInto(Skyline, build);

    void BuildInto(MeshBuilder mesh, Action build)
    {
        var solid = Solid;
        Solid = mesh;
        build();
        Solid = solid;
    }

    /// <summary>
    /// Puts everything that shines in <paramref name="build"/> on one switch: what glows, and every lamp. The pieces of
    /// scenery themselves do not have to know that there is such a thing. Without a switch it just builds.
    /// </summary>
    public void OnSwitch(LightSwitch? lightSwitch, Action build)
    {
        if (lightSwitch == null)
        {
            build();
            return;
        }
        int lampsBefore = Lamps.Count;
        int propsBefore = Props.Count;
        int movablesBefore = Movables.Count;
        var outer = Solid.Switch;
        Solid.Switch = lightSwitch;
        build();
        Solid.Switch = outer;
        for (int i = lampsBefore; i < Lamps.Count; i++)
            Lamps[i] = Lamps[i] with { Switch = lightSwitch };
        foreach (var prop in Props.Skip(propsBefore))
            prop.Mesh.PutOnSwitch(lightSwitch);
        foreach (var movable in Movables.Skip(movablesBefore))
            movable.Mesh.PutOnSwitch(lightSwitch);
    }

    /// <summary>
    /// For woods in the distance. Half of every ball of leaves faces away from us, and because the camera stays where
    /// it is, we never get to see it. The same goes for the sun, which draws the shadows. What faces away from both can
    /// be left out, about a third of all triangles, and the picture stays the same. Set the light and the camera first.
    /// </summary>
    public void WithoutHiddenSides(Action build)
    {
        const float margin = -0.06f;        // the camera drifts a little, so whatever is nearly edge-on has to stay
        var toSun = Vector3.Normalize(Look.SunDirection);
        Solid.IsHidden = (place, normal) =>
            Vector3.Dot(normal, toSun) < margin && Vector3.Dot(normal, Vector3.Normalize(View.Eye - place)) < margin;
        build();
        Solid.IsHidden = null;
    }

    /// <summary>A random number between two values.</summary>
    public float Between(float low, float high) => low + (high - low) * Rng.NextSingle();

    public Vector3 OnGround(float x, float z) => new(x, Ground(x, z), z);
}
