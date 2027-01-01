using System.Numerics;
using SampSharp.Entities.Extensions.Streaming.Spatial;

namespace SampSharp.Entities.Extensions.Streaming;

internal interface IStreamIndex
{
    void UpdateBounds(StreamedComponent item);
    void NotifyChanged(StreamedComponent item, StreamedProperty property);
    void RemoveItem(StreamedComponent item);
    void UpdatePriority(StreamedComponent item);
    void SetAttached(StreamedComponent item, bool attached);
    void MarkChanged(StreamedComponent item);
    void MarkUrgent(StreamedComponent item);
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

    // Reused between updates; null while it is in use.
    private List<T>? _following = [];

    // When each cell of the world last changed, so players which stand still elsewhere need no update.
    private const float CellSize = 200;
    private const int MaxMarkedCells = 256;
    private long[]? _cells;
    private readonly int _cellsPerAxis;
    private long _everywhere;

    // The items which were added or of which the visibility changed since the last call to TakeUrgent, and where those
    // of that call are.
    private readonly HashSet<T> _urgent = [];
    private long[]? _urgentCells;
    private long _urgentEverywhere;
    private long _urgentGeneration;

    /// <summary>
    /// Initializes a new instance of the <see cref="StreamIndex{T}" /> class.
    /// </summary>
    /// <param name="options">The streaming options.</param>
    public StreamIndex(StreamingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        ChangeMargin = options.StreamOutMargin;
        _cellsPerAxis = Math.Max(1, (int)MathF.Ceiling(2 * options.WorldHalfSize / CellSize));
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
        _urgent.Add(item);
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

        var following = _following ?? [];
        _following = null;
        following.AddRange(_attached);

        foreach (var item in following)
        {
            // Moving an earlier item may have destroyed this one.
            if (_entries.ContainsKey(item))
            {
                item.Follow();
            }
        }

        following.Clear();
        _following = following;
    }

    // How far beyond the bounds of an item a change of it matters.
    internal float ChangeMargin { get; set; }

    // Increases with every change.
    internal long Version { get; private set; }

    // Whether an item of which the bounds reach a point changed after a version.
    internal bool HasChangedSince(long version, Vector2 point)
    {
        return _everywhere > version || (_cells is not null && _cells[(Cell(point.Y) * _cellsPerAxis) + Cell(point.X)] > version);
    }

    // Remembers where the urgent items are. Their bounds are read now, as they can change right after adding.
    internal bool TakeUrgent()
    {
        if (_urgent.Count == 0)
        {
            return false;
        }

        _urgentGeneration++;
        foreach (var item in _urgent)
        {
            Stamp(_entries[item].Entry, ref _urgentCells, ref _urgentEverywhere, _urgentGeneration);
        }

        _urgent.Clear();
        return true;
    }

    // Whether the bounds of an item of the last TakeUrgent reach a point.
    internal bool IsNearUrgent(Vector2 point)
    {
        return _urgentEverywhere == _urgentGeneration ||
               (_urgentCells is not null && _urgentCells[(Cell(point.Y) * _cellsPerAxis) + Cell(point.X)] == _urgentGeneration);
    }

    void IStreamIndex.MarkChanged(StreamedComponent item)
    {
        Mark(_entries[(T)item].Entry);
    }

    void IStreamIndex.MarkUrgent(StreamedComponent item)
    {
        var typed = (T)item;
        Mark(_entries[typed].Entry);
        _urgent.Add(typed);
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
        Mark(entry);
        tree.Update(entry, ToPlane(item.BoundsCenter), item.BoundsRadius);
        Mark(entry);
    }

    void IStreamIndex.NotifyChanged(StreamedComponent item, StreamedProperty property)
    {
        Mark(_entries[(T)item].Entry);
        Changed?.Invoke((T)item, property);
    }

    void IStreamIndex.RemoveItem(StreamedComponent item)
    {
        var typed = (T)item;
        if (_entries.Remove(typed, out var entry))
        {
            _attached.Remove(typed);
            _urgent.Remove(typed);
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

        var entry = tree.Insert(item, ToPlane(item.BoundsCenter), item.BoundsRadius);
        Mark(entry);
        return (tree, entry, item.Priority);
    }

    private void Remove((Quadtree<T> Tree, QuadtreeEntry<T> Entry, int Priority) location)
    {
        Mark(location.Entry);
        location.Tree.Remove(location.Entry);

        if (location.Tree.Count == 0)
        {
            _trees.Remove(location.Priority);
        }
    }

    private void Mark(QuadtreeEntry<T> entry)
    {
        Version++;
        Stamp(entry, ref _cells, ref _everywhere, Version);
    }

    // Writes a value to the cells which the bounds of an entry reach.
    private void Stamp(QuadtreeEntry<T> entry, ref long[]? cells, ref long everywhere, long value)
    {
        var reach = new Vector2(entry.Radius + ChangeMargin);
        var min = entry.Center - reach;
        var max = entry.Center + reach;

        cells ??= new long[_cellsPerAxis * _cellsPerAxis];

        int left = Cell(min.X), right = Cell(max.X), bottom = Cell(min.Y), top = Cell(max.Y);
        if ((right - left + 1) * (top - bottom + 1) > MaxMarkedCells)
        {
            everywhere = value;
            return;
        }

        for (var y = bottom; y <= top; y++)
        {
            cells.AsSpan((y * _cellsPerAxis) + left, right - left + 1).Fill(value);
        }
    }

    // Everything outside the world belongs to the cells at its edge.
    private int Cell(float coordinate)
    {
        return (int)Math.Clamp((coordinate + _options.WorldHalfSize) / CellSize, 0, _cellsPerAxis - 1);
    }

    private static Vector2 ToPlane(Vector3 vector)
    {
        return new Vector2(vector.X, vector.Y);
    }
}
