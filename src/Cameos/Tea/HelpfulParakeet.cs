using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos.Tea;

/// <summary>
/// One bird of the flock that means well. It sits down on the tray, and thinks that the tea could do with some sugar.
/// </summary>
sealed class HelpfulParakeet(Flock flock, TeaCarrier carrier, SugarAccident accident)
{
    const float PeckTime = 0.27f;           // seconds until the bill is at the bottom of a peck

    Bird? _bird;
    bool _hasLump;

    public Vector3? Position => _bird?.Position;

    /// <summary>
    /// On the front rim, with its face to the cup. So its tail hangs down before the eyes of the driver.
    /// </summary>
    Perch Seat
    {
        get
        {
            var tray = carrier.TrayPlace;
            var facing = Vector3.TransformNormal(-Vector3.UnitZ, tray) with { Y = 0 };
            return new Perch(Vector3.Transform(TeaService.FrontRim, tray), Vector3.UnitY, Vector3.Normalize(facing));
        }
    }

    public void LookAt(Vector3 point)
    {
        if (_bird is { } bird) RestingBehavior.LookAt(bird, point);
    }

    /// <summary>From here on the flock may have it back.</summary>
    public void Resign() => _bird = null;

    // ---- What it does -------------------------------------------------------------------------------------

    /// <summary>The nearest one comes. The tortoise watches it for so many seconds.</summary>
    public Beat Come(float seconds)
    {
        return dt =>
        {
            _bird ??= SendNearest();
            carrier.Target = _bird?.Position;
            return _bird == null || (seconds -= dt) <= 0;
        };
    }

    Bird? SendNearest()
    {
        var bird = flock.Birds
            .Where(bird => bird.Mode == BirdMode.Perched)
            .MinBy(bird => Vector3.Distance(bird.Position, carrier.Spot));
        if (bird == null) return null;
        bird.IsUnderOrders = true;              // from here on it does what it is told, for once
        bird.FlyTo(Seat);
        FaceCup(bird);
        return bird;
    }

    void FaceCup(Bird bird)
    {
        if (Seat.Facing is { } facing) bird.SittingYaw = MathF.Atan2(facing.X, facing.Z);
    }

    /// <summary>The whole tray gives way a little when it sits down, and the tea notices.</summary>
    public Beat SitDown() => _ =>
    {
        if (_bird is not { Mode: BirdMode.Perched }) return _bird == null;
        carrier.Service.Plop();
        carrier.LeanGoal = -0.03f;
        return true;
    };

    /// <summary>One lump. It comes up with it in its bill.</summary>
    public Beat TakeSugar()
    {
        float elapsed = 0;
        return dt =>
        {
            if (_bird is not { } bird) return true;
            if (elapsed == 0) Peck(bird, yaw: 0.35f);
            elapsed += dt;
            carrier.Face(yaw: 0.45f, pitch: 0.10f);
            if (elapsed > PeckTime) _hasLump = true;
            return elapsed >= 0.8f;
        };
    }

    /// <summary>Left, and at us. Everybody is watching? Good.</summary>
    public Beat LookRound(float seconds, Vector3 viewer)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            if (elapsed > seconds * 0.35f) LookAt(viewer);
            else Turn(-0.9f);
            return elapsed >= seconds;
        };
    }

    public Beat DropSugar()
    {
        float elapsed = 0;
        return dt =>
        {
            if (_bird is not { } bird) return true;
            if (elapsed == 0) Peck(bird, yaw: 0);
            elapsed += dt;
            if (_hasLump && elapsed > PeckTime)
            {
                _hasLump = false;
                accident.Begin(bird.BillTip, carrier.TrayPlace);
            }
            return !_hasLump && !accident.IsLumpFalling;
        };
    }

    static void Peck(Bird bird, float yaw)
    {
        bird.Peck = 1;
        bird.HeadYawGoal = yaw;
    }

    /// <summary>The head only, in radians to its left.</summary>
    public void Turn(float yaw)
    {
        if (_bird is { } bird) bird.HeadYawGoal = yaw;
    }

    // ---- Every frame --------------------------------------------------------------------------------------

    /// <summary>Whoever sits on something that moves gets a new perch in every frame.</summary>
    public void Update()
    {
        if (_bird is not { Mode: BirdMode.Perched } bird) return;
        bird.Perch = Seat;
        FaceCup(bird);
    }

    public void Draw(Renderer renderer)
    {
        if (_hasLump && _bird is { } bird) carrier.Service.DrawLump(renderer, bird.BillTip, turn: 0.4f);
    }
}
