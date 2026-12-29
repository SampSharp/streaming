using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// An area which reports players entering and leaving it. Boundaries are part of the area.
/// </summary>
public abstract class DynamicArea : StreamedComponent
{
    private readonly float _radius;

    private protected DynamicArea(Vector3 center, float radius) : base(center, radius)
    {
        _radius = radius;
    }

    /// <summary>
    /// Gets the center of the bounds of the area. An area cannot be moved.
    /// </summary>
    public override Vector3 Position
    {
        get => base.Position;
        set => throw new NotSupportedException("An area cannot be moved. Destroy it and create a new one.");
    }

    /// <inheritdoc />
    protected override float BoundsRadius => _radius;

    /// <summary>
    /// Determines whether a point is inside the area.
    /// </summary>
    public abstract bool Contains(Vector3 point);

    private protected static void ValidateRange(float min, float max)
    {
        if (float.IsNaN(min) || float.IsNaN(max) || min > max)
        {
            throw new ArgumentException($"Invalid range {min} - {max}.");
        }
    }
}
