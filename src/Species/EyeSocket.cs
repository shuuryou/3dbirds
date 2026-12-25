using System.Numerics;

namespace Birds3D.Species;

/// <summary>
/// The place of an eye on the skin. <see cref="At"/> measures from there along the skin, so whatever is put together
/// with it bends with the head.
/// </summary>
/// <param name="station">Where on the <see cref="BirdSkin"/>: which ring...</param>
/// <param name="angle">...and how far around it, in radians. 0 is the crown, and the left side is positive.</param>
sealed class EyeSocket(BirdSkin skin, float station, float angle)
{
    readonly InOnePose _perched = new((ring, around) => skin.Surface(ring, around).Perched, station, angle);
    readonly InOnePose _flying = new((ring, around) => skin.Surface(ring, around).Flying, station, angle);

    /// <param name="place">Forward and up from the middle of the eye, in body lengths.</param>
    /// <param name="height">How far above the skin, in body lengths.</param>
    public PosedPoint At(Vector2 place, float height) =>
        new(_perched.At(place, height), _flying.At(place, height), Follow: 1);

    /// <summary>
    /// The skin has coordinates like a globe, a ring and an angle, and neither says how far a step leads. So this looks
    /// where it is, compares that with where it wants to be, and takes another step, until it is there.
    /// </summary>
    sealed class InOnePose
    {
        const float SmallStep = 0.05f;
        const int Steps = 4;                    // every one of them leaves only a fraction of the error

        readonly Func<float, float, Vector3> _surface;
        readonly float _station;
        readonly float _angle;
        readonly Vector3 _middle;

        // Directions of length 1, at right angles to each other.
        readonly Vector3 _up;
        readonly Vector3 _forward;
        readonly Vector3 _outward;

        // How much to add to the ring and to the angle for one body length forward, or up.
        readonly float _stationPerLength;
        readonly float _anglePerLength;

        public InOnePose(Func<float, float, Vector3> surface, float station, float angle)
        {
            int side = MathF.Sign(angle);
            _surface = surface;
            _station = station;
            _angle = angle;
            _middle = surface(station, angle);
            var stepForward = surface(station + SmallStep, angle) - _middle;
            var stepUp = surface(station, angle - side * SmallStep) - _middle;
            // A cross product stands upright on both directions. Which way out it is depends on the side of the head.
            _up = Vector3.Normalize(stepUp);
            _outward = Vector3.Normalize(Vector3.Cross(stepUp, stepForward)) * side;
            _forward = Vector3.Cross(_outward, _up) * side;
            _stationPerLength = SmallStep / Vector3.Dot(stepForward, _forward);
            _anglePerLength = -side * SmallStep / stepUp.Length();
        }

        public Vector3 At(Vector2 place, float height)
        {
            float station = _station;
            float angle = _angle;
            for (int i = 0; i < Steps; i++)
            {
                var way = _surface(station, angle) - _middle;
                station += (place.X - Vector3.Dot(way, _forward)) * _stationPerLength;
                angle += (place.Y - Vector3.Dot(way, _up)) * _anglePerLength;
            }
            return _surface(station, angle) + _outward * height;
        }
    }
}
