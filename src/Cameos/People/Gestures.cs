using System.Numerics;

namespace Birds3D.Cameos.People;

/// <summary>
/// Lines for a script that anybody can play who has two hands and a face. Each begins by setting goals for a
/// <see cref="Person"/>, and ends by taking them back.
/// </summary>
static class Gestures
{
    const float ContentSmile = 0.6f;        // what is left when nothing special is going on

    /// <summary>One hand next to the hat, to and fro.</summary>
    /// <param name="side">1 waves with the left hand, -1 with the right.</param>
    /// <param name="isBeaming">Shuts the eyes with pleasure. Not for somebody who wants to see who is leaving.</param>
    public static Beat Wave(this Person person, int side, float seconds, bool isBeaming = true)
    {
        const float hello = 0.3f;           // seconds in which one sees who it is, before the eyes shut
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            person.SetHand(side, WavingHand(side, elapsed));
            person.SmileGoal = 1;
            person.EyesClosedGoal = isBeaming && elapsed > hello ? 1 : 0;
            if (elapsed < seconds) return false;
            person.SetHand(side, null);
            Relax(person);
            return true;
        };
    }

    /// <summary>Where a hand that waves is at a moment.</summary>
    public static Vector3 WavingHand(int side, float time) =>
        new(side * (0.40f + 0.085f * MathF.Sin(time * 9.5f)), 1.33f, 0.14f);

    /// <summary>Smiles with the whole face, head a little to one side.</summary>
    public static Beat Beam(this Person person, int side, float seconds)
    {
        person.SmileGoal = 1;
        person.EyesClosedGoal = 1;
        person.HeadRollGoal = 0.13f * side;
        return dt =>
        {
            seconds -= dt;
            if (seconds > 0) return false;
            Relax(person);
            return true;
        };
    }

    /// <summary>Clap, clap, clap: that was the last of it.</summary>
    public static Beat DustHands(this Person person, float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float apart = 0.05f + 0.05f * MathF.Cos(elapsed * 14);
            person.LeftHandGoal = new(apart, 0.91f, 0.32f);
            person.RightHandGoal = new(-apart, 0.91f, 0.32f);
            if (elapsed < seconds) return false;
            person.LeftHandGoal = person.RightHandGoal = null;
            return true;
        };
    }

    static void Relax(Person person)
    {
        person.SmileGoal = ContentSmile;
        person.EyesClosedGoal = 0;
        person.HeadRollGoal = 0;
    }
}
