using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// An area which reports players entering and leaving it. Boundaries are part of the area.
/// </summary>
public abstract class DynamicArea : StreamedComponent, IStreamArea
{
    private readonly float _radius;

    // Where the shape was created. Its coordinates are relative to this.
    protected Vector3 Origin { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicArea" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected DynamicArea() : this(default, 0f)
    {
    }

    private protected DynamicArea(Vector3 center, float radius) : base(center, radius)
    {
        _radius = radius;
        Origin = center;
    }

    /// <summary>
    /// Gets how far the area has moved since it was created. Set <see cref="StreamedComponent.Position" /> or attach the
    /// area to move it; a height range moves along.
    /// </summary>
    public virtual Vector3 Offset => Position - Origin;

    /// <inheritdoc />
    protected override float BoundsRadius => _radius;

    /// <summary>
    /// Determines whether a point is inside the area.
    /// </summary>
    public virtual bool Contains(Vector3 point)
    {
        return ContainsAtOrigin(point - Offset);
    }

    protected abstract bool ContainsAtOrigin(Vector3 point);

    private protected static void ValidateRange(float min, float max)
    {
        if (float.IsNaN(min) || float.IsNaN(max) || min > max)
        {
            throw new ArgumentException($"Invalid range {min} - {max}.");
        }
    }
}
