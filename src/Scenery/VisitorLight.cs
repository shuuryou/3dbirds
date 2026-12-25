using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Scenery;

/// <summary>
/// For the birds that come to have a look at us after dark, see <see cref="Flocking.FlightPlan.CloseVisitors"/>. All
/// the light of the scene is behind them, so without this they would only be dark shapes. Photographers do the same and
/// call it a fill light.
/// </summary>
public static class VisitorLight
{
    const float AboveCamera = 2.5f;         // meters
    const float Reach = 13;                 // meters; not as far as the ground, which keeps its own light

    /// <param name="color">Of whatever could be shining there: the moon, or the lamps of a town.</param>
    public static void Add(Stage stage, Vector3 color, float power = 60)
    {
        var place = stage.View.Eye + new Vector3(0, AboveCamera, -0.5f);
        stage.Lamps.Add(new Lamp(place, color, power, Reach));
    }
}
