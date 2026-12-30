using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// An axis aligned rectangle on the X/Y plane, of any height.
/// </summary>
public class DynamicRectangle : DynamicArea
{
    internal DynamicRectangle(Vector2 min, Vector2 max) : base(new Vector3((min + max) / 2, 0), Vector2.Distance(min, max) / 2)
    {
        ValidateRange(min.X, max.X);
        ValidateRange(min.Y, max.Y);
        Min = min;
        Max = max;
    }

    /// <summary>Gets the corner with the lowest coordinates.</summary>
    public Vector2 Min { get; }

    /// <summary>Gets the corner with the highest coordinates.</summary>
    public Vector2 Max { get; }

    private protected override bool ContainsAtOrigin(Vector3 point)
    {
        return point.X >= Min.X && point.X <= Max.X && point.Y >= Min.Y && point.Y <= Max.Y;
    }
}

/// <summary>
/// An axis aligned box.
/// </summary>
public class DynamicCuboid : DynamicRectangle
{
    internal DynamicCuboid(Vector3 min, Vector3 max) : base(new Vector2(min.X, min.Y), new Vector2(max.X, max.Y))
    {
        ValidateRange(min.Z, max.Z);
        MinZ = min.Z;
        MaxZ = max.Z;
    }

    /// <summary>Gets the lowest height.</summary>
    public float MinZ { get; }

    /// <summary>Gets the highest height.</summary>
    public float MaxZ { get; }

    private protected override bool ContainsAtOrigin(Vector3 point)
    {
        return point.Z >= MinZ && point.Z <= MaxZ && base.ContainsAtOrigin(point);
    }
}
