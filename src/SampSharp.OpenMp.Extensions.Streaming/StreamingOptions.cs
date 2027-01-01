namespace SampSharp.Entities.Extensions.Streaming;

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
    /// Gets or sets how often a player which stands still, with nothing changing around it, is updated anyway. This
    /// picks up changes which the streamer does not see. Zero updates every player every time.
    /// </summary>
    public TimeSpan IdleUpdateInterval { get; set; } = TimeSpan.FromSeconds(2);

    // How many updates in a row a player for which nothing changed may be skipped.
    internal int MaxSkippedUpdates => UpdateInterval > TimeSpan.Zero
        ? Math.Max(0, (int)Math.Ceiling(IdleUpdateInterval / UpdateInterval) - 1)
        : 0;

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
    public int QuadtreeDepth { get; set; } = 10;

    /// <summary>
    /// Gets or sets the maximum number of items which a layer creates in one update of a player, so a teleport does not
    /// create hundreds at once. The rest follows in the next updates, highest priority and nearest first.
    /// </summary>
    public int MaxStreamInsPerUpdate { get; set; } = 100;

    /// <summary>
    /// Gets or sets how far ahead in time the position of a moving player is predicted, so items in front of a fast
    /// vehicle are streamed in earlier. Zero disables this.
    /// </summary>
    public TimeSpan LookAhead { get; set; } = TimeSpan.FromMilliseconds(500);
}
