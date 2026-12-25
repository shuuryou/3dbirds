using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.TimeOfDay;

/// <summary>What a scene looks like while the sun stands at one certain height.</summary>
/// <param name="SunHeight">In degrees; negative after sunset.</param>
public readonly record struct KeyMoment(float SunHeight, Look Look);

/// <summary>
/// The houses all around that are not in the picture. Before the sun gets to the ground it has to climb over them.
/// </summary>
/// <param name="Eaves">
/// Their height in meters, up to where the roofs begin, in every compass direction. Below zero is a place where the
/// land falls away, or a street that leads out of town.
/// </param>
/// <param name="Distance">Meters from the middle of the scene.</param>
/// <param name="HouseWidth">Meters; 0 for hills with trees, which have no gables.</param>
public readonly record struct Surroundings(Func<float, float> Eaves, float Distance, float HouseWidth);

/// <summary>
/// Lets a scene follow the clock. The <see cref="Almanac"/> says where the sun stands, and that decides everything
/// else: the direction of the light, the colors of the sky, which windows are lit.
/// <para>
/// How a scene looks is not computed. Light at dusk is a matter of taste, so a painter comes first: a scene describes a
/// handful of key moments by hand, each at a height of the sun, and we blend from one to the next. That is how
/// animation films are made, too. Morning and evening each have a row of their own, because dawn is cool and
/// clear, and the evening has a whole day of dust and smoke in the air.
/// </para>
/// </summary>
public sealed class DayCycle
{
    /// <summary>
    /// The sun is gone when its upper edge is. Here the light changes hands. All key moments have a sun without power
    /// at exactly this height, so nobody sees that the shadows jump from one side to the other: there are none.
    /// </summary>
    public const float Sunset = -0.3f;

    /// <summary>Where the last trace of day is gone from the sky.</summary>
    const float FullNight = -12;

    /// <summary>Degrees above the horizon from which no house around us can take the sun away.</summary>
    const float ClearOfRoofs = 30;

    Households? _households;

    /// <summary>
    /// Degrees from north over east: which way the camera looks. A town cannot turn, so this is for ever, and it
    /// decides what kind of light every hour gets.
    /// </summary>
    public required float Facing { get; init; }

    /// <summary>From the lowest sun to the highest.</summary>
    public required KeyMoment[] Morning { get; init; }
    public required KeyMoment[] Evening { get; init; }

    /// <summary>
    /// Points toward what gives things a side at night. It is not the moon in the sky, that would be too much to ask
    /// of it: new moon would leave us in the dark.
    /// </summary>
    public required Vector3 NightLight { get; init; }

    public Surroundings? Surroundings { get; init; }

    /// <summary>All lights that somebody has to switch on.</summary>
    public Switchboard Lights { get; } = new();

    /// <summary>For the windows of a whole town. A farm can do without.</summary>
    public Households Households => _households ??= new Households(Lights);

    /// <summary>
    /// A cloud in front of the sun, 0..1, for a guest who wants his own light to be seen. At night there is nothing for
    /// it to do.
    /// </summary>
    public float PassingCloud { get; set; }

    /// <summary>
    /// For whoever finds the main switch, 0..1: see <see cref="Switchboard.Update"/>. It only works by day. At night
    /// the town is lit as it should be, and those who sleep may sleep.
    /// </summary>
    public float MainSwitch { get; set; }

    /// <summary>Degrees.</summary>
    public float SunHeight { get; private set; }

    /// <summary>True while the light comes from the real sun, and not from <see cref="NightLight"/>.</summary>
    public bool IsSunUp => SunHeight > Sunset;

    /// <summary>Call in every frame. The light and the lamps of the stage are up to date afterward.</summary>
    public void Update(Stage stage)
    {
        var time = stage.Now;
        var sun = Almanac.Sun(time);
        SunHeight = (float)sun.Height;
        Lights.Update(time, SunHeight, MainSwitch * Mathematics.SmoothStep(-6, 0, SunHeight));

        var towardSun = sun.AsSeenFacing(Facing);
        var look = LookBlend.Mix(LookAt(Morning), LookAt(Evening), ShareOfEvening(time));
        look = look with
        {
            SunDirection = IsSunUp ? towardSun : NightLight,
            GlowDirection = GlowDirection(towardSun),
            Daybreak = IsSunUp ? ShadeOfSurroundings((float)sun.Compass) : null,
            Moon = MoonAt(time, towardSun),
            Exposure = look.Exposure * AgainstTheLight(towardSun),
        };
        stage.Look = PassingCloud > 0 ? Dimmed(look) : look;
    }

    /// <summary>Finds the two key moments on either side of the sun as it stands now.</summary>
    Look LookAt(KeyMoment[] moments)
    {
        if (SunHeight <= moments[0].SunHeight) return moments[0].Look;
        for (int i = 1; i < moments.Length; i++)
        {
            var (lowerHeight, lower) = moments[i - 1];
            var (upperHeight, upper) = moments[i];
            if (SunHeight > upperHeight) continue;
            return LookBlend.Mix(lower, upper, (SunHeight - lowerHeight) / (upperHeight - lowerHeight));
        }
        return moments[^1].Look;
    }

    /// <summary>
    /// 0 in the morning, 1 in the evening. In between it needs time to change its mind: around noon, and in the small
    /// hours after midnight. Until midnight it is still the evening.
    /// </summary>
    static float ShareOfEvening(LocalTime time)
    {
        // The sun knows nothing of daylight saving time.
        double byTheSun = (time.Universal.TimeOfDay + time.AheadInWinter).TotalHours % 24;
        float hours = (float)((byTheSun + 24) % 24);
        return hours < 6
            ? Mathematics.SmoothStep(3.5f, 0, hours)
            : Mathematics.SmoothStep(10.5f, 13.5f, hours);
    }

    /// <summary>
    /// When the sun stands behind the houses, they turn their dark side to us. A photographer opens the lens a little
    /// further then, and so does the eye.
    /// </summary>
    float AgainstTheLight(Vector3 towardSun) =>
        1 + 0.45f * MathF.Max(-towardSun.Z, 0) * Mathematics.SmoothStep(-3, 5, SunHeight);

    /// <summary>
    /// The glow stays with the sun, also after it has set. By the time there is no glow left, it moves over to the
    /// light of the night, because the clouds are shaded from there.
    /// </summary>
    Vector3 GlowDirection(Vector3 towardSun)
    {
        float night = Mathematics.SmoothStep(FullNight + 3, FullNight, SunHeight);
        if (night >= 1) return Vector3.Normalize(NightLight);
        var between = Vector3.Lerp(towardSun, Vector3.Normalize(NightLight), night);
        return between.LengthSquared() < 1e-6f ? Vector3.UnitY : Vector3.Normalize(between);
    }

    /// <summary>
    /// In the evening the shadow of the town climbs up the houses, and in the end only the church still has sun. How
    /// high it stands is a triangle: the roofs over there, the distance, and the angle at which the light comes down.
    /// </summary>
    Daybreak? ShadeOfSurroundings(float compass)
    {
        if (Surroundings is not { } around || SunHeight > ClearOfRoofs) return null;
        float falls = around.Distance * MathF.Tan(MathF.Max(SunHeight, 0) * MathF.PI / 180);
        return new Daybreak(around.Eaves(compass) - falls, Sinks: 0, Softness: 0.7f, around.HouseWidth);
    }

    /// <summary>By day it is pale, because it has to compete with the sky.</summary>
    MoonInSky? MoonAt(LocalTime time, Vector3 towardSun)
    {
        var moon = Almanac.Moon(time);
        if (moon.Height < 0) return null;
        float power = float.Lerp(0.9f, 0.35f, Mathematics.SmoothStep(-8, 5, SunHeight));
        return new MoonInSky(moon.AsSeenFacing(Facing), towardSun, Radius: 0.62f, Paint.Hex(0xF4EEDC), power);
    }

    /// <summary>
    /// A cloud takes away most of the sun, and of the light from the sky a good part. The higher the sun, the more
    /// there is to take.
    /// </summary>
    Look Dimmed(Look look)
    {
        float cloud = PassingCloud * Mathematics.SmoothStep(Sunset, 9, SunHeight);
        return look with
        {
            SunPower = look.SunPower * (1 - 0.88f * cloud),
            Exposure = look.Exposure * (1 - 0.46f * cloud),
            GlassShine = look.GlassShine * (1 - 0.6f * cloud),
        };
    }
}
