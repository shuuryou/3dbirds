using System.Numerics;

namespace Birds3D.Cameos.Reunion;

/// <summary>A visitor to the market on four legs, see <see cref="Guest"/>.</summary>
abstract class AnimalGuest(FourLegged animal, float size, Occasion occasion) : AnimalCameo(animal, size)
{
    protected Occasion Occasion { get; } = occasion;
    protected Vector3? OwnBusiness { get; set; }

    public override bool Done => false;

    public override void Update(float dt)
    {
        LookAt = Occasion.Focus(Spot, OwnBusiness);
        base.Update(dt);
    }
}
