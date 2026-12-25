using System.Numerics;
using Birds3D.Cameos.People;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos.BreadTime;

/// <summary>
/// An old lady comes to feed the pigeons. They know her, and they have been waiting. That is all there is to it: she
/// really is an old lady, and everybody gets something to eat. Needs a scene with a <see cref="Stage.Track"/> and
/// birds that walk.
/// </summary>
public sealed class PigeonLady : Cameo
{
    const float WalkSpeed = 1.00f;          // meters per second
    const float SeenFrom = 7.5f;            // meters before she stops, the first of them come to meet her
    const float HandToBill = 0.60f;         // meters from her to where a bill gets its bread
    const float TowardUs = 1.7f;           // meters

    readonly Person _lady = new(PersonLook.Grandmother);
    readonly Screenplay _script;
    BreadCrumbs? _crumbs;
    LittleFriend? _friend;
    HungryGuests? _guests;
    Random _rng = new(0);
    Stage? _stage;

    Vector3 _home;                          // where she comes from and goes back to
    Vector3 _stop;                          // where she feeds the birds
    Vector3 _towardBirds;                  // length 1
    Vector3 _homeward;                     // the same
    bool _isNoticed;
    bool _isFriendAtHeel = true;
    bool _hasPieceInHand;                   // the good piece, for the small one
    float _paradeSpeed;

    public PigeonLady() => _script = new Screenplay(Play());

    public override bool Done => _script.IsOver;
    public override bool IsNoticed => _isNoticed;
    public override Vector3 Position => _lady.HeadPosition;

    /// <summary>The hand without the bag. It is the one on the side of the birds when she turns to us.</summary>
    int FreeHand => -_lady.BagSide;

    Vector3 Viewer => _stage?.View.Eye ?? default;

    public override void Start(Stage stage, Random rng)
    {
        _stage = stage;
        _rng = new Random(rng.Next());
        _friend = new LittleFriend(stage, new Random(rng.Next()));
    }

    /// <summary>She comes from the side without birds, stops where they begin, and goes back the same way.</summary>
    public override void Enter(Flock flock)
    {
        if (_stage is not { Track: var (left, right) } stage || _friend == null)
            throw new InvalidOperationException("The old lady needs a scene with a Track.");
        (_home, var far) = flock.Side == 0 ? (right, left) : (left, right);
        _towardBirds = Vector3.Normalize(far - _home);
        // In the middle, and a few steps nearer to us than the path: this is about her face.
        _stop = Vector3.Lerp(_home, far, 0.53f) + new Vector3(0, 0, TowardUs);
        _homeward = Vector3.Normalize(_home - _stop);
        _crumbs = new BreadCrumbs(stage, eater: flock.Birds.Average(bird => bird.Size));
        _guests = new HungryGuests(stage, flock, _crumbs, _rng);
        _lady.Spot = _home;
        _lady.Yaw = _lady.YawGoal = YawOf(_towardBirds);
        _lady.BagSide = _towardBirds.X < 0 ? 1 : -1;
        _friend.AppearAt(_home - _towardBirds * AtHeel(_friend), _lady.Yaw);
    }

    // ---- The script ---------------------------------------------------------------------------------------

    IEnumerator<Beat> Play()
    {
        var (stage, friend, guests) = (_stage, _friend, _guests);
        if (stage == null || friend == null || guests == null)
            throw new InvalidOperationException("Enter comes first.");

        // She comes every day at this hour. They have seen her before she has seen them.
        yield return Beats.Together(_lady.WalkTo(_stop, WalkSpeed), CallGuests(guests));
        _lady.YawGoal = _towardBirds.X * 0.45f;
        SendFriendBeside(friend);
        _lady.LookAt = _stop + _towardBirds * 2.6f + new Vector3(0, 0.6f, 4.5f);
        yield return _lady.Wave(FreeHand, 1.7f);

        // Something for everybody.
        yield return Throw(guests);
        yield return Beats.Wait(0.5f);
        yield return Throw(guests);
        yield return Beats.Wait(1.5f);

        // One of them would like to know what else is in that bag. A lady does not notice such a thing.
        yield return _ => guests.IsSomebodyOnHat || guests.SendOneToHat(_lady);
        yield return FeelWeight(guests.WeightOnHat);
        _lady.LookAt = Viewer;
        _lady.EyesUpGoal = 1;
        yield return Beats.Wait(1.2f);
        _lady.EyesUpGoal = 0;
        yield return Beats.Wait(0.8f);
        yield return _lady.Beam(FreeHand, 1.5f);

        // Everybody? The smallest one has waited all this time, and said nothing.
        _lady.LookAt = friend.Position;
        _lady.YawGoal = YawOf(friend.Position - _stop);
        yield return Beats.Wait(0.9f);
        yield return TakeFromBag(0.7f);
        _hasPieceInHand = true;
        yield return BendDownTo(friend);
        yield return Beats.Wait(0.5f);
        _lady.StandUp();
        _lady.SetHand(FreeHand, null);
        _lady.LookAt = friend.Position;
        yield return _lady.Beam(FreeHand, 1.5f);

        // Time to go home. She has company: where that piece came from, there may be more.
        guests.FallIn(_stop, _homeward);
        _lady.LookAt = Viewer;
        SendFriendAround(friend);
        yield return _lady.DustHands(1.5f);
        _lady.LookAt = _stop + _towardBirds * 1.5f;    // is everybody ready?
        yield return guests.WaitForLine(3.5f);
        _lady.LookAt = null;
        _isFriendAtHeel = true;
        yield return TurnToward(_homeward, 0.9f);
        _paradeSpeed = guests.ComfortableSpeed;
        yield return _lady.WalkTo(Vector3.Lerp(_stop, _home, 0.38f), guests.ComfortableSpeed);
        _paradeSpeed = 0;

        // Goodbye! Until tomorrow.
        _lady.YawGoal = -_towardBirds.X * 0.15f;
        _lady.LookAt = Viewer;
        _isFriendAtHeel = false;
        friend.Goal = _lady.Spot - _homeward * (0.45f + 0.5f * friend.Size) + new Vector3(0, 0, 0.30f);
        friend.YawThere = -_towardBirds.X * 0.5f;
        yield return Beats.Wait(0.8f);
        yield return _lady.Wave(FreeHand, 1.6f);
        guests.FlyAway(_lady.Spot, _homeward);
        _lady.HatSquashGoal = 0;
        yield return Beats.Together(
            _lady.Wave(FreeHand, 2.6f, isBeaming: false),
            WatchThemGo(guests, 2.6f));

        // One of them has not flown away. That one never does.
        _lady.LookAt = friend.Position;
        yield return Beats.Wait(1);
        _lady.LookAt = null;
        _isFriendAtHeel = true;
        yield return _lady.WalkTo(_home, WalkSpeed);
    }

    // ---- With the birds -----------------------------------------------------------------------------------

    Beat CallGuests(HungryGuests guests) => _ =>
    {
        if (Vector3.Distance(_lady.Spot, _stop) > SeenFrom) return false;
        _isNoticed = true;
        guests.Invite(_stop, _towardBirds.X);
        return true;
    };

    /// <summary>Into the bag, back, and out in a wide arc. The crumbs leave when the hand is at its fastest.</summary>
    Beat Throw(HungryGuests guests)
    {
        float elapsed = 0;
        bool isThrown = false;
        return dt =>
        {
            elapsed += dt;
            bool isInBag = elapsed < 0.55f;
            _lady.SetHand(_lady.BagSide, isInBag ? BagInFront : null);
            _lady.SetHand(FreeHand, isInBag ? InBag : elapsed < 1.15f ? new(FreeHand * 0.42f, 1.08f, 0.34f) : null);
            if (!isThrown && elapsed > 0.80f)
            {
                isThrown = true;
                foreach (var place in guests.WhereToThrow())
                    _crumbs?.ThrowTo(_lady.HandPosition(FreeHand), place, seconds: 0.55f + 0.25f * _rng.NextSingle());
            }
            return elapsed > 1.5f;
        };
    }

    Vector3 BagInFront => new(_lady.BagSide * 0.15f, 0.82f, 0.27f);
    Vector3 InBag => BagInFront + new Vector3(-_lady.BagSide * 0.03f, -0.07f, 0.02f);

    Beat TakeFromBag(float seconds)
    {
        _lady.SetHand(_lady.BagSide, BagInFront);
        _lady.SetHand(FreeHand, InBag);
        return Beats.Wait(seconds);
    }

    /// <summary>One feels that in the knees.</summary>
    /// <param name="weight">0 is a feather, 1 a proper town pigeon.</param>
    Beat FeelWeight(float weight)
    {
        _lady.HatSquashGoal = weight;
        _lady.SquatGoal = 0.045f * weight;
        float left = 0.35f;
        return dt =>
        {
            left -= dt;
            if (left > 0) return false;
            _lady.SquatGoal = 0;
            return true;
        };
    }

    /// <summary>
    /// The small one stands on her other side, where nothing ever lands, and so that its bill is where her hand gets.
    /// </summary>
    void SendFriendBeside(LittleFriend friend)
    {
        _isFriendAtHeel = false;
        var aside = Vector3.Normalize(new Vector3(-_towardBirds.X * 0.80f, 0, 0.55f));
        friend.Goal = _stop + aside * (HandToBill + friend.Bill.Ahead);
        friend.YawThere = YawOf(-aside);
    }

    /// <summary>Past her toes to the other side, because its place is behind her, and she is about to turn.</summary>
    void SendFriendAround(LittleFriend friend)
    {
        friend.Goal = _stop + new Vector3(_towardBirds.X * 0.25f, 0, 0.45f + friend.Size);
        friend.YawThere = YawOf(_towardBirds);
    }

    /// <summary>Down to where the bill is, and wait until the piece has changed hands.</summary>
    Beat BendDownTo(LittleFriend friend)
    {
        const float reachedAfter = 1.3f;
        const float takenAfter = 0.27f;         // the time a peck needs to get to the bottom
        float elapsed = 0;
        bool isPecking = false;
        _lady.BendDownTo(friend.Bill.Up);
        _lady.SetHand(_lady.BagSide, null);
        return dt =>
        {
            elapsed += dt;
            _lady.LookAt = friend.BillTip;
            if (_hasPieceInHand)
                _lady.SetHand(FreeHand, _lady.FromWorld(friend.BillTip + new Vector3(0, -0.03f, 0)));
            if (!isPecking && elapsed > reachedAfter)
            {
                isPecking = true;
                friend.Peck();
            }
            if (elapsed < reachedAfter + takenAfter) return false;
            _hasPieceInHand = false;
            friend.TakeBread();
            return true;
        };
    }

    Beat WatchThemGo(HungryGuests guests, float seconds) => dt =>
    {
        _lady.LookAt = guests.MiddleOfFlock;
        return (seconds -= dt) <= 0;
    };

    Beat TurnToward(Vector3 direction, float seconds)
    {
        _lady.YawGoal = YawOf(direction);
        return Beats.Wait(seconds);
    }

    static float YawOf(Vector3 direction) => MathF.Atan2(direction.X, direction.Z);

    // ---- Every frame --------------------------------------------------------------------------------------

    public override void Update(float dt)
    {
        _script.Play(dt);
        _lady.Update(dt);
        _crumbs?.Update(dt);
        _guests?.Update(dt, _lady.HeadPosition);
        _guests?.CarryOnHat(_lady);
        _guests?.Follow(dt, _paradeSpeed);
        if (_friend is { } friend) MoveFriend(friend, dt);
        if (_stage is { } stage) _lady.LeaveTracks(stage);
    }

    /// <summary>How far behind her heels it stops, in meters: near, but not under her coat.</summary>
    static float AtHeel(LittleFriend friend) => 0.30f + 0.5f * friend.Size;

    void MoveFriend(LittleFriend friend, float dt)
    {
        if (_isFriendAtHeel)
        {
            var ahead = new Vector3(MathF.Sin(_lady.Yaw), 0, MathF.Cos(_lady.Yaw));
            friend.Goal = _lady.Spot - ahead * AtHeel(friend);
            friend.YawThere = _lady.Yaw;
            friend.LookAhead();
        }
        else if (friend.IsThere)
        {
            friend.LookAt(_lady.HeadPosition);
        }
        friend.Update(dt);
    }

    public override void Draw(Renderer renderer)
    {
        _lady.Draw(renderer);
        _friend?.Draw(renderer);
        _crumbs?.Draw(renderer);
        if (_hasPieceInHand && _friend is { } friend)
            BreadCrumbs.DrawBread(renderer, _lady.HandPosition(FreeHand) + new Vector3(0, 0.03f, 0), friend.Size,
                size: 2);
    }

    public override void Dispose()
    {
        _lady.Dispose();
        _friend?.Dispose();
    }
}
