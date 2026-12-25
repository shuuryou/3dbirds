using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.Tea;

/// <summary>
/// The most dangerous place on the lawn: a garden hose. Here the tray leans, and whatever stands on it wants to go
/// downhill.
/// </summary>
sealed class HoseCrossing(TeaCarrier carrier)
{
    const float Edge = 0.36f;               // in units of the tray: a third of the saucer is past the rim
    const float OverEdge = 0.20f;           // radians that the cup then leans out
    const float High = 0.115f;              // in shell lengths: a foot that clears the hose
    const float Highest = High * 1.2f;

    TeaService Service => carrier.Service;

    /// <summary>
    /// Four feet, one after the other. The tray leans back and the cup goes with it; the tray leans forward, and the
    /// cup goes with that as well, until a third of the saucer hangs over the rim. Now nobody breathe.
    /// </summary>
    /// <param name="hose">How far along the way it lies, in meters.</param>
    /// <param name="pace">Meters per second.</param>
    public Beat Cross(float hose, float pace)
    {
        var script = new Screenplay(Steps());
        return dt =>
        {
            script.Play(dt);
            return script.IsOver;
        };

        IEnumerator<Beat> Steps()
        {
            yield return carrier.Look(yaw: 0, pitch: -0.75f, seconds: 1.1f);
            yield return LiftLeg(0, High, pitch: 0.05f, seconds: 0.9f);
            yield return Beats.Together(LiftLeg(1, High, pitch: 0.12f, seconds: 0.9f), SlideCup(-0.10f, 0.5f));
            carrier.HeadPitchGoal = 0;
            yield return carrier.WalkTo(hose + TeaCarrier.FrontFeet - 0.23f, pace * 0.8f);
            yield return Beats.Together(LiftLeg(2, High * 1.1f, pitch: -0.10f, seconds: 0.9f), SlideCup(0.12f, 0.9f));
            yield return Beats.Together(LiftLeg(3, Highest, pitch: -0.17f, seconds: 0.9f, isHeld: true),
                SlideCup(Edge, 0.8f));

            // There it stays: one hind leg in the air, and the cup at the edge of the world.
            yield return Beats.Together(TiltCup(OverEdge, 0.35f), carrier.Look(yaw: 0, pitch: 0.55f, seconds: 0.4f));
            yield return Teeter(1.5f);
            yield return Beats.Together(LowerLeg(3, pitch: 0.13f, seconds: 1.6f), TiltCup(0, 1.1f));
            yield return SlideCup(0.02f, 1.0f);
            yield return Beats.Together(LowerLeg(3, pitch: 0, seconds: 0.6f), carrier.Blink(0.9f));
            carrier.HeadPitchGoal = 0;
        }
    }

    /// <param name="leg">See <see cref="Tortoise.Lift"/>.</param>
    /// <param name="isHeld">Keeps it up there.</param>
    Beat LiftLeg(int leg, float height, float pitch, float seconds, bool isHeld = false)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            carrier.LeanGoal = pitch;
            float up = SmoothStep(0, seconds * 0.45f, elapsed);
            float down = isHeld ? 1 : SmoothStep(seconds, seconds * 0.6f, elapsed);
            carrier.StepOver(leg, height * up * down, meters: 0.09f * dt / seconds);
            return elapsed >= seconds;
        };
    }

    Beat LowerLeg(int leg, float pitch, float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            carrier.LeanGoal = pitch;
            float height = pitch == 0 ? 0 : Highest * SmoothStep(seconds, 0, elapsed);
            carrier.StepOver(leg, height, meters: 0);
            return elapsed >= seconds;
        };
    }

    /// <summary>Something on a slope starts slowly and gets faster, and then there is an end to the slope.</summary>
    Beat SlideCup(float to, float seconds)
    {
        float from = float.NaN;
        float elapsed = 0;
        return dt =>
        {
            if (float.IsNaN(from)) from = Service.CupShift;
            elapsed += dt;
            float share = MathF.Min(elapsed / seconds, 1);
            Service.CupShift = float.Lerp(from, to, share * share);
            return share >= 1;
        };
    }

    Beat TiltCup(float to, float seconds) =>
        Beats.Slide(seconds, Service.CupTilt, to, angle => Service.CupTilt = angle);

    Beat Teeter(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            Service.CupTilt = OverEdge + 0.07f * MathF.Sin(elapsed * 9) * SmoothStep(0, 0.3f, elapsed);
            return elapsed >= seconds;
        };
    }
}
