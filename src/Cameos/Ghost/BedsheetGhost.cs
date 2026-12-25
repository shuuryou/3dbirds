using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos.Ghost;

/// <summary>
/// A ghost of the old school. It would so much like to frighten somebody, just once, and does everything right: the
/// moaning, the arms, the sudden appearance. Nobody even looks up. In the end somebody does get a terrible fright, and
/// that works better than anything before.
/// </summary>
/// <param name="grave">Where it lives, as (x, z).</param>
/// <param name="seat">Where it sits down when it all becomes too much: a point on something solid.</param>
/// <param name="wall">A spot at the foot of a wall that it has forgotten about.</param>
/// <param name="outOfWall">The direction in which that wall faces.</param>
/// <param name="stones">What it has to go around, as (x, z).</param>
public sealed class BedsheetGhost(Vector2 grave, Vector3 seat, Vector3 wall, Vector3 outOfWall,
    IReadOnlyList<Vector2> stones) : Cameo
{
    GhostActor? _ghost;
    Stage? _stage;
    OwlOnWatch? _owl;
    Screenplay? _script;
    bool _isNoticed;

    public override bool Done => _script is { IsOver: true };
    public override Vector3 Position => _ghost?.Position ?? default;
    public override bool IsNoticed => _isNoticed;

    public override void Start(Stage stage, Random rng)
    {
        _stage = stage;
        _owl = stage.Loners.OfType<OwlOnWatch>().FirstOrDefault();
        _ghost = new GhostActor(stage) { Stones = stones };
        _ghost.Appear(new Vector3(grave.X, 0, grave.Y));
    }

    public override void Enter(Flock flock)
    {
        if (_ghost != null && _stage != null) _script = new Screenplay(Play(_ghost, _stage, flock));
    }

    public override void Update(float dt)
    {
        _script?.Play(dt);
        _ghost?.Update(dt);
    }

    /// <summary>The peg is not see-through, so it goes with the solid things.</summary>
    public override void Draw(Renderer renderer) => _ghost?.Draw(renderer);

    /// <summary>
    /// The sheet has to wait until everything solid has been drawn. Seeing through something means mixing its color
    /// with what is already in the picture; whatever is drawn behind it later would simply be missing.
    /// </summary>
    public override void DrawTransparent(Renderer renderer) => _ghost?.DrawTransparent(renderer);

    public override void Dispose() => _ghost?.Dispose();

    // ---- The script ---------------------------------------------------------------------------------------

    IEnumerator<Beat> Play(GhostActor ghost, Stage stage, Flock flock)
    {
        var victim = FindVictim(stage, flock);
        var behindVictim = stage.OnGround(victim.Position.X + 0.3f, victim.Position.Z - 1.7f);
        var birds = victim.Position;
        var viewer = stage.View.Eye;

        // Midnight. It has practiced for this.
        ghost.LookAt(viewer);
        yield return ghost.Rise(2.8f, to: 0.25f);
        yield return ghost.Hold(0.8f, GhostPose.Wave);
        yield return ghost.LookToward(birds, 1.0f);
        yield return ghost.GlideTo(behindVictim);

        // First attempt. Classic, from behind.
        yield return ghost.LookToward(birds, 0.5f);
        yield return ghost.Hold(1.1f, GhostPose.Inhale, rate: 4);
        yield return ghost.Hold(1.9f, GhostPose.Boo, rate: 16, shiver: 0.03f);
        yield return ghost.Hold(1.3f, GhostPose.Float, rate: 3);
        yield return ghost.LookToward(birds, 1.0f);

        // Second attempt: out of the ground, right in the middle of them, and twice as large.
        yield return ghost.Rise(0.9f, to: GhostActor.Underground);
        yield return Beats.Wait(0.7f);
        ghost.Appear(birds + new Vector3(0.9f, 0, -0.9f));
        ghost.LookAt(viewer with { X = birds.X });
        ghost.TakePose(GhostPose.BigBoo, rate: 9);
        yield return ghost.Rise(0.45f, to: 0.35f);
        yield return ghost.Hold(0.9f, GhostPose.BigBoo, rate: 12, shiver: 0.05f);
        GetBoredLook(victim, ghost.Position);
        yield return ghost.Hold(1.3f, GhostPose.BigBoo, rate: 12, shiver: 0.05f);
        yield return ghost.Hold(0.6f, GhostPose.BigBoo with { Mouth = 0.6f });
        yield return ghost.Hold(1.8f, GhostPose.Deflated, rate: 2.2f);

        // You saw that. Please do not tell anybody.
        ghost.LookAt(viewer);
        yield return ghost.Hold(1.6f, GhostPose.Deflated with { Bow = 0.25f, Eyes = 1, Smile = -0.2f });
        yield return ghost.GlideTo(stage.OnGround(seat.X, seat.Z), GhostPose.Deflated, speed: 2.4f);
        yield return ghost.SitDown(seat, 2.6f);

        // There has been an owl on that stone all along.
        if (_owl is { } owl)
        {
            owl.Stare = ghost.Position;
            yield return Beats.Wait(1.5f);
            ghost.LookAt(owl.Position);
            yield return ghost.Hold(1.7f, GhostPose.Attentive, rate: 3);
            owl.WingsGoal = 1;
            yield return Beats.Wait(0.35f);
        }
        _isNoticed = true;
        flock.Scare(ghost.Position);
        yield return ghost.Jump(1.0f);

        // It could have gone through the wall. The sheet could not.
        _isNoticed = false;
        yield return ghost.RunInto(wall, outOfWall);
        yield return ghost.Hold(0.9f, GhostPose.Splat, rate: 40);
        if (_owl != null) _owl.WingsGoal = 0;
        yield return ghost.SlideDown(1.5f);
        yield return ghost.Hold(1.3f, GhostPose.Crumpled, rate: 5);
        if (_owl != null) _owl.Stare = null;

        // Where is the way out? And where are the eyes?
        yield return ghost.Grope(outOfWall, 2.2f);
        ghost.PutSheetOnWrong();
        yield return ghost.Hold(1.5f, GhostPose.Peek, rate: 4);
        yield return ghost.TurnSheet(1.3f);

        yield return ghost.GlideTo(stage.OnGround(grave.X + 1.7f * MathF.Sign(birds.X), grave.Y + 2.4f));

        // Nobody here any more. They are all over there, as far away as possible, and every one of them is staring. At
        // whom? ...No. Really?
        yield return ghost.LookToward(birds, 1.1f);
        _isNoticed = true;
        yield return ghost.LookToward(birds with { X = -birds.X }, 1.5f);
        ghost.LookAt(viewer);
        yield return ghost.Hold(0.8f, GhostPose.Attentive);
        yield return ghost.Rejoice(1.9f);
        yield return ghost.Hold(1.7f, GhostPose.Curtsy, rate: 5);
        yield return ghost.Hold(0.8f, GhostPose.Float);

        // That owl is looking again.
        if (_owl is { } sameOwl)
        {
            sameOwl.Stare = ghost.Position;
            yield return Beats.Wait(0.9f);
            ghost.LookAt(sameOwl.Position);
            yield return ghost.Hold(1.0f, GhostPose.Attentive with { Eyes = 1.25f }, rate: 6);
        }

        // Home, quickly. Four hundred years in that bed; it would find it in its sleep. And good night to you.
        yield return ghost.GlideTo(stage.OnGround(grave.X, grave.Y), speed: 4.5f);
        ghost.LookAt(viewer);
        yield return ghost.Hold(1.1f, GhostPose.Wave, rate: 7);
        yield return ghost.Rise(1.1f, to: GhostActor.Underground);
        if (_owl != null) _owl.Stare = null;
    }

    /// <summary>A bird on the ground with as many others around it as possible.</summary>
    static Bird FindVictim(Stage stage, Flock flock)
    {
        bool IsOnGround(Vector3 point) => MathF.Abs(point.Y - stage.Ground(point.X, point.Z)) < 0.1f;
        // Not too far away, and not so near that the ghost would fill the picture.
        bool IsWellPlaced(Vector3 point) => point.Z is > 4 and < 11 && MathF.Abs(point.X) < 12;

        var candidates = flock.Birds
            .Where(bird => IsOnGround(bird.Perch.Position) && IsWellPlaced(bird.Position))
            .ToList();
        int CountNeighbors(Bird bird) =>
            candidates.Count(other => Vector3.Distance(bird.Position, other.Position) < 4);
        return candidates.MaxBy(CountNeighbors) ?? flock.Birds[0];
    }

    /// <summary>One of them does look round. Then it finds something to eat, which is more important.</summary>
    static void GetBoredLook(Bird bird, Vector3 ghost)
    {
        RestingBehavior.LookAt(bird, ghost);
        bird.IdleTimer = 0.9f;
    }
}
