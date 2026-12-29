using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// A sphere.
/// </summary>
public class DynamicSphere : DynamicArea
{
    internal DynamicSphere(Vector3 center, float radius) : base(center, radius)
    {
        Radius = radius;
    }

    /// <summary>Gets the radius.</summary>
    public float Radius { get; }

    /// <inheritdoc />
    public override bool Contains(Vector3 point)
    {
        return Vector3.DistanceSquared(point, Position) <= Radius * Radius;
    }
}
