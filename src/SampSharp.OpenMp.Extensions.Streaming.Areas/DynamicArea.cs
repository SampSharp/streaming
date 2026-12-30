using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// An area which reports players entering and leaving it. Boundaries are part of the area.
/// </summary>
public abstract class DynamicArea : StreamedComponent, IStreamArea
{
    private readonly float _radius;

    // Where the shape was created. Its coordinates are relative to this.
    private protected Vector3 Origin { get; }

    private protected DynamicArea(Vector3 center, float radius) : base(center, radius)
    {
        _radius = radius;
        Origin = center;
    }

    /// <summary>
    /// Gets how far the area has moved since it was created. Set <see cref="StreamedComponent.Position" /> or attach the
    /// area to move it; a height range moves along.
    /// </summary>
    public Vector3 Offset => Position - Origin;

    /// <inheritdoc />
    protected override float BoundsRadius => _radius;

    /// <summary>
    /// Determines whether a point is inside the area.
    /// </summary>
    public bool Contains(Vector3 point)
    {
        return ContainsAtOrigin(point - Offset);
    }

    private protected abstract bool ContainsAtOrigin(Vector3 point);

    private protected static void ValidateRange(float min, float max)
    {
        if (float.IsNaN(min) || float.IsNaN(max) || min > max)
        {
            throw new ArgumentException($"Invalid range {min} - {max}.");
        }
    }
}
