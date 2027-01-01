namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Options of dynamic 3D text labels.
/// </summary>
public class DynamicTextLabelOptions
{
    /// <summary>Gets or sets the maximum number of labels which are streamed in for a player.</summary>
    public int MaxStreamedPerPlayer { get; set; } = 500;
}
