namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Options of dynamic checkpoints.
/// </summary>
public class DynamicCheckpointOptions
{
    /// <summary>Gets or sets the default stream distance.</summary>
    public float DefaultStreamDistance { get; set; } = 250;
}
