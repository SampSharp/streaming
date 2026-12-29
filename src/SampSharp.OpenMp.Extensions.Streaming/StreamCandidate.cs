namespace SampSharp.Entities.SAMP.Streaming;

internal readonly record struct StreamCandidate<T>(T Item, float Distance) where T : StreamedComponent
{
    // Higher priority first, then nearest first.
    public static readonly Comparison<StreamCandidate<T>> Order = static (a, b) =>
    {
        var priority = b.Item.Priority.CompareTo(a.Item.Priority);
        return priority != 0 ? priority : a.Distance.CompareTo(b.Distance);
    };
}
