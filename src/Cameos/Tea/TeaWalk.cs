using System.Numerics;

namespace Birds3D.Cameos.Tea;

/// <summary>The way across a lawn from the kettle to the guest, as (x, z) in meters.</summary>
/// <param name="Corners">The first is inside the house, the last one tray's length away from the table.</param>
/// <param name="HoseX">Where a garden hose lies across it.</param>
public sealed record TeaWalk(Vector2[] Corners, float HoseX);
