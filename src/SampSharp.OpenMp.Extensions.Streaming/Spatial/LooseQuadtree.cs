using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming.Spatial;

/// <summary>
/// A loose quadtree of circles on the X/Y plane, which answers which circles contain a point.
/// </summary>
/// <remarks>
/// A circle is stored in the deepest cell which contains its center and of which half the size is at least its radius,
/// so it never straddles cells. Circles outside the bounds or too large for any cell are stored in the root.
/// </remarks>
/// <typeparam name="T">The type of the values stored in the tree.</typeparam>
public sealed class LooseQuadtree<T>
{
    private readonly int _maxDepth;
    private readonly Node _root;

    /// <summary>
    /// Initializes a new instance of the <see cref="LooseQuadtree{T}" /> class.
    /// </summary>
    /// <param name="halfSize">Half the width of the area which is subdivided, centered on the origin.</param>
    /// <param name="maxDepth">The maximum number of subdivisions.</param>
    public LooseQuadtree(float halfSize = 6000, int maxDepth = 7)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(halfSize);
        ArgumentOutOfRangeException.ThrowIfNegative(maxDepth);

        _maxDepth = maxDepth;
        _root = new Node(null, Vector2.Zero, halfSize);
    }

    /// <summary>
    /// Gets the number of values in the tree.
    /// </summary>
    public int Count => _root.Count;

    /// <summary>
    /// Inserts a value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="center">The center of the circle of the value.</param>
    /// <param name="radius">The radius of the circle; may be <see cref="float.PositiveInfinity" />.</param>
    /// <returns>A handle which is used to update or remove the value.</returns>
    public QuadtreeEntry<T> Insert(T value, Vector2 center, float radius)
    {
        Validate(center, radius);

        var entry = new QuadtreeEntry<T>(value) { Center = center, Radius = radius };
        Add(entry, FindNode(center, radius));
        return entry;
    }

    /// <summary>
    /// Moves or resizes the circle of an entry.
    /// </summary>
    /// <param name="entry">The entry which was returned by <see cref="Insert" />.</param>
    /// <param name="center">The new center.</param>
    /// <param name="radius">The new radius.</param>
    public void Update(QuadtreeEntry<T> entry, Vector2 center, float radius)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Validate(center, radius);

        if (entry.Node is null)
        {
            throw new InvalidOperationException("The entry has been removed.");
        }

        entry.Center = center;
        entry.Radius = radius;

        var node = FindNode(center, radius);
        if (!ReferenceEquals(node, entry.Node))
        {
            Detach(entry);
            Add(entry, node);
        }
    }

    /// <summary>
    /// Removes an entry. Removing an entry twice has no effect.
    /// </summary>
    /// <param name="entry">The entry which was returned by <see cref="Insert" />.</param>
    public void Remove(QuadtreeEntry<T> entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.Node is not null)
        {
            Detach(entry);
        }
    }

    /// <summary>
    /// Adds all values of which the circle, grown by <paramref name="margin" />, contains <paramref name="point" />.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <param name="margin">The distance by which every circle is grown.</param>
    /// <param name="results">The collection to add the values to.</param>
    public void Query(Vector2 point, float margin, ICollection<T> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        Query(_root, point, margin, results);
    }

    private static void Query(Node node, Vector2 point, float margin, ICollection<T> results)
    {
        foreach (var entry in node.Entries)
        {
            var reach = entry.Radius + margin;
            if (Vector2.DistanceSquared(entry.Center, point) <= reach * reach)
            {
                results.Add(entry.Value);
            }
        }

        if (node.Children is null)
        {
            return;
        }

        foreach (var child in node.Children)
        {
            if (child is null || child.Count == 0)
            {
                continue;
            }

            var loose = (child.HalfSize * 2) + margin;
            if (MathF.Abs(point.X - child.Center.X) <= loose && MathF.Abs(point.Y - child.Center.Y) <= loose)
            {
                Query(child, point, margin, results);
            }
        }
    }

    private static void Validate(Vector2 center, float radius)
    {
        if (!float.IsFinite(center.X) || !float.IsFinite(center.Y))
        {
            throw new ArgumentOutOfRangeException(nameof(center), center, "The center must be finite.");
        }

        if (float.IsNaN(radius) || radius < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "The radius must not be negative.");
        }
    }

    private Node FindNode(Vector2 center, float radius)
    {
        var node = _root;

        if (MathF.Abs(center.X) > node.HalfSize || MathF.Abs(center.Y) > node.HalfSize)
        {
            return node;
        }

        for (var depth = 0; depth < _maxDepth; depth++)
        {
            var half = node.HalfSize / 2;
            if (radius > half)
            {
                break;
            }

            var east = center.X >= node.Center.X;
            var north = center.Y >= node.Center.Y;
            var index = (east ? 1 : 0) + (north ? 2 : 0);

            node.Children ??= new Node?[4];
            node = node.Children[index] ??= new Node(node, node.Center + new Vector2(east ? half : -half, north ? half : -half), half);
        }

        return node;
    }

    private static void Add(QuadtreeEntry<T> entry, Node node)
    {
        entry.Node = node;
        entry.Index = node.Entries.Count;
        node.Entries.Add(entry);

        for (var n = node; n is not null; n = n.Parent)
        {
            n.Count++;
        }
    }

    private static void Detach(QuadtreeEntry<T> entry)
    {
        var node = (Node)entry.Node!;

        var last = node.Entries[^1];
        node.Entries[entry.Index] = last;
        last.Index = entry.Index;
        node.Entries.RemoveAt(node.Entries.Count - 1);
        entry.Node = null;

        for (var n = node; n is not null; n = n.Parent)
        {
            n.Count--;
        }
    }

    private sealed class Node(Node? parent, Vector2 center, float halfSize)
    {
        public Node? Parent { get; } = parent;
        public Vector2 Center { get; } = center;
        public float HalfSize { get; } = halfSize;
        public List<QuadtreeEntry<T>> Entries { get; } = [];
        public Node?[]? Children { get; set; }
        public int Count { get; set; }
    }
}

/// <summary>
/// A value stored in a <see cref="LooseQuadtree{T}" />.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
public sealed class QuadtreeEntry<T>
{
    internal QuadtreeEntry(T value)
    {
        Value = value;
    }

    /// <summary>
    /// Gets the value.
    /// </summary>
    public T Value { get; }

    internal Vector2 Center { get; set; }
    internal float Radius { get; set; }
    internal object? Node { get; set; }
    internal int Index { get; set; }
}
