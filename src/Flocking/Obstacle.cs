using System.Numerics;

namespace Birds3D.Flocking;

/// <summary>Something to fly around: an ellipsoid is close enough for houses, crowns and rocks.</summary>
public readonly record struct Obstacle(Vector3 Center, Vector3 Radii);
