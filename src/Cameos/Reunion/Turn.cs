using System.Numerics;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// Saves work for a crowd. Most guests are built again from nothing every time they move an ear, which is fine for one
/// animal and a lot for fourteen. So whoever stands still does not get a turn in every frame, and then gets the time
/// of all the frames in between at once. Nobody sees that in a breath or a blink. Whoever walks gets every frame,
/// because there one does.
/// </summary>
/// <param name="number">Spreads the turns, so that not everybody has theirs in the same frame.</param>
/// <param name="pace">
/// One turn in this many frames while it stands still. The slower somebody is, and the further away, the more.
/// </param>
sealed class Turn(Cameo guest, int number, int pace)
{
    const float Slow = 0.5f;                // meters per second; a sloth or a tortoise also counts as standing

    Vector3 _lastPosition;
    float _speed = float.MaxValue;
    float _waited;                          // seconds since the last turn

    public Cameo Guest => guest;

    public void Update(float dt, int frame)
    {
        _waited += dt;
        // The cat is fast, but only because it is carried. By itself it sits as still as a cat can.
        bool isStanding = _speed < Slow || guest is CatOnCarousel;
        if (isStanding && (frame + number) % pace != 0 || _waited <= 0) return;
        guest.Update(_waited);
        _speed = Vector3.Distance(guest.Position, _lastPosition) / _waited;
        _lastPosition = guest.Position;
        _waited = 0;
    }
}
