using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos.Honeymoon;

/// <summary>
/// A gull of the flock that has seen a pizza go by. It flies to a seat on the boat, which does not wait for it, sits
/// down as if it had a ticket, and helps itself.
/// </summary>
/// <param name="seat">Where on the boat, in the space of the boat.</param>
/// <param name="slice">The number of its slice, or null for somebody who only came along for the ride.</param>
sealed class PizzaThief(Bird bird, FloatingBoat boat, Vector3 seat, Vector3 pizza, int? slice)
{
    const float LooksAround = 0.45f;        // seconds between sitting down and stealing
    const float BowSeconds = 0.26f;         // until its bill is down there
    const float GrabSeconds = 0.18f;
    const float MealBegins = 7;             // seconds after it has fled; by then it has landed somewhere quiet
    const float MealSeconds = 4;

    float _sitting;                         // seconds since it landed
    float _fled;                            // and since it left
    bool _hasBowed;

    public Bird Bird => bird;
    public int? Slice => slice;
    public bool IsAboard { get; private set; }

    /// <summary>It has what it came for.</summary>
    public bool IsServed => IsAboard && (slice == null || _sitting > LooksAround + BowSeconds + GrabSeconds + 0.3f);

    public void TakeOff()
    {
        bird.IsUnderOrders = true;
        bird.HeadYawGoal = 0;
        bird.FlyTo(boat.ToWorld(seat));
    }

    public void Update(float dt)
    {
        if (_fled > 0 || IsAboard && bird.Mode != BirdMode.Perched)
        {
            _fled += dt;
            return;
        }
        var place = boat.ToWorld(seat);
        if (bird.Mode == BirdMode.Land)
        {
            Follow(place);
            return;
        }
        if (bird.Mode != BirdMode.Perched) return;
        if (!IsAboard)
        {
            IsAboard = true;
            // The boat goes down under gulls of any size. A joke is not a matter of kilograms.
            boat.TakeOnBoard(seat, size: bird.Size / bird.Shrinkage);
        }
        // From now on its perch is a boat, so it goes where that goes, without lifting a foot.
        bird.Perch = new Perch(place, Vector3.UnitY);
        bird.Position = bird.Seat;
        _sitting += dt;
        if (slice != null) HelpItself();
    }

    /// <summary>
    /// A landing curve ends at a fixed place, but the boat is moving. So move the end of the curve along, to where the
    /// seat will be when the bird gets there.
    /// </summary>
    void Follow(Vector3 place)
    {
        float left = MathF.Max(bird.Curve.Duration - bird.ModeTime, 0);
        var end = place + boat.Velocity * left + new Vector3(0, bird.FootDrop, 0);
        bird.Curve = bird.Curve with { End = end, EndVelocity = boat.Velocity + new Vector3(0, -1.2f, 0) };
        var towardPizza = boat.ToWorld(pizza) - place;
        bird.SittingYaw = MathF.Atan2(towardPizza.X, towardPizza.Z + 0.35f);      // but never quite away from us
    }

    void HelpItself()
    {
        if (_hasBowed || _sitting < LooksAround) return;
        _hasBowed = true;
        bird.Peck = 1;
    }

    public void LookAt(Vector3 point) => RestingBehavior.LookAt(bird, point);

    /// <summary>
    /// Its slice, if it has one: in the tray, on the way up, or in its bill. That goes on in the air, and becomes less
    /// once it has landed.
    /// </summary>
    public (Matrix4x4 Place, float Size)? PlaceOfSlice(Matrix4x4 tray)
    {
        if (slice is not { } number) return null;
        float eaten = Mathematics.SmoothStep(MealBegins, MealBegins + MealSeconds, _fled);
        if (eaten >= 1) return null;
        var inTray = Pizza.InTray(number) * tray;
        float grabbed = Mathematics.SmoothStep(0, GrabSeconds, _sitting - LooksAround - BowSeconds);
        if (grabbed <= 0) return (inTray, 1);
        var inBill = InBill();
        return (grabbed >= 1 ? inBill : Matrix4x4.Lerp(inTray, inBill, grabbed), 1 - eaten);
    }

    /// <summary>By the point, with the crust hanging down in front.</summary>
    Matrix4x4 InBill()
    {
        var shape = bird.Species.Shape;
        var flyingTip = new Vector3(0, shape.HeadFlying.X - 0.12f * shape.HeadRadius,
            shape.HeadFlying.Y + 0.8f * shape.HeadRadius + shape.BillLength);
        var tip = Vector3.Lerp(bird.BillTip, Vector3.Transform(flyingTip, bird.Transform), bird.FlyingBlend);
        float swing = 0.12f * MathF.Sin(bird.FlapPhase) * bird.FlyingBlend;
        float yaw = bird.HeadYaw * (1 - bird.FlyingBlend);
        return Matrix4x4.CreateTranslation(0, 0, -0.07f)
            * Matrix4x4.CreateRotationZ(1.1f)               // on its side, or from here one would only see the edge
            * Matrix4x4.CreateRotationX(1.0f + swing)
            * Matrix4x4.CreateRotationY(yaw)
            * Matrix4x4.CreateFromQuaternion(bird.Rotation)
            * Matrix4x4.CreateTranslation(tip);
    }
}
