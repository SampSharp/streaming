using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// An axis aligned rectangle on the X/Y plane, of any height.
/// </summary>
public class DynamicRectangle : DynamicArea
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicRectangle" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected DynamicRectangle() : this(default(Vector2), default(Vector2))
    {
    }

    internal DynamicRectangle(Vector2 min, Vector2 max) : base(new Vector3((min + max) / 2, 0), Vector2.Distance(min, max) / 2)
    {
        ValidateRange(min.X, max.X);
        ValidateRange(min.Y, max.Y);
        Min = min;
        Max = max;
    }

    /// <summary>Gets the corner with the lowest coordinates.</summary>
    public virtual Vector2 Min { get; }

    /// <summary>Gets the corner with the highest coordinates.</summary>
    public virtual Vector2 Max { get; }

    protected override bool ContainsAtOrigin(Vector3 point)
    {
        return point.X >= Min.X && point.X <= Max.X && point.Y >= Min.Y && point.Y <= Max.Y;
    }
}

/// <summary>
/// An axis aligned box.
/// </summary>
public class DynamicCuboid : DynamicRectangle
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicCuboid" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected DynamicCuboid() : this(default(Vector3), default(Vector3))
    {
    }

    internal DynamicCuboid(Vector3 min, Vector3 max) : base(new Vector2(min.X, min.Y), new Vector2(max.X, max.Y))
    {
        ValidateRange(min.Z, max.Z);
        MinZ = min.Z;
        MaxZ = max.Z;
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
