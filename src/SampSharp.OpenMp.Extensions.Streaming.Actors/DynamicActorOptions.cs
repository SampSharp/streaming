namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Options of dynamic actors.
/// </summary>
public class DynamicActorOptions
{
    /// <summary>
    /// Gets or sets the maximum number of dynamic actors which exist at once. open.mp allows 1000 actors, including
    /// the actors the game mode creates itself.
    /// </summary>
    public int MaxStreamed { get; set; } = 500;

    /// <summary>
    /// Gets or sets the stream distance of actors which are created without one.
    /// </summary>
    public float DefaultStreamDistance { get; set; } = 200;
}
