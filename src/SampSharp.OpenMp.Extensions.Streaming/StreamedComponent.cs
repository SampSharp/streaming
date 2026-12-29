using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// The base type of components which are streamed to players.
/// </summary>
public abstract class StreamedComponent : Component
{
    private Vector3 _position;
    private float _streamDistance;
    private int _virtualWorld = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="StreamedComponent" /> class.
    /// </summary>
    /// <param name="position">The position.</param>
    /// <param name="streamDistance">The distance from which the item is streamed in.</param>
    protected StreamedComponent(Vector3 position, float streamDistance)
    {
        ValidatePosition(position);
        ValidateDistance(streamDistance);

        _position = position;
        _streamDistance = streamDistance;
    }

    /// <summary>
    /// Gets or sets the position.
    /// </summary>
    public virtual Vector3 Position
    {
        get => _position;
        set
        {
            ValidatePosition(value);
            _position = value;
            InvalidateBounds();
            NotifyChanged(StreamedProperty.Position);
        }
    }

    /// <summary>
    /// Gets or sets the distance from which the item is streamed in; <see cref="float.PositiveInfinity" /> for any
    /// distance.
    /// </summary>
    public float StreamDistance
    {
        get => _streamDistance;
        set
        {
            ValidateDistance(value);
            _streamDistance = value;
            InvalidateBounds();
        }
    }

    /// <summary>
    /// Gets or sets the virtual world in which the item is streamed in, or -1 for every virtual world.
    /// </summary>
    public int VirtualWorld
    {
        get => _virtualWorld;
        set
        {
            ValidateVirtualWorld(value);
            _virtualWorld = value;
            NotifyChanged(StreamedProperty.VirtualWorld);
        }
    }

    /// <summary>
    /// Gets or sets the interior in which the item is streamed in, or -1 for every interior.
    /// </summary>
    public int Interior { get; set; } = -1;

    /// <summary>
    /// Gets or sets the priority. When more items are in range than the limit allows, items with a higher priority are
    /// streamed in first; items of equal priority by distance.
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the item is streamed in at all.
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets a filter which decides per player whether the item may be streamed in.
    /// </summary>
    public Func<Player, bool>? Filter { get; set; }

    internal IStreamIndex? Index { get; set; }

    /// <summary>
    /// Gets the center of the area in which the item is relevant.
    /// </summary>
    protected internal virtual Vector3 BoundsCenter => Position;

    /// <summary>
    /// Gets the radius of the area in which the item is relevant.
    /// </summary>
    protected internal virtual float BoundsRadius => StreamDistance;

    /// <summary>
    /// Determines whether the item may be streamed in for the specified observer, apart from distance and limits.
    /// </summary>
    internal bool IsAvailableTo(Player player, in StreamObserver observer)
    {
        return IsEnabled &&
               (VirtualWorld == -1 || VirtualWorld == observer.VirtualWorld) &&
               (Interior == -1 || Interior == observer.Interior) &&
               (Filter is null || Filter(player));
    }

    /// <summary>
    /// Updates the spatial index after <see cref="BoundsCenter" /> or <see cref="BoundsRadius" /> changed.
    /// </summary>
    protected void InvalidateBounds()
    {
        Index?.UpdateBounds(this);
    }

    /// <summary>
    /// Informs the streamer that a property changed, so it can update the instances which are streamed in.
    /// </summary>
    /// <param name="property">The property which changed.</param>
    protected void NotifyChanged(StreamedProperty property)
    {
        Index?.NotifyChanged(this, property);
    }

    /// <summary>
    /// Validates a virtual world which is about to be set.
    /// </summary>
    protected virtual void ValidateVirtualWorld(int virtualWorld)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(virtualWorld, -1);
    }

    /// <inheritdoc />
    protected override void OnDestroyComponent()
    {
        Index?.RemoveItem(this);
    }

    private static void ValidatePosition(Vector3 position)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z))
        {
            throw new ArgumentOutOfRangeException(nameof(position), position, "The position must be finite.");
        }
    }

    private static void ValidateDistance(float distance)
    {
        if (float.IsNaN(distance) || distance < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(distance), distance, "The distance must not be negative.");
        }
    }
}
