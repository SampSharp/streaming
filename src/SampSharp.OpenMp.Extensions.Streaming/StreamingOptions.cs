namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// Options of the streaming system.
/// </summary>
public class StreamingOptions
{
    /// <summary>
    /// Gets or sets the interval in which every player is updated once. The updates are spread over the server ticks.
    /// </summary>
    public TimeSpan UpdateInterval { get; set; } = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// Gets or sets how far beyond its stream distance an item which is streamed in remains so. This prevents items
    /// from streaming in and out when a player moves around the edge of the stream distance.
    /// </summary>
    public float StreamOutMargin { get; set; } = 10;

    /// <summary>
    /// Gets or sets half the width of the area which the spatial index subdivides. Items outside it work, but are not
    /// indexed efficiently.
    /// </summary>
    public float WorldHalfSize { get; set; } = 6000;

    /// <summary>
    /// Gets or sets the maximum depth of the quadtree.
    /// </summary>
    public int QuadtreeDepth { get; set; } = 7;
}
