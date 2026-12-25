using Birds3D.Cameos;
using Birds3D.Engine;
using Birds3D.TimeOfDay;

namespace Birds3D.Scenes;

/// <summary>
/// Scene definition shared by settings and playback. Build populates a fresh stage for each run.
/// </summary>
public abstract class Scene
{
    public static readonly Scene[] All =
    [
        new HokkaidoFarm(),
        new CottageInAutumn(),
        new PelicanCoast(),
        new DutchPolder(),
        new CraneMarsh(),
        new SummerFarmyard(),
        new FrankfurtRiverbank(),
        new LaplandAurora(),
        new AmazonAfterRain(),
        new PuffinCliffs(),
        new RainyRooftops(),
        new SodaLake(),
        new TempleGarden(),
        new MoonlitCastle(),
        new VeniceLagoon(),
        new DesertMotel(),
        new AntarcticSummer(),
        new NorthWoodsLake(),
        new LondonGardens(),
        new ChristmasMarket(),
    ];

    /// <summary>Stable key used in the saved settings and on the command line.</summary>
    public abstract string Id { get; }

    /// <summary>Display name in settings.</summary>
    public abstract string Name { get; }

    /// <summary>Factories create fresh cameo state for each visit.</summary>
    public virtual IReadOnlyList<Func<Cameo>> Cameos => [];

    /// <summary>
    /// Runs on a background thread while another scene is on screen: touch only the stage, never the window.
    /// </summary>
    protected abstract void Build(Stage stage);

    /// <summary>Resolve a scene ID or report the available IDs.</summary>
    public static Scene Find(string id)
    {
        if (All.FirstOrDefault(scene => scene.Id == id) is { } found) return found;
        string known = string.Join(", ", All.Select(scene => scene.Id));
        throw new ArgumentException($"Unknown scene '{id}'. Choose from: {known}.");
    }

    /// <summary>The scene with this id, or all of them if there is none.</summary>
    public static IReadOnlyList<Scene> Select(string? id) => id == null ? All : [Find(id)];

    /// <param name="realSizes">See <see cref="Stage.HasRealSizes"/>.</param>
    public Stage Prepare(int seed, LocalTime now, bool realSizes = false)
    {
        var stage = new Stage(seed) { SceneId = Id, Now = now, HasRealSizes = realSizes };
        // Most scenes have 45k-210k solid triangles. Two capacity doublings cover that range.
        stage.Solid.ReserveTriangles(60_000);
        Build(stage);
        stage.DayCycle?.Update(stage);
        return stage;
    }
}
