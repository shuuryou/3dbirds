namespace Birds3D.Cameos;

/// <summary>One line of a script: called every frame with dt, until it answers that it is finished.</summary>
public delegate bool Beat(float dt);

/// <summary>
/// Plays a script, one beat after the other. The script is a method with "yield return": it can pause in the middle
/// and carry on later. So an animation of forty seconds reads from top to bottom like the script of a film, instead
/// of as a tangle of timers and states.
/// </summary>
public sealed class Screenplay(IEnumerator<Beat> script)
{
    Beat? _beat;

    public bool IsOver { get; private set; }

    public void Play(float dt)
    {
        if (IsOver || _beat != null && !_beat(dt)) return;
        if (script.MoveNext()) _beat = script.Current;
        else IsOver = true;
    }
}
