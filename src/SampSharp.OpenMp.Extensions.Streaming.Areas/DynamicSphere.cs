using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// A sphere.
/// </summary>
public class DynamicSphere : DynamicArea
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicSphere" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected DynamicSphere() : this(default, 0f)
    {
    }

    internal DynamicSphere(Vector3 center, float radius) : base(center, radius)
    {
        Radius = radius;
    }

    /// <summary>Gets the radius.</summary>
    public virtual float Radius { get; }

    protected override bool ContainsAtOrigin(Vector3 point)
    {
        return Vector3.DistanceSquared(point, Origin) <= Radius * Radius;
    }
}
