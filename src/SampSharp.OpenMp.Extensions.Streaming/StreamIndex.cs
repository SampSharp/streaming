using System.Numerics;
using SampSharp.Entities.SAMP.Streaming.Spatial;

namespace SampSharp.Entities.SAMP.Streaming;

internal interface IStreamIndex
{
    void UpdateBounds(StreamedComponent item);
    void NotifyChanged(StreamedComponent item, StreamedProperty property);
    void RemoveItem(StreamedComponent item);
}

/// <summary>
/// A spatial index of streamed items.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
public sealed class StreamIndex<T> : IStreamIndex where T : StreamedComponent
{
    private readonly Dictionary<T, QuadtreeEntry<T>> _entries = [];
    private readonly LooseQuadtree<T> _tree;

    /// <summary>
    /// Initializes a new instance of the <see cref="StreamIndex{T}" /> class.
    /// </summary>
    /// <param name="options">The streaming options.</param>
    public StreamIndex(StreamingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _tree = new LooseQuadtree<T>(options.WorldHalfSize, options.QuadtreeDepth);
    }

    /// <summary>
    /// Occurs after an item was removed, which happens when its component is destroyed.
    /// </summary>
    public event Action<T>? Removed;

    /// <summary>
    /// Occurs after a property of an item changed.
    /// </summary>
    public event Action<T, StreamedProperty>? Changed;

    /// <summary>
    /// Gets the items.
    /// </summary>
    public IReadOnlyCollection<T> Items => _entries.Keys;

    /// <summary>
    /// Adds an item.
    /// </summary>
    /// <param name="item">The item.</param>
    public void Add(T item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (item.Index is not null)
        {
            throw new InvalidOperationException("The item is already in an index.");
        }

        _entries.Add(item, _tree.Insert(item, ToPlane(item.BoundsCenter), item.BoundsRadius));
        item.Index = this;
    }

    /// <summary>
    /// Determines whether the item is in this index.
    /// </summary>
    public bool Contains(T item)
    {
        return _entries.ContainsKey(item);
    }

    /// <summary>
    /// Adds every item of which the bounds, grown by <paramref name="margin" />, contain <paramref name="point" />
    /// on the X/Y plane.
    /// </summary>
    public void Query(Vector3 point, float margin, ICollection<T> results)
    {
        _tree.Query(ToPlane(point), margin, results);
    }

    void IStreamIndex.UpdateBounds(StreamedComponent item)
    {
        _tree.Update(_entries[(T)item], ToPlane(item.BoundsCenter), item.BoundsRadius);
    }

    void IStreamIndex.NotifyChanged(StreamedComponent item, StreamedProperty property)
    {
        Changed?.Invoke((T)item, property);
    }

    void IStreamIndex.RemoveItem(StreamedComponent item)
    {
        var typed = (T)item;
        if (_entries.Remove(typed, out var entry))
        {
            _tree.Remove(entry);
            item.Index = null;
            Removed?.Invoke(typed);
        }
    }

    private static Vector2 ToPlane(Vector3 vector)
    {
        return new Vector2(vector.X, vector.Y);
    }
}
