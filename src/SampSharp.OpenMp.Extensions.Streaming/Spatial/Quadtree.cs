using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming.Spatial;

/// <summary>
/// A quadtree of circles in the plane. Entries are placed by their center, and every node keeps the bounding box of the
/// centers and the largest radius below it, so whole branches which are out of reach are skipped.
/// </summary>
/// <typeparam name="T">The type of the stored values.</typeparam>
public sealed class Quadtree<T>
{
    // An entry does not go into a cell which is much smaller than its radius, so one large circle does not widen the
    // reach of many small cells.
    private const float MaxRadiusPerHalfSize = 8;

    private readonly int _maxDepth;
    private readonly Node _root;

    /// <summary>
    /// Initializes a new instance of the <see cref="Quadtree{T}" /> class.
    /// </summary>
    /// <param name="halfSize">Half the width of the subdivided area, which is centered on the origin.</param>
    /// <param name="maxDepth">The maximum depth of the tree.</param>
    public Quadtree(float halfSize = 6000, int maxDepth = 7)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(halfSize);
        ArgumentOutOfRangeException.ThrowIfNegative(maxDepth);

        _maxDepth = maxDepth;
        _root = new Node(null, Vector2.Zero, halfSize);
    }

    /// <summary>Gets the number of entries.</summary>
    public int Count => _root.Count;

    /// <summary>
    /// Adds a circle.
    /// </summary>
    public QuadtreeEntry<T> Insert(T value, Vector2 center, float radius)
    {
        Validate(center, radius);

        var entry = new QuadtreeEntry<T>(value) { Center = center, Radius = radius };
        Add(entry, FindNode(center, radius));
        return entry;
    }

    /// <summary>
    /// Moves or resizes a circle.
    /// </summary>
    public void Update(QuadtreeEntry<T> entry, Vector2 center, float radius)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Validate(center, radius);

        if (entry.Node is null)
        {
            throw new InvalidOperationException("The entry has been removed.");
        }

        Detach(entry);
        entry.Center = center;
        entry.Radius = radius;
        Add(entry, FindNode(center, radius));
    }

    /// <summary>
    /// Removes a circle.
    /// </summary>
    public void Remove(QuadtreeEntry<T> entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.Node is not null)
        {
            Detach(entry);
        }
    }

    /// <summary>
    /// Adds the values of which the circle, enlarged by <paramref name="margin" />, contains <paramref name="point" />.
    /// </summary>
    public void Query(Vector2 point, float margin, ICollection<T> results)
    {
        ArgumentNullException.ThrowIfNull(results);

        if (_root.Count > 0)
        {
            Query(_root, point, margin, results);
        }
    }

    // Visits the circles which contain one of the two points, the nodes nearest to the points first, until the next node
    // is farther away than the visitor is still interested in.
    internal void VisitNearest<TVisitor>(Vector2 first, Vector2 second, float margin, PriorityQueue<object, float> queue,
        ref TVisitor visitor) where TVisitor : struct, INearestVisitor<T>
    {
        queue.Clear();
        if (_root.Count > 0)
        {
            queue.Enqueue(_root, 0);
        }

        while (queue.TryDequeue(out var next, out var distance) && distance <= visitor.Limit)
        {
            var node = (Node)next;

            foreach (var entry in node.Entries)
            {
                var reach = entry.Radius + margin;
                if (Vector2.DistanceSquared(entry.Center, first) <= reach * reach ||
                    Vector2.DistanceSquared(entry.Center, second) <= reach * reach)
                {
                    visitor.Visit(entry.Value);
                }
            }

            if (node.Children is null)
            {
                continue;
            }

            foreach (var child in node.Children)
            {
                if (child is null || child.Count == 0)
                {
                    continue;
                }

                var nearest = MathF.Min(child.DistanceSquared(first), child.DistanceSquared(second));
                var reach = child.MaxRadius + margin;
                if (nearest <= reach * reach)
                {
                    queue.Enqueue(child, MathF.Sqrt(nearest));
                }
            }
        }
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

            var reach = child.MaxRadius + margin;
            if (child.DistanceSquared(point) <= reach * reach)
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
            if (radius > half * MaxRadiusPerHalfSize)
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
            n.Include(entry.Center, entry.Center, entry.Radius);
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

        // The bounds only shrink if the entry was on their edge, and then only as far up as they change.
        var shrink = true;
        for (var n = node; n is not null; n = n.Parent)
        {
            n.Count--;

            if (shrink && n.IsOnEdge(entry.Center, entry.Radius))
            {
                shrink = n.Recalculate();
            }
        }
    }

    private sealed class Node(Node? parent, Vector2 center, float halfSize)
    {
        private Vector2 _min = new(float.PositiveInfinity);
        private Vector2 _max = new(float.NegativeInfinity);

        public Node? Parent { get; } = parent;
        public Vector2 Center { get; } = center;
        public float HalfSize { get; } = halfSize;
        public List<QuadtreeEntry<T>> Entries { get; } = [];
        public Node?[]? Children { get; set; }
        public int Count { get; set; }
        public float MaxRadius { get; private set; }

        public float DistanceSquared(Vector2 point)
        {
            return Vector2.DistanceSquared(point, Vector2.Clamp(point, _min, _max));
        }

        public void Include(Vector2 min, Vector2 max, float radius)
        {
            _min = Vector2.Min(_min, min);
            _max = Vector2.Max(_max, max);
            MaxRadius = MathF.Max(MaxRadius, radius);
        }

        public bool IsOnEdge(Vector2 point, float radius)
        {
            return point.X <= _min.X || point.Y <= _min.Y || point.X >= _max.X || point.Y >= _max.Y || radius >= MaxRadius;
        }

        // Returns whether the bounds changed.
        public bool Recalculate()
        {
            var (min, max, radius) = (_min, _max, MaxRadius);

            _min = new Vector2(float.PositiveInfinity);
            _max = new Vector2(float.NegativeInfinity);
            MaxRadius = 0;

            foreach (var entry in Entries)
            {
                Include(entry.Center, entry.Center, entry.Radius);
            }

            if (Children is not null)
            {
                foreach (var child in Children)
                {
                    if (child is { Count: > 0 })
                    {
                        Include(child._min, child._max, child.MaxRadius);
                    }
                }
            }

            return min != _min || max != _max || radius != MaxRadius;
        }
    }
}

internal interface INearestVisitor<in T>
{
    // The distance beyond which nodes are of no interest anymore.
    float Limit { get; }

    void Visit(T value);
}

/// <summary>
/// An entry of a <see cref="Quadtree{T}" />.
/// </summary>
public sealed class QuadtreeEntry<T>
{
    internal QuadtreeEntry(T value)
    {
        Value = value;
    }

    /// <summary>Gets the value.</summary>
    public T Value { get; }

    internal Vector2 Center { get; set; }
    internal float Radius { get; set; }
    internal object? Node { get; set; }
    internal int Index { get; set; }
}
