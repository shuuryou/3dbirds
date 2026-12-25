using System.Diagnostics;
using Birds3D.Cameos.Plane;
using Birds3D.Engine;
using Birds3D.Scenes;
using Birds3D.Shell;
using Birds3D.TimeOfDay;

namespace Birds3D.Tools;

/// <summary>Cuts awkward texts out of cloth, and lets a plane fly through every scene with an airway.</summary>
static class PlaneCheck
{
    const float TimeStep = 1 / 60f;
    const float LongestFlight = 45;         // seconds
    const float SceneSeconds = 150;
    const int Visits = 800;                 // of the same scene, to see how often a plane comes

    static readonly string[] AwkwardTexts =
    [
        BannerMessages.BuiltIn, "", " ", "I", "Alles Gute, Käthe! äöüß", "お誕生日おめでとう", "🎂 7! 🎈",
        new('W', BannerMessages.Longest),
    ];

    public static IEnumerable<CheckResult> Run(IReadOnlyList<Scene> scenes) =>
        AwkwardTexts.Select(CheckLetters)
            .Append(CheckBuiltIn())
            .Append(CheckLength())
            .Concat(scenes.Select(CheckFlight).OfType<CheckResult>());

    static CheckResult CheckLetters(string text)
    {
        var strips = Lettering.Cut(text, size: 1);
        bool hasInk = strips.Count > 0 || string.IsNullOrWhiteSpace(text);
        // The descender of a g goes below the line, and nothing is higher than one and a half letters.
        bool isGood = hasInk && strips.All(strip => strip.Right > strip.Left && IsInLine(strip.BottomLeft)
            && IsInLine(strip.BottomRight) && IsInLine(strip.TopLeft) && IsInLine(strip.TopRight));
        return new(isGood, $"banner \"{text}\": {strips.Count * 2} triangles", []);
    }

    /// <summary>It must be rare, whether or not there are other messages.</summary>
    static CheckResult CheckBuiltIn()
    {
        const int picks = 10_000;
        const float rare = 0.2f;
        var rng = new Random(1);
        float Share(string[] own) =>
            Enumerable.Range(0, picks).Count(_ => BannerMessages.Pick(own, rng) == BannerMessages.BuiltIn)
            / (float)picks;
        float alone = Share([]);
        float amongOthers = Share(["Hello", "Good morning"]);
        bool isGood = alone is > 0 and < rare && amongOthers is > 0 and < rare;
        return new(isGood, $"banner built in: {alone:0%} of the planes, {amongOthers:0%} if there are others", []);
    }

    static CheckResult CheckLength()
    {
        // A family of four is eleven characters for the computer, and one for us.
        const string family = "👨‍👩‍👧‍👧";
        string fits = string.Concat(Enumerable.Repeat(family, BannerMessages.Longest));
        var cleaned = BannerMessages.Clean([fits, fits + "!", "", "  ", " Hello\t"]);
        bool isGood = cleaned.SequenceEqual([fits, fits, "Hello"]) && !BannerMessages.IsTooLong(fits)
            && BannerMessages.IsTooLong(fits + "!") && !BannerMessages.IsTooLong(BannerMessages.BuiltIn);
        return new(isGood, $"banner messages have at most {BannerMessages.Longest} characters", []);
    }

    static bool IsInLine(float height) => height is > -0.6f and < 1.5f;

    static CheckResult? CheckFlight(Scene scene)
    {
        var stage = scene.Prepare(seed: 1, InSummer(hour: 12));
        if (stage.Airway is not { } airway) return null;
        using var plane = new BannerPlane(stage, airway, BannerMessages.BuiltIn, wait: 0);
        var clock = Stopwatch.StartNew();
        int frames = 0;
        for (float time = 0; time < plane.FlightSeconds; time += TimeStep)
        {
            plane.Update(TimeStep, mayStart: true, secondsLeft: float.MaxValue);
            frames++;
        }
        double cost = clock.Elapsed.TotalMilliseconds / frames;

        var settings = new Settings { BannerMessages = ["Hello"] };
        float share = CountPlanes(stage, settings, out bool isOnTime) / (float)Visits;
        bool staysHomeIfUnwanted = new Settings { Airplane = false }.PlaneChance == 0;
        bool isRareEnough = MathF.Abs(share - settings.PlaneChance) < 0.05f;
        bool staysHomeAtNight = stage.DayCycle == null || !FliesAtNight(scene);
        bool isGood = plane.FlightSeconds < LongestFlight && isRareEnough && staysHomeIfUnwanted && isOnTime
            && staysHomeAtNight;
        return new(isGood, $"{scene.Id,-16} plane needs {plane.FlightSeconds:0} seconds, {cost:0.00}ms/frame, "
            + $"comes in {share:0%} of the visits, on time {isOnTime}, home at night {staysHomeAtNight}", []);
    }

    /// <summary>How many visits have a plane, and whether the first few are gone before the scene ends.</summary>
    static int CountPlanes(Stage stage, Settings settings, out bool isOnTime)
    {
        const int flightsToWatch = 5;
        var rng = new Random(1);
        int count = 0;
        isOnTime = true;
        for (int visit = 0; visit < Visits; visit++)
        {
            using var plane = BannerPlane.Perhaps(stage, settings, rng, SceneSeconds);
            if (plane == null) continue;
            count++;
            if (count <= flightsToWatch) isOnTime &= FliesInTime(plane);
        }
        return count;
    }

    static bool FliesInTime(BannerPlane plane)
    {
        bool hasFlown = false;
        for (float time = 0; time < SceneSeconds; time += TimeStep)
        {
            plane.Update(TimeStep, mayStart: true, SceneSeconds - time);
            hasFlown |= plane.IsFlying;
        }
        return hasFlown && !plane.IsFlying;
    }

    static bool FliesAtNight(Scene scene)
    {
        var stage = scene.Prepare(seed: 1, InSummer(hour: 23));
        using var plane = new BannerPlane(stage, stage.Airway!, "Good night", wait: TimeStep / 2);
        plane.Update(TimeStep, mayStart: true, secondsLeft: float.MaxValue);
        return plane.IsFlying;
    }

    static LocalTime InSummer(int hour) =>
        LocalTime.At(new DateTime(2026, 6, 20, hour, 0, 0), LocalTime.ZoneOfPictures);
}
