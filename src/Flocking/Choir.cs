using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Flocking;

/// <summary>
/// For a scene with a <see cref="Tune"/>. On some crossings a few birds are the notes: they land one after the other,
/// from left to right, and the rest of the flock leaves the stave to them. When all are seated they play what they have
/// written, and each bird hops when its note comes. The notes in the air are <see cref="FloatingNotes"/>. Times in
/// seconds.
/// </summary>
sealed class Choir(Tune tune, PerchMap perches, Random rng)
{
    const float Chance = 0.4f;              // per calm crossing toward the stave
    const float SecondsPerBeat = 0.5f;
    const float DeepBreath = 1.4f;          // between the last landing and the first note
    const float Applause = 3;               // sitting still afterward, so that the melody can be read
    const float HopSeconds = 0.34f;
    const float HopHeight = 0.24f;          // meters

    readonly List<Bird> _singers = [];      // number 3 sings note 3
    float _time;                            // since the first note; negative before it
    int _notesPlayed;

    /// <summary>From the last landing until the applause is over.</summary>
    public bool IsPerforming { get; private set; }

    /// <summary>How long the flock has to stay for the whole song.</summary>
    public float Length => DeepBreath + tune.Notes.Sum(note => note.Beats) * SecondsPerBeat + Applause;

    /// <summary>Whose note has come in this very step, and how many beats it lasts.</summary>
    public (Bird Singer, float Beats)? JustSung { get; private set; }

    /// <summary>Where the music comes from at the moment; everybody else looks there.</summary>
    public Vector3? Soloist => IsPerforming && _notesPlayed > 0 ? _singers[_notesPlayed - 1].Perch.Position : null;

    /// <summary>The flock sets out, so whatever was going on is over.</summary>
    public void Disband()
    {
        foreach (var singer in _singers)
        {
            singer.PromisedPerch = null;
            singer.IsWaitingItsTurn = false;
            singer.IsUnderOrders = false;
        }
        _singers.Clear();
        perches.Open(tune.Side);
        IsPerforming = false;
    }

    /// <summary>Perhaps chooses the birds for the notes.</summary>
    /// <param name="candidates">In the order in which they leave.</param>
    public void Audition(IReadOnlyList<Bird> candidates, int from, int birdsInFlock)
    {
        if (from == tune.Side || rng.NextSingle() >= Chance) return;
        int listeners = birdsInFlock - tune.Notes.Count;
        bool isRoomForListeners = perches.CountOutside(tune.Side, tune.Stave) > listeners;
        if (candidates.Count < tune.Notes.Count || !isRoomForListeners) return;

        perches.Close(tune.Side, tune.Stave);
        for (int i = 0; i < tune.Notes.Count; i++)
        {
            candidates[i].PromisedPerch = tune.Notes[i].Perch;
            _singers.Add(candidates[i]);
        }
    }

    /// <summary>Everybody has landed.</summary>
    public void Begin()
    {
        if (_singers.Count == 0) return;
        IsPerforming = true;
        _time = -DeepBreath;
        _notesPlayed = 0;
    }

    public void Update(float dt)
    {
        JustSung = null;
        if (IsPerforming) Play(dt);
        else TakeSeats();
    }

    void TakeSeats()
    {
        for (int i = 0; i < _singers.Count; i++)
        {
            var singer = _singers[i];
            singer.IsWaitingItsTurn = i > 0 && !IsNextWelcome(_singers[i - 1], tune.Notes[i - 1]);
            if (HasSeat(singer)) singer.IsUnderOrders = true;
        }
    }

    bool HasSeat(Bird singer) =>
        singer.Side == tune.Side && singer.Mode is BirdMode.Land or BirdMode.Perched && singer.PromisedPerch == null;

    /// <summary>They already come down in the rhythm of the song.</summary>
    bool IsNextWelcome(Bird previous, TuneNote note) =>
        HasSeat(previous) && (previous.Mode == BirdMode.Perched || previous.ModeTime > note.Beats * SecondsPerBeat);

    void Play(float dt)
    {
        _time += dt;
        float start = 0;
        for (int i = 0; i < _singers.Count; i++)
        {
            if (i == _notesPlayed && _time >= start)
            {
                _singers[i].HopOnTheSpot(HopHeight, HopSeconds);
                JustSung = (_singers[i], tune.Notes[i].Beats);
                _notesPlayed++;
            }
            start += tune.Notes[i].Beats * SecondsPerBeat;
        }
        if (_time < start + Applause) return;
        IsPerforming = false;
        foreach (var singer in _singers)
            singer.IsUnderOrders = false;
        _singers.Clear();
        perches.Open(tune.Side);
    }
}
