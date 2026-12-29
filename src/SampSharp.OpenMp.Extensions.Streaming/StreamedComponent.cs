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
    private bool _visibleByDefault = true;

    // The players for which the visibility differs from the default.
    private HashSet<Player>? _exceptions;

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

    /// <summary>
    /// Gets a value indicating whether every player, also one which connects later, may see the item.
    /// </summary>
    public bool IsVisibleToEveryone => _visibleByDefault && _exceptions is not { Count: > 0 };

    /// <summary>
    /// Determines whether a player may see the item. Distance, virtual world and interior are not considered.
    /// </summary>
    public bool IsVisibleTo(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return _visibleByDefault != (_exceptions?.Contains(player) ?? false);
    }

    /// <summary>
    /// Makes the item visible to a player. Like the other changes of visibility, this applies from the next update of
    /// the player; see <see cref="IStreamingService.Update" />.
    /// </summary>
    public virtual void ShowFor(Player player)
    {
        SetVisibility(player, true);
    }

    /// <summary>
    /// Hides the item from a player.
    /// </summary>
    public virtual void HideFor(Player player)
    {
        SetVisibility(player, false);
    }

    /// <summary>
    /// Makes the item visible to every player, also to players which connect later. This is the default.
    /// </summary>
    public virtual void ShowForAll()
    {
        _visibleByDefault = true;
        _exceptions = null;
    }

    /// <summary>
    /// Hides the item from every player, also from players which connect later. Use <see cref="ShowFor" /> to choose
    /// who sees it.
    /// </summary>
    public virtual void HideForAll()
    {
        _visibleByDefault = false;
        _exceptions = null;
    }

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
               IsVisibleTo(player) &&
               (VirtualWorld == -1 || VirtualWorld == observer.VirtualWorld) &&
               (Interior == -1 || Interior == observer.Interior) &&
               (Filter is null || Filter(player));
    }

    /// <summary>
    /// Drops what is kept for a player which left the server.
    /// </summary>
    internal void Forget(Player player)
    {
        _exceptions?.Remove(player);
    }

    private void SetVisibility(Player player, bool visible)
    {
        ArgumentNullException.ThrowIfNull(player);

        if (visible == _visibleByDefault)
        {
            _exceptions?.Remove(player);
        }
        else
        {
            (_exceptions ??= []).Add(player);
        }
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
