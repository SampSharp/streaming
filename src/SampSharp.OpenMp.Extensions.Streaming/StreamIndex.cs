using System.Numerics;
using SampSharp.Entities.SAMP.Streaming.Spatial;

namespace SampSharp.Entities.SAMP.Streaming;

internal interface IStreamIndex
{
    void UpdateBounds(StreamedComponent item);
    void NotifyChanged(StreamedComponent item, StreamedProperty property);
    void RemoveItem(StreamedComponent item);
    void UpdatePriority(StreamedComponent item);
    void SetAttached(StreamedComponent item, bool attached);
}

/// <summary>
/// A spatial index of streamed items.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
public sealed class StreamIndex<T> : IStreamIndex where T : StreamedComponent
{
    private readonly Dictionary<T, (Quadtree<T> Tree, QuadtreeEntry<T> Entry, int Priority)> _entries = [];

    // A tree per priority, the highest first, so a search can stop as soon as a limit is reached.
    private readonly SortedList<int, Quadtree<T>> _trees = new(Comparer<int>.Create(static (a, b) => b.CompareTo(a)));
    private readonly StreamingOptions _options;
    private readonly HashSet<T> _attached = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="StreamIndex{T}" /> class.
    /// </summary>
    /// <param name="options">The streaming options.</param>
    public StreamIndex(StreamingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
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

        _entries.Add(item, Insert(item));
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
        var plane = ToPlane(point);
        var trees = _trees.Values;
        for (var i = 0; i < trees.Count; i++)
        {
            trees[i].Query(plane, margin, results);
        }
    }

    /// <summary>
    /// Moves the attached items to what they are attached to.
    /// </summary>
    public void FollowAttachments()
    {
        if (_attached.Count == 0)
        {
            return;
        }

        foreach (var item in _attached.ToArray())
        {
            // Moving an earlier item may have destroyed this one.
            if (_entries.ContainsKey(item))
            {
                item.Follow();
            }
        }
    }

    void IStreamIndex.SetAttached(StreamedComponent item, bool attached)
    {
        if (attached)
        {
            _attached.Add((T)item);
        }
        else
        {
            _attached.Remove((T)item);
        }
    }

    void IStreamIndex.UpdateBounds(StreamedComponent item)
    {
        var (tree, entry, _) = _entries[(T)item];
        tree.Update(entry, ToPlane(item.BoundsCenter), item.BoundsRadius);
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
            _attached.Remove(typed);
            Remove(entry);
            item.Index = null;
            Removed?.Invoke(typed);
        }
    }

    void IStreamIndex.UpdatePriority(StreamedComponent item)
    {
        var typed = (T)item;
        Remove(_entries[typed]);
        _entries[typed] = Insert(typed);
    }

    // The trees of the items, those of the highest priority first.
    internal IList<Quadtree<T>> Trees => _trees.Values;

    private (Quadtree<T>, QuadtreeEntry<T>, int) Insert(T item)
    {
        if (!_trees.TryGetValue(item.Priority, out var tree))
        {
            _trees[item.Priority] = tree = new Quadtree<T>(_options.WorldHalfSize, _options.QuadtreeDepth);
        }

        return (tree, tree.Insert(item, ToPlane(item.BoundsCenter), item.BoundsRadius), item.Priority);
    }

    private void Remove((Quadtree<T> Tree, QuadtreeEntry<T> Entry, int Priority) location)
    {
        location.Tree.Remove(location.Entry);

        if (location.Tree.Count == 0)
        {
            _trees.Remove(location.Priority);
        }
    }

    private static Vector2 ToPlane(Vector3 vector)
    {
        return new Vector2(vector.X, vector.Y);
    }
}
