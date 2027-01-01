namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Options of dynamic pickups.
/// </summary>
public class DynamicPickupOptions
{
    /// <summary>Gets or sets the maximum number of pickups which exist at once.</summary>
    public int MaxStreamed { get; set; } = 2000;

    /// <summary>Gets or sets the default stream distance.</summary>
    public float DefaultStreamDistance { get; set; } = 200;
}
