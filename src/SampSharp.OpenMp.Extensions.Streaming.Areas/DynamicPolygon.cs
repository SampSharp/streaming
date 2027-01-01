using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// A polygon on the X/Y plane with a minimum and maximum height. Points on an edge may count as either side.
/// </summary>
public class DynamicPolygon : DynamicArea
{
    private readonly Vector2[] _points;

    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicPolygon" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected DynamicPolygon() : this(new Vector2[3], 0f, 0f)
    {
    }

    internal DynamicPolygon(Vector2[] points, float minZ, float maxZ) : base(Center(points), Radius(points))
    {
        ValidateRange(minZ, maxZ);
        _points = points;
        MinZ = minZ;
        MaxZ = maxZ;
    }

    /// <summary>Gets the corners.</summary>
    public virtual IReadOnlyList<Vector2> Points => _points;

    /// <summary>Gets the lowest height.</summary>
    public virtual float MinZ { get; }

    /// <summary>Gets the highest height.</summary>
    public virtual float MaxZ { get; }

    protected override bool ContainsAtOrigin(Vector3 point)
    {
        if (point.Z < MinZ || point.Z > MaxZ)
        {
            return false;
        }

        // Count the edges which a ray from the point to the east crosses.
        var inside = false;
        for (int i = 0, j = _points.Length - 1; i < _points.Length; j = i++)
        {
            var a = _points[i];
            var b = _points[j];
            if ((a.Y > point.Y) != (b.Y > point.Y) && point.X < ((b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y)) + a.X)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    private static (Vector2 Min, Vector2 Max) Bounds(Vector2[] points)
    {
        if (points.Length < 3)
        {
            throw new ArgumentException("A polygon needs at least 3 points.", nameof(points));
        }

        return (points.Aggregate(Vector2.Min), points.Aggregate(Vector2.Max));
    }

    private static Vector3 Center(Vector2[] points)
    {
        var (min, max) = Bounds(points);
        return new Vector3((min + max) / 2, 0);
    }

    private static float Radius(Vector2[] points)
    {
        var (min, max) = Bounds(points);
        return Vector2.Distance(min, max) / 2;
    }
}
