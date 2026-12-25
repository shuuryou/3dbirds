using System.Numerics;
using Birds3D.Cameos.BreadTime;
using Birds3D.Cameos.People;
using Birds3D.Engine;
using Birds3D.Scenery;
using Raylib_cs;
using static Birds3D.Cameos.Beats;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The old lady from the river buys a gingerbread heart. It is not for her. Her little friend has come along on her
/// hat, because snow is cold if one goes barefoot. They have looked at all the hearts, and it had to be this one.
/// </summary>
/// <param name="counter">Where she stands, on the ground.</param>
/// <param name="heart">The one that it had to be, where it hangs above the counter.</param>
sealed class LadyAtGingerbread(Occasion occasion, Vector3 from, Vector3 counter, Vector3 heart) : Guest(occasion)
{
    const float WalkSpeed = 1.45f;          // meters per second; it is cold
    const float HandToBill = 0.60f;         // meters
    const float HeartSize = 0.15f;          // half its width, in meters
    const float LightFromSnow = 0.5f;       // what lit snow adds to the light on her, as a share of it
    const int FreeHand = 1;                 // the left; the bag is in the other one

    static readonly Vector3 InFrontOfChest = new(0.10f, 0.80f, 0.34f);

    readonly Person _lady = new(PersonLook.Grandmother) { Spot = from, BagSide = -FreeHand };

    // It has a die of its own. The other guests take their numbers from the common one, one after the other, and with
    // one more in between all of them would do something else.
    readonly LittleFriend _friend = new(occasion.Stage, new Random(3));
    Mesh? _heart;
    bool _hasHeart;
    bool _isOnHat = true;
    float _time;

    /// <summary>
    /// That of whoever moves. A guest who stands still does not get every frame (see <see cref="Turn"/>), and a bird in
    /// the air needs them.
    /// </summary>
    public override Vector3 Position =>
        _isOnHat || _friend.IsSitting ? _lady.Spot + new Vector3(0, 1.4f, 0) : _friend.Position;

    /// <summary>There is something that everybody looks at.</summary>
    bool IsWatching => Focus is { } focus && focus != OwnBusiness;

    protected override IEnumerator<Beat> Play()
    {
        var way = Vector3.Normalize(counter - from);
        _lady.Yaw = _lady.YawGoal = MathF.Atan2(way.X, way.Z);
        _lady.HatSquashGoal = 0.5f;
        yield return _lady.WalkTo(counter, WalkSpeed);

        // Which one? That one.
        OwnBusiness = heart;
        _lady.YawGoal = MathF.Atan2(heart.X - counter.X, heart.Z - counter.Z);
        yield return Wait(0.9f);
        SendFriendDown();
        yield return Wait(1.3f);
        _lady.SetHand(FreeHand, new(0.22f, 1.22f, 0.40f));
        yield return Wait(1.3f);
        OwnBusiness = _friend.Position;
        yield return Wait(1.1f);
        _friend.Peck();                                         // a pigeon that nods
        yield return Wait(0.8f);
        OwnBusiness = heart;
        yield return Wait(0.8f);

        // Bought. Now out of the way of the others, and into the light.
        _hasHeart = true;
        _lady.SetHand(FreeHand, InFrontOfChest);
        _lady.YawGoal = 0.35f;
        OwnBusiness = null;
        yield return _lady.Beam(FreeHand, 1.8f);
        while (true)
        {
            yield return Wait(2.2f);
            yield return _ => !IsWatching;
            yield return LetTaste();
            yield return _lady.Beam(FreeHand, 1.6f);
            yield return Wait(2.5f);
        }
    }

    /// <summary>So that its bill is where her hand gets to.</summary>
    void SendFriendDown()
    {
        _isOnHat = false;
        _lady.HatSquashGoal = 0;
        var aside = Vector3.Normalize(new Vector3(0.85f, 0, 0.52f));
        var spot = counter + aside * (HandToBill + _friend.Bill.Ahead);
        _friend.HopDown(Occasion.Stage.OnGround(spot.X, spot.Z), yaw: MathF.Atan2(-aside.X, -aside.Z));
    }

    /// <summary>Down with the heart, one bite, and up again.</summary>
    Beat LetTaste()
    {
        const float biteAfter = 1.3f;
        const float upAfter = 2.3f;
        float elapsed = 0;
        bool hasBitten = false;
        var toFriend = _friend.Goal - _lady.Spot;
        _lady.YawGoal = MathF.Atan2(toFriend.X, toFriend.Z);
        return dt =>
        {
            elapsed += dt;
            if (elapsed < upAfter && !IsWatching)
            {
                OwnBusiness = _friend.Position;
                _lady.BendDownTo(_friend.Bill.Up);
                _lady.SetHand(FreeHand, _lady.FromWorld(_friend.BillTip));
                if (hasBitten || elapsed < biteAfter) return false;
                hasBitten = true;
                _friend.Peck();
                return false;
            }
            OwnBusiness = null;
            _lady.StandUp();
            _lady.SetHand(FreeHand, InFrontOfChest);
            _lady.YawGoal = 0.35f;
            return true;
        };
    }

    protected override void Live(float dt)
    {
        _time += dt;
        _lady.LookAt = Focus;
        if (IsWatching) Watch();
        _lady.Update(dt);
        _lady.LeaveTracks(Occasion.Stage);
        MoveFriend(dt);
    }

    /// <summary>Everybody else looks at us and wonders. She knows what one does when one sees somebody.</summary>
    void Watch()
    {
        _lady.SmileGoal = 1;
        bool seesUs = Focus == Occasion.Viewer;
        _lady.EyesClosedGoal = seesUs ? 1 : 0;
        if (_hasHeart) _lady.SetHand(FreeHand, seesUs ? Gestures.WavingHand(FreeHand, _time) : InFrontOfChest);
    }

    void MoveFriend(float dt)
    {
        if (_isOnHat)
        {
            _friend.RideOn(_lady.TopOfHat, _lady.Yaw);
        }
        else if (_friend.IsSitting)
        {
            _friend.LookAt(IsWatching && Focus is { } point ? point : _lady.HeadPosition);
        }
        _friend.Update(dt);
    }

    /// <summary>
    /// After dark the lamp of the stall is behind her, so we would only see her shadow side. But it also shines on the
    /// snow in front of her, and snow throws nearly all of it back. By day the whole sky does that already.
    /// </summary>
    float Brightness
    {
        get
        {
            float sunHeight = Occasion.Stage.DayCycle?.SunHeight ?? 0;       // degrees
            return 1 + LightFromSnow * Mathematics.SmoothStep(6, -2, sunHeight);
        }
    }

    public override void Draw(Renderer renderer)
    {
        _lady.Draw(renderer, Brightness);
        _friend.Draw(renderer);
        if (!_hasHeart) return;
        var inHand = Matrix4x4.CreateTranslation(0, HeartSize * 0.8f, 0.05f)
            * Matrix4x4.CreateRotationY(_lady.Yaw)
            * Matrix4x4.CreateTranslation(_lady.HandPosition(FreeHand));
        renderer.Draw(_heart ??= BakeHeart().Upload(), inHand);
    }

    /// <summary>As those above the counter, iced in white.</summary>
    static MeshBuilder BakeHeart()
    {
        var mesh = new MeshBuilder { Glow = 0.12f };
        StallGoods.AddHeart(mesh, default, HeartSize, Paint.Hex(0xFBF4E6));
        StallGoods.AddHeart(mesh, new(0, 0.003f, 0.008f), HeartSize * 0.78f, Paint.Hex(0xA05A28));
        return mesh;
    }

    public override void Dispose()
    {
        _lady.Dispose();
        _friend.Dispose();
        if (_heart is { } heartMesh) Raylib.UnloadMesh(heartMesh);
        _heart = null;
    }
}
