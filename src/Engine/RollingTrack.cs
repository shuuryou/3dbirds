using System.Numerics;

namespace Birds3D.Engine;

/// <summary>
/// The line behind a wheel or under a runner. It is laid in straight pieces, one behind the other. The last piece grows
/// along with whatever makes it, and when it is long enough the next one begins where it ends.
/// </summary>
/// <param name="width">In meters.</param>
public sealed class RollingTrack(PrintShape shape, float width)
{
    const float LongestPiece = 1.2f;        // meters; short enough to follow the ground up and down

    Vector3? _start;
    int? _piece;                            // the number of the print that is growing

    /// <param name="place">Where it touches the ground now.</param>
    public void RollTo(Stage stage, Vector3 place)
    {
        if (stage.Footprints is not { } prints) return;
        var start = _start ??= place;
        var way = (place - start) with { Y = 0 };
        float length = way.Length();
        if (length < 0.01f) return;

        float yaw = MathF.Atan2(way.X, way.Z);
        bool isGrowing = _piece is { } number && prints.Lengthen(number, yaw, length);
        if (!isGrowing) _piece = prints.Press(shape, stage.OnGround(start.X, start.Z), yaw, width, length);
        if (length < LongestPiece) return;
        _start = place;
        _piece = null;
    }
}
