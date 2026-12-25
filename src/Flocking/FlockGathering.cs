using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;

namespace Birds3D.Flocking;

/// <summary>
/// Puts a flock together at the start of a scene: how many birds, of which species, who is whose partner, and on which
/// perch each of them begins.
/// </summary>
public sealed class FlockGathering(Stage stage, PerchMap perches, Random rng)
{
    const float LargestShareOfPerches = 0.85f;
    const int SmallestFlock = 3;

    /// <param name="sizeFactor">Multiplies the number of birds the scene asks for.</param>
    public List<Bird> Gather(float sizeFactor)
    {
        RequirePerches(nameof(Stage.SideA), stage.SideA);
        RequirePerches(nameof(Stage.SideB), stage.SideB);
        var birds = new List<Bird>();
        int count = CountBirds(sizeFactor);
        for (int i = 0; i < count; i++)
            birds.Add(CreateBird(PickSpecies((i + 0.5f) / count), place: i));
        FormPairs(birds);
        return birds;
    }

    /// <summary>
    /// A side without perches would only show much later, as a flight to nowhere. Better to stop at once, and to say
    /// where to look.
    /// </summary>
    void RequirePerches(string side, List<Perch> places)
    {
        int fewest = (int)MathF.Ceiling(SmallestFlock / LargestShareOfPerches);
        if (places.Count >= fewest) return;
        throw new InvalidOperationException(
            $"Scene '{stage.SceneId}' has {places.Count} perches in stage.{side}, and even the smallest flock needs "
            + $"{fewest}. Look in the scene's Build for what should fill stage.{side}: the pieces of scenery that take "
            + "a 'perches' list, and GroundPerches.Add, which skips places under water and on slopes.");
    }

    int CountBirds(float sizeFactor)
    {
        int wanted = (int)MathF.Round(stage.BirdCount * sizeFactor);
        int room = (int)(Math.Min(stage.SideA.Count, stage.SideB.Count) * LargestShareOfPerches);
        return Math.Max(SmallestFlock, Math.Min(wanted, room));
    }

    /// <summary>
    /// Divides the flock over the species by their shares; <paramref name="position"/> runs from 0 to 1.
    /// </summary>
    BirdSpecies PickSpecies(float position)
    {
        float left = position * stage.Residents.Sum(resident => resident.Share);
        foreach (var (species, share) in stage.Residents)
        {
            if (left < share) return species;
            left -= share;
        }
        return stage.Residents[^1].Species;
    }

    Bird CreateBird(BirdSpecies species, int place)
    {
        var bird = new Bird
        {
            Species = species,
            Model = BirdModel.For(species),
            PlaceInLine = place,
            Size = stage.SizeOf(species) * (0.92f + 0.16f * rng.NextSingle()),
            Shrinkage = stage.ShrinkageOf(species),
            FlapPhase = rng.NextSingle() * MathF.Tau,
            BoundPhase = rng.NextSingle(),
            IdleTimer = rng.NextSingle() * 4,
            Character = rng.NextSingle() * 100,
            GlideTimer = rng.NextSingle() * 2,
        };
        perches.Claim(bird, side: 0, perches.FindFree(side: 0, near: null));
        bird.Position = bird.Seat;
        bird.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, bird.SittingYaw);
        return bird;
    }

    /// <summary>Neighbors in the list are of the same species, except where one species ends.</summary>
    static void FormPairs(List<Bird> birds)
    {
        for (int i = 1; i < birds.Count; i += 2)
        {
            if (birds[i].Species.Flight.InPairs) birds[i].Partner = birds[i - 1];
        }
    }
}
