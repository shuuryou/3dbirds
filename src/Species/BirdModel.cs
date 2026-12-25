using System.Collections.Concurrent;
using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Species;

/// <summary>
/// The measurements that others need to move a bird, in body lengths: where the wings hinge (shoulder and elbow),
/// where the head turns (Neck), where the bill ends when it stands, and how far the feet are below the center of the
/// body.
/// </summary>
public readonly record struct BirdRig(Vector2 Shoulder, float Elbow, Vector3 Neck, Vector3 BillTip, float LegDrop);

/// <summary>
/// The shape of one species: triangles in two poses (see <see cref="PosedMesh"/>) and the points where they hinge.
/// Every part of the body has its own file, and measures itself from the numbers in <see cref="Shape"/>.
/// </summary>
/// <param name="Mesh">For a bird nearby.</param>
/// <param name="FarMesh">For a bird in the distance, and for shadows: fewer, larger triangles.</param>
/// <param name="Length">From bill to tail in flight, without the legs, in body lengths.</param>
/// <param name="Feeding">The same pair with the head in the water, for species that can do that.</param>
public sealed record BirdModel(MeshBuilder Mesh, MeshBuilder FarMesh, BirdRig Rig, float Length,
    (MeshBuilder Mesh, MeshBuilder FarMesh)? Feeding = null)
{
    // Scenes are prepared on a background thread, so two threads may ask for the same bird at the same time.
    // Comparing by reference avoids hashing all the numbers of a species on every lookup.
    // A weak reference remembers a model without keeping it alive. The birds do that, so when the last one of a species
    // has left with its scene, the garbage collector may take the model as well.
    static readonly ConcurrentDictionary<BirdSpecies, WeakReference<BirdModel>> Cache =
        new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// The model of a species, built only if nobody has it at the moment. Hold on to the result for as long as you need
    /// it, and do not modify it.
    /// </summary>
    public static BirdModel For(BirdSpecies species)
    {
        if (Cache.TryGetValue(species, out var known) && known.TryGetTarget(out var model)) return model;
        model = Build(species);
        Cache[species] = new WeakReference<BirdModel>(model);
        return model;
    }

    public static BirdModel Build(BirdSpecies species)
    {
        var skin = new BirdSkin(species.Shape);
        var rig = new BirdRig(
            BirdWings.Shoulder(species.Shape),
            BirdWings.Elbow(species.Shape),
            Neck: skin.HeadCenter.Perched,
            BillTip: BirdHead.BillTip(species.Shape, skin).Perched,
            LegDrop: species.Shape.LegLength);
        var near = BuildMesh(species, skin, BirdDetail.Fine);
        var far = BuildMesh(species, skin, BirdDetail.Coarse);
        return new BirdModel(near, far, rig, MeasureLength(species, skin), BuildFeeding(species, near, far));
    }

    static float MeasureLength(BirdSpecies species, BirdSkin skin)
    {
        var mesh = new PosedMesh(BirdDetail.Coarse);
        skin.Add(mesh, species.Plumage);
        BirdHead.Add(mesh, species, skin);
        BirdTail.Add(mesh, species);
        var flying = mesh.Vertices.Normals;         // the slot of the second pose, see PosedMesh
        return flying.Max(point => point.Z) - flying.Min(point => point.Z);
    }

    /// <summary>
    /// A mesh has room for two poses, and this would be the third. But no bird goes straight from feeding to flying:
    /// it stands up in between. So the same trick once more: a second mesh that blends from standing to feeding. The
    /// renderer takes whichever of the two is needed, and as both begin with the standing bird, nobody sees the change.
    /// </summary>
    static (MeshBuilder, MeshBuilder)? BuildFeeding(BirdSpecies species, MeshBuilder near, MeshBuilder far)
    {
        if (species.Shape.HeadFeeding is not { } head) return null;
        var bentDown = species with
        {
            Shape = species.Shape with
            {
                HeadPerched = head,
                NeckPerched = species.Shape.NeckFeeding,
                HeadTilt = species.Shape.FeedingTilt,
            },
        };
        var skin = new BirdSkin(bentDown.Shape);
        return (Join(near, BuildMesh(bentDown, skin, BirdDetail.Fine)),
            Join(far, BuildMesh(bentDown, skin, BirdDetail.Coarse)));
    }

    /// <summary>
    /// Takes the perched pose of both. They are built by the same steps, so corner number 500 is the same spot on the
    /// bird in either of them. Which slot holds what is explained in <see cref="PosedMesh"/>.
    /// </summary>
    static MeshBuilder Join(MeshBuilder standing, MeshBuilder feeding)
    {
        if (standing.VertexCount != feeding.VertexCount)
            throw new InvalidOperationException("Both poses must have the same triangles.");
        var mesh = new MeshBuilder();
        for (int i = 0; i < standing.VertexCount; i++)
        {
            mesh.Raw(standing.Positions[i], feeding.Positions[i], standing.Colors[i], standing.Extras[i]);
            var normal = feeding.Tangents[i];
            mesh.Tangents.Add(standing.Tangents[i] with { W = normal.Z });
            mesh.MoreExtras.Add(new Vector2(normal.X, normal.Y));
        }
        return mesh;
    }

    static MeshBuilder BuildMesh(BirdSpecies species, BirdSkin skin, BirdDetail detail)
    {
        var mesh = new PosedMesh(detail);
        skin.Add(mesh, species.Plumage);
        BirdHead.Add(mesh, species, skin);
        BirdTail.Add(mesh, species);
        BirdLegs.Add(mesh, species);
        BirdWings.Add(mesh, species, skin);
        mesh.Vertices.TrimExcess();
        return mesh.Vertices;
    }
}
