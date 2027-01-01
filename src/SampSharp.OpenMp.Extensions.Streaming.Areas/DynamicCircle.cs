using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// A circle on the X/Y plane, of any height.
/// </summary>
public class DynamicCircle : DynamicArea
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicCircle" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected DynamicCircle() : this(default, 0f)
    {
    }

    internal DynamicCircle(Vector2 center, float radius) : base(new Vector3(center, 0), radius)
    {
        Radius = radius;
    }

    /// <summary>Gets the radius.</summary>
    public virtual float Radius { get; }

    protected override bool ContainsAtOrigin(Vector3 point)
    {
        return Vector2.DistanceSquared(new Vector2(point.X, point.Y), new Vector2(Origin.X, Origin.Y)) <= Radius * Radius;
    }
}

/// <summary>
/// A circle with a minimum and maximum height.
/// </summary>
public class DynamicCylinder : DynamicCircle
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicCylinder" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected DynamicCylinder() : this(default, 0f, 0f, 0f)
    {
    }

    internal DynamicCylinder(Vector2 center, float radius, float minZ, float maxZ) : base(center, radius)
    {
        ValidateRange(minZ, maxZ);
        MinZ = minZ;
        MaxZ = maxZ;
    }

    /// <summary>Gets the lowest height.</summary>
    public virtual float MinZ { get; }

    /// <summary>Gets the highest height.</summary>
    public virtual float MaxZ { get; }

    protected override bool ContainsAtOrigin(Vector3 point)
    {
        return point.Z >= MinZ && point.Z <= MaxZ && base.ContainsAtOrigin(point);
    }
}
