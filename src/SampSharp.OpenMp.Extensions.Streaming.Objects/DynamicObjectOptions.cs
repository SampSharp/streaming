namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Options of dynamic objects.
/// </summary>
public class DynamicObjectOptions
{
    /// <summary>
    /// Gets or sets the maximum number of dynamic objects which are streamed in for a player. The client also limits
    /// the number of objects, which includes the objects the game mode creates itself.
    /// </summary>
    public int MaxStreamedPerPlayer { get; set; } = 800;

    /// <summary>
    /// Gets or sets the stream distance of objects which are created without one.
    /// </summary>
    public float DefaultStreamDistance { get; set; } = 600;
}
