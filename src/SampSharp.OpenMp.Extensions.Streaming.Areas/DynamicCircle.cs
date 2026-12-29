using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// A circle on the X/Y plane, of any height.
/// </summary>
public class DynamicCircle : DynamicArea
{
    internal DynamicCircle(Vector2 center, float radius) : base(new Vector3(center, 0), radius)
    {
        Radius = radius;
    }

    /// <summary>Gets the radius.</summary>
    public float Radius { get; }

    /// <inheritdoc />
    public override bool Contains(Vector3 point)
    {
        return Vector2.DistanceSquared(new Vector2(point.X, point.Y), new Vector2(Position.X, Position.Y)) <= Radius * Radius;
    }
}

/// <summary>
/// A circle with a minimum and maximum height.
/// </summary>
public class DynamicCylinder : DynamicCircle
{
    internal DynamicCylinder(Vector2 center, float radius, float minZ, float maxZ) : base(center, radius)
    {
        ValidateRange(minZ, maxZ);
        MinZ = minZ;
        MaxZ = maxZ;
    }

    /// <summary>Gets the lowest height.</summary>
    public float MinZ { get; }

    /// <summary>Gets the highest height.</summary>
    public float MaxZ { get; }

    /// <inheritdoc />
    public override bool Contains(Vector3 point)
    {
        return point.Z >= MinZ && point.Z <= MaxZ && base.Contains(point);
    }
}
