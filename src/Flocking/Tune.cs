namespace Birds3D.Flocking;

/// <param name="Perch">Where the bird for this note sits: the number of the perch on its side.</param>
/// <param name="Beats">How long the note is held; 1 is a crotchet.</param>
public readonly record struct TuneNote(int Perch, float Beats);

/// <summary>A melody that birds can sit down as, on wires that look like a stave. See <see cref="Choir"/>.</summary>
/// <param name="Side">The side with the stave: 0 or 1.</param>
/// <param name="Stave">All perches on the wires, also those that belong to no note.</param>
/// <param name="Notes">From left to right.</param>
public sealed record Tune(int Side, Range Stave, IReadOnlyList<TuneNote> Notes);
