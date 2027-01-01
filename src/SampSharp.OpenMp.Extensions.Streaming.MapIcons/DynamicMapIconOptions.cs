namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Options of dynamic map icons. A player has 100 icon slots; choose a range which the game mode does not use itself.
/// </summary>
public class DynamicMapIconOptions
{
    /// <summary>Gets or sets the first icon slot which is used.</summary>
    public int FirstIconId { get; set; }

    /// <summary>Gets or sets the number of icon slots which are used.</summary>
    public int IconCount { get; set; } = 100;

    /// <summary>Gets or sets the default stream distance.</summary>
    public float DefaultStreamDistance { get; set; } = 750;
}
