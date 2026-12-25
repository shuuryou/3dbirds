using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Species;

/// <summary>
/// Body, neck and head as one skin, so the outline flows from crown to tail without a joint, as on a real bird.
/// It is made like a paper lantern: rings of different sizes strung on a curved line, with a skin over them. Only a
/// few rings are given here (the "stations"); a smooth curve through them makes the rest.
/// </summary>
sealed class BirdSkin
{
    const int NeckStations = 5;

    /// <summary>Body stations from tail to shoulder: (how far forward, thickness as a share of the body).</summary>
    static readonly Vector2[] Body =
        [new(-0.53f, 0.08f), new(-0.43f, 0.40f), new(-0.25f, 0.80f), new(-0.04f, 1.00f), new(0.14f, 0.97f)];

    /// <summary>Head stations from middle to bill, in head radii: (how far forward, thickness, how far down).</summary>
    static readonly Vector3[] Head =
        [new(0, 1, 0), new(0.50f, 0.89f, 0.03f), new(0.85f, 0.60f, 0.09f), new(1.02f, 0.05f, 0.14f)];

    /// <summary>The same for the face of an owl: wide until the end, and then suddenly over.</summary>
    static readonly Vector3[] FlatHead =
        [new(0, 1, 0), new(0.42f, 0.98f, 0), new(0.66f, 0.80f, 0.02f), new(0.76f, 0.05f, 0.06f)];

    /// <summary>
    /// How much each head station still leans along with the neck. If the lean stopped all at once, the rings would
    /// run into each other at the throat.
    /// </summary>
    static readonly float[] LeansWithNeck = [0.48f, 0.22f, 0.05f, 0];

    /// <summary>
    /// Girth: half the width, and how far it reaches up and down from the center. Tilt: how far the ring leans back,
    /// in degrees, perched and flying; 0 stands upright, as on a bird that is stretched out level.
    /// </summary>
    readonly record struct Station(PosedPoint Center, Vector3 Girth, Vector2 Tilt);

    readonly Shape _shape;
    readonly List<Station> _stations = [];
    readonly float _bodyEnd;                    // the station where the plumage of the body ends
    readonly float _headStart;                  // and where that of the head begins
    readonly int _headCenter;

    public PosedPoint HeadCenter { get; }

    public BirdSkin(Shape shape)
    {
        _shape = shape;
        HeadCenter = FindHead(shape);
        AddBody();
        if (shape.NeckRadius > 0)
        {
            AddNeck();
            _bodyEnd = Body.Length;
            _headStart = _stations.Count - 0.5f;
        }
        else
        {
            AddNape();
            _bodyEnd = _headStart = _stations.Count - 0.65f;
        }
        _headCenter = _stations.Count;
        AddHead();
    }

    // ---- Stringing the rings ------------------------------------------------------------------------------

    static PosedPoint FindHead(Shape shape)
    {
        var flying = new Vector3(0, shape.HeadFlying.X, shape.HeadFlying.Y);
        var perched = shape.HeadPerched is { } standing
            ? new Vector3(0, standing.X, standing.Y)
            : shape.SitUp(flying) + new Vector3(0, 0.03f, -0.02f);
        return new PosedPoint(perched, flying, Follow: 1);
    }

    Vector2 BodyTilt => new(_shape.Pitch, 0);
    Vector2 HeadTilt => new(-_shape.HeadTilt, 0);

    Vector3 BodyGirth(float share) =>
        new Vector3(_shape.HalfWidth, _shape.HalfHeight * 0.95f, _shape.HalfHeight * 1.05f) * share;

    void AddBody()
    {
        foreach (var station in Body)
        {
            var center = _shape.Pose(new Vector3(0, 0, station.X));
            _stations.Add(new Station(center, BodyGirth(station.Y), BodyTilt));
        }
    }

    /// <summary>
    /// Between shoulder and head, and as thick as the average of the two, but fuller in front: that fills the angle
    /// under the chin, where a real bird has fluffy feathers.
    /// </summary>
    void AddNape()
    {
        var shoulder = _stations[^1];
        var head = new Vector3(_shape.HeadRadius);
        var fuller = new Vector3(1, 1, 1.20f);
        _stations.Add(new Station(
            PosedPoint.Mix(shoulder.Center, HeadCenter, 0.45f),
            Vector3.Lerp(shoulder.Girth, head, 0.50f) * fuller,
            Vector2.Lerp(BodyTilt, HeadTilt, 0.25f)));
    }

    /// <summary>A long neck starts as part of the body and narrows on its way up.</summary>
    void AddNeck()
    {
        var root = _shape.Pose(new Vector3(0, 0.04f, 0.29f));
        var rootGirth = Vector3.Lerp(BodyGirth(0.80f), new Vector3(_shape.NeckRadius), 0.30f);
        _stations.Add(new Station(root, rootGirth, BodyTilt));
        Vector3[] perched = [root.Perched, .. _shape.NeckPerched.Select(ToPoint), HeadCenter.Perched];
        Vector3[] flying = [root.Flying, .. _shape.NeckFlying.Select(ToPoint), HeadCenter.Flying];
        for (int i = 1; i <= NeckStations; i++)
        {
            float along = i / (NeckStations + 0.7f);
            float taper = 1.9f - 0.95f * MathF.Pow(along, 0.45f);
            var center = new PosedPoint(
                OnNeck(perched, along),
                OnNeck(flying, along),
                Follow: Mathematics.SmoothStep(0.45f, 1, along));
            var tilt = new Vector2(Slope(perched, along), Slope(flying, along));
            _stations.Add(new Station(center, new Vector3(_shape.NeckRadius * taper), tilt));
        }
    }

    static Vector3 OnNeck(Vector3[] bends, float along) => Mathematics.PointOnCurve(bends, along * (bends.Length - 1));

    /// <summary>How steeply the neck rises there, in degrees: a ring stands at right angles to it.</summary>
    static float Slope(Vector3[] bends, float along)
    {
        var direction = OnNeck(bends, along + 0.05f) - OnNeck(bends, along - 0.05f);
        return MathF.Atan2(direction.Y, direction.Z) * 180 / MathF.PI;
    }

    static Vector3 ToPoint(Vector2 upAndForward) => new(0, upAndForward.X, upAndForward.Y);

    void AddHead()
    {
        bool hasNeck = _shape.NeckRadius > 0;
        var neckTilt = hasNeck ? _stations[^1].Tilt : BodyTilt;
        // Without a neck, fluffy feathers fill the throat from chin to breast.
        float throat = hasNeck ? 1.04f : 1.34f;
        const float chin = 0.84f;
        foreach (var (round, flat, lean) in Head.Zip(FlatHead, LeansWithNeck))
        {
            var station = Vector3.Lerp(round, flat, _shape.FaceFlatness);
            var offset = new Vector3(0, -station.Z, station.X) * _shape.HeadRadius;
            float below = float.Lerp(throat, chin, MathF.Min(station.X * 1.4f, 1));
            var girth = new Vector3(0.95f, 0.97f, below) * station.Y * _shape.HeadRadius;
            _stations.Add(new Station(OnHead(offset), girth, Vector2.Lerp(HeadTilt, neckTilt, lean)));
        }
    }

    /// <summary>A point given from the center of the head, for a bird that looks straight ahead along +Z.</summary>
    public PosedPoint OnHead(Vector3 offset) => new(
        HeadCenter.Perched + Shape.NoseUp(offset, -_shape.HeadTilt),
        HeadCenter.Flying + offset,
        Follow: 1);

    // ---- The surface --------------------------------------------------------------------------------------

    /// <param name="station">Which ring, counted from the tail; 2.5 is halfway between two of them.</param>
    /// <param name="angle">Around the ring in radians: 0 is the back, half a turn the belly.</param>
    public PosedPoint Surface(float station, float angle)
    {
        var center = CenterAt(station);
        var tilt = Curve(station, s => new Vector3(s.Tilt, 0));
        var girth = Vector3.Max(Curve(station, s => s.Girth), new Vector3(0.004f));

        float upward = MathF.Cos(angle) * (MathF.Cos(angle) > 0 ? girth.Y : girth.Z);
        var onRing = new Vector3(MathF.Sin(angle) * girth.X, upward, 0);
        return center + new PosedPoint(Shape.NoseUp(onRing, tilt.X), Shape.NoseUp(onRing, tilt.Y));
    }

    PosedPoint CenterAt(float station) => new(
        Curve(station, s => s.Center.Perched),
        Curve(station, s => s.Center.Flying),
        Math.Clamp(Curve(station, s => new Vector3(s.Center.Follow)).X, 0, 1));

    Vector3 Curve(float station, Func<Station, Vector3> value) => Mathematics.PointOnCurve(_stations, value, station);

    /// <summary>
    /// How far out the flank is at this height and length of the level body. The closed wings lie on it.
    /// </summary>
    public float Flank(float y, float z)
    {
        float thickness = Body[0].Y;                                    // behind the body: a thin tail end
        for (int i = 1; i < Body.Length; i++)
        {
            float between = Math.Clamp((z - Body[i - 1].X) / (Body[i].X - Body[i - 1].X), 0, 1);
            thickness += (Body[i].Y - Body[i - 1].Y) * between;
        }
        thickness -= 1.3f * MathF.Max(z - Body[^1].X, 0);               // it narrows again toward the neck
        var girth = BodyGirth(thickness);
        // Across, the body is an ellipse, hence x = sqrt(1 - y * y).
        float height = Math.Clamp(y / (y > 0 ? girth.Y : girth.Z), -0.97f, 0.97f);
        return girth.X * MathF.Sqrt(1 - height * height);
    }

    /// <summary>Where the eye goes: on the skin, a little above the middle of the head.</summary>
    public EyeSocket EyeSocket(int side)
    {
        const float fromTheCrown = 72 * MathF.PI / 180;
        return new EyeSocket(this, _headCenter + _shape.EyeForward * 2, side * fromTheCrown);
    }

    // ---- Mesh and plumage ---------------------------------------------------------------------------------

    public void Add(PosedMesh mesh, Plumage plumage)
    {
        float[] rows = [.. Rows(mesh.Detail)];
        int sides = mesh.Detail.SkinSides;
        float angleStep = MathF.Tau / sides;
        mesh.Sheet(rows.Length - 1, sides,
            (row, side) => Surface(rows[row], side * angleStep),
            (row, side) =>
            {
                float rowStep = rows[Math.Min(row + 1, rows.Length - 1)] - rows[Math.Max(row - 1, 0)];
                return SoftColor(plumage, rows[row], side * angleStep, rowStep / 2, angleStep);
            },
            isTube: true);
    }

    IEnumerable<float> Rows(BirdDetail detail)
    {
        float station = 0;
        while (station < _stations.Count - 1.01f)
        {
            yield return station;
            station += 1 / (station < Body.Length - 1.01f ? detail.BodyRings : detail.HeadRings);
        }
        yield return _stations.Count - 1;
    }

    /// <summary>
    /// The rules of a plumage have hard borders, but the grid has only one color per crossing, and a border that
    /// runs between crossings would become a staircase. So take the average of nine points around the crossing: one
    /// that lies half across the border gets half of each color.
    /// </summary>
    Vector3 SoftColor(Plumage plumage, float station, float angle, float stationStep, float angleStep)
    {
        var sum = Vector3.Zero;
        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
                sum += Color(plumage, station + i * stationStep * 0.45f, angle + j * angleStep * 0.45f);
        }
        return sum / 9;
    }

    Vector3 Color(Plumage plumage, float station, float angle)
    {
        station = Math.Clamp(station, 0, _stations.Count - 1);
        if (station <= _bodyEnd)
        {
            float front = CenterAt(_bodyEnd).Flying.Z;
            float along = (front - CenterAt(station).Flying.Z) / (front - Body[0].X);
            return plumage.Body(along, MathF.Cos(angle));
        }
        if (station < _headStart)
        {
            float along = (station - _bodyEnd) / (_headStart - _bodyEnd);
            return plumage.Neck?.Invoke(along, MathF.Cos(angle)) ?? plumage.Body(0, MathF.Cos(angle));
        }
        var fromCenter = Surface(station, angle).Perched - HeadCenter.Perched;
        return plumage.Head(Vector3.Normalize(Shape.NoseUp(fromCenter, _shape.HeadTilt)));
    }
}
