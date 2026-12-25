namespace Birds3D.Engine;

/// <summary>
/// The sun is up, but not for everybody: the hills behind us still throw their shadow over the scene. The top of that
/// shadow is a flat, sloping sheet along the rays of the sun. So whatever is far away from those hills comes out of it
/// first, the treetops before the trunks, and as the sun climbs the light walks down. The shadow map cannot do this,
/// because the hills that are in the way are not in the picture.
/// </summary>
/// <param name="Height">Where the top of the shade is at first, in meters above the middle of the scene.</param>
/// <param name="Sinks">In meters per second.</param>
/// <param name="Softness">From full shade to full sun, in meters. The sun is not a point, and hills have trees.</param>
/// <param name="HouseWidth">
/// In meters, for a town instead of hills: the edge of its shadow is a row of gables. Height is then where the roofs
/// begin.
/// </param>
public sealed record Daybreak(float Height, float Sinks, float Softness, float HouseWidth = 0);
