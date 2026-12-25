namespace Birds3D.Cameos.People;

/// <summary>
/// What a face is doing. Three numbers are plenty: a face this small speaks with its eyes and its smile.
/// </summary>
/// <param name="Smile">0 is content, 1 is delighted. Nobody here needs anything below that.</param>
/// <param name="EyesClosed">
/// 0 is open, 1 is shut in the shape of a small arch. Eyes that smile are shut from below, by the cheeks; eyes that
/// only blink do the same here, and nobody has complained yet.
/// </param>
/// <param name="EyesUp">Where the eyes look without the head: 1 is up, -1 is down.</param>
public readonly record struct Expression(float Smile, float EyesClosed, float EyesUp);
