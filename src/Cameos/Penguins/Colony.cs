using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos.Penguins;

/// <summary>
/// The penguins on the shore. They never fly, so they are no part of the flock. They stand about, shuffle a little,
/// and look at things. One of them only ever looks up.
/// </summary>
public sealed class Colony : IInhabitant
{
    sealed class Resident(Penguin penguin, Vector2 home)
    {
        public Penguin Penguin { get; } = penguin;
        public Vector2 Home { get; } = home;
        public Vector2 Goal { get; set; } = home;
        public float UntilNextIdea { get; set; }
        public float FlapsUntil { get; set; }
    }

    readonly Random _rng;
    readonly List<Resident> _residents = [];
    float _time;

    /// <summary>The one with the goggles.</summary>
    public Penguin Pilot => _residents[0].Penguin;
    public IReadOnlyList<Penguin> Others { get; }

    /// <summary>True while a cameo tells them what to do. Afterward they go home by themselves.</summary>
    public bool IsDirected { get; set; }

    Colony(Stage stage, IReadOnlyList<Vector2> homes)
    {
        _rng = new Random(stage.Rng.Next());
        for (int i = 0; i < homes.Count; i++)
        {
            var feet = stage.OnGround(homes[i].X, homes[i].Y);
            float yaw = (_rng.NextSingle() - 0.5f) * 2;
            var penguin = new Penguin(stage, feet, yaw, size: i == 0 ? 1 : 0.86f + 0.16f * _rng.NextSingle(),
                isPilot: i == 0);
            _residents.Add(new Resident(penguin, homes[i]) { UntilNextIdea = 3 * _rng.NextSingle() });
        }
        Others = [.. _residents.Skip(1).Select(resident => resident.Penguin)];
    }

    /// <param name="homes">As (x, z); the first is the place of the pilot.</param>
    public static void Add(Stage stage, IReadOnlyList<Vector2> homes) =>
        stage.Inhabitants.Add(new Colony(stage, homes));

    /// <summary>Where this one belongs.</summary>
    public Vector2 HomeOf(Penguin penguin) => _residents.First(resident => resident.Penguin == penguin).Home;

    public void Update(float dt)
    {
        _time += dt;
        foreach (var resident in _residents)
        {
            if (!IsDirected) PassTime(resident, dt);
            resident.Penguin.Update(dt);
        }
    }

    void PassTime(Resident resident, float dt)
    {
        var penguin = resident.Penguin;
        bool isThere = penguin.WalkTo(resident.Goal, speed: 0.32f, dt);
        bool isFlapping = _time < resident.FlapsUntil;
        penguin.FlapRate = isFlapping ? 3.5f : 0;
        penguin.FlapWidth = isFlapping ? 0.35f : 0;
        penguin.RaiseGoal = isFlapping ? 1.0f : 0.14f;
        resident.UntilNextIdea -= dt;
        if (!isThere || resident.UntilNextIdea > 0) return;

        resident.UntilNextIdea = 1.2f + 3.5f * _rng.NextSingle();
        if (penguin.IsPilot) StudyTheSky(penguin);
        else HaveAnIdea(resident);
    }

    void HaveAnIdea(Resident resident)
    {
        var penguin = resident.Penguin;
        float choice = _rng.NextSingle();
        penguin.HeadPitchGoal = 0;
        if (choice < 0.55f)
        {
            penguin.HeadYawGoal = 2 * _rng.NextSingle() - 1;
        }
        else if (choice < 0.75f)
        {
            penguin.YawGoal = 1.8f * (_rng.NextSingle() - 0.5f);
            penguin.LookAhead();
        }
        else if (choice < 0.85f)
        {
            resident.FlapsUntil = _time + 1.2f;                 // everybody has to stretch now and then
        }
        else
        {
            var aside = new Vector2(_rng.NextSingle() - 0.5f, _rng.NextSingle() - 0.5f) * 0.6f;
            resident.Goal = resident.Home + aside;
            penguin.LookAhead();
        }
    }

    /// <summary>How do they do it?</summary>
    void StudyTheSky(Penguin pilot)
    {
        pilot.YawGoal = 0.35f + 0.5f * (_rng.NextSingle() - 0.5f);
        pilot.HeadYawGoal = 1.8f * (_rng.NextSingle() - 0.5f);
        pilot.HeadPitchGoal = -0.25f - 0.35f * _rng.NextSingle();
    }
}
