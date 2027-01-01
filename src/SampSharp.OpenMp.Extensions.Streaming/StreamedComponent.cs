using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// The base type of components which are streamed to players.
/// </summary>
public abstract class StreamedComponent : Component
{
    private Vector3 _position;
    private float _streamDistance;
    private int _priority;
    private int _virtualWorld = -1;
    private int _interior = -1;

    // Only set when there is more than one.
    private int[]? _virtualWorlds;
    private int[]? _interiors;
    private bool _isEnabled = true;
    private Func<Player, bool>? _filter;
    private bool _isFilterPolled = true;
    private bool _visibleByDefault = true;

    private IStreamArea? _area;

    // The items which are limited to this item as their area.
    private HashSet<StreamedComponent>? _limited;

    // The players for which the visibility differs from the default.
    private HashSet<Player>? _exceptions;

    private Func<Vector3>? _follow;
    private Component? _attachedTo;
    private Vector3 _attachmentOffset;

    /// <summary>
    /// Initializes a new instance of the <see cref="StreamedComponent" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected StreamedComponent() : this(default, 0f)
    {
    }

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
            Detach();
            _position = value;
            InvalidateBounds();
            NotifyChanged(StreamedProperty.Position);
        }
    }

    /// <summary>
    /// Gets or sets the distance from which the item is streamed in; <see cref="float.PositiveInfinity" /> for any
    /// distance.
    /// </summary>
    public virtual float StreamDistance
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
    /// Gets or sets the virtual world in which the item is streamed in, or -1 for every virtual world. It is also -1
    /// when there is more than one, see <see cref="VirtualWorlds" />.
    /// </summary>
    public virtual int VirtualWorld
    {
        get => _virtualWorld;
        set
        {
            ValidateVirtualWorld(value);
            _virtualWorld = value;
            _virtualWorlds = null;
            NotifyChanged(StreamedProperty.VirtualWorld);
        }
    }

    /// <summary>
    /// Gets or sets the interior in which the item is streamed in, or -1 for every interior. It is also -1 when there is
    /// more than one, see <see cref="Interiors" />.
    /// </summary>
    public virtual int Interior
    {
        get => _interior;
        set
        {
            _interior = value;
            _interiors = null;
            MarkChanged();
        }
    }

    /// <summary>
    /// Gets the virtual worlds in which the item is streamed in; empty for every virtual world.
    /// </summary>
    public virtual IReadOnlyList<int> VirtualWorlds => _virtualWorlds ?? (_virtualWorld == -1 ? [] : [_virtualWorld]);

    /// <summary>
    /// Gets the interiors in which the item is streamed in; empty for every interior.
    /// </summary>
    public virtual IReadOnlyList<int> Interiors => _interiors ?? (_interior == -1 ? [] : [_interior]);

    /// <summary>
    /// Sets the virtual worlds in which the item is streamed in. None means every virtual world.
    /// </summary>
    /// <param name="virtualWorlds">The virtual worlds.</param>
    /// <exception cref="NotSupportedException">The item cannot be in more than one virtual world, such as an actor.
    /// </exception>
    public virtual void SetVirtualWorlds(params ReadOnlySpan<int> virtualWorlds)
    {
        var values = virtualWorlds.ToArray().Distinct().ToArray();
        if (values.Length <= 1)
        {
            VirtualWorld = values.Length == 0 ? -1 : values[0];
            return;
        }

        if (!SupportsMultipleVirtualWorlds)
        {
            throw new NotSupportedException("This item cannot be in more than one virtual world.");
        }

        foreach (var value in values)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value, nameof(virtualWorlds));
        }

        _virtualWorld = -1;
        _virtualWorlds = values;
        NotifyChanged(StreamedProperty.VirtualWorld);
    }

    /// <summary>
    /// Sets the interiors in which the item is streamed in. None means every interior.
    /// </summary>
    /// <param name="interiors">The interiors.</param>
    public virtual void SetInteriors(params ReadOnlySpan<int> interiors)
    {
        var values = interiors.ToArray().Distinct().ToArray();
        if (values.Length <= 1)
        {
            Interior = values.Length == 0 ? -1 : values[0];
            return;
        }

        foreach (var value in values)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value, nameof(interiors));
        }

        _interior = -1;
        _interiors = values;
        MarkChanged();
    }

    /// <summary>
    /// Gets or sets the priority. When more items are in range than the limit allows, items with a higher priority are
    /// streamed in first; items of equal priority by distance.
    /// </summary>
    public virtual int Priority
    {
        get => _priority;
        set
        {
            if (_priority != value)
            {
                _priority = value;
                Index?.UpdatePriority(this);
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the item is streamed in at all.
    /// </summary>
    public virtual bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled != value)
            {
                _isEnabled = value;
                MarkUrgent();
            }
        }
    }

    /// <summary>
    /// Gets or sets a filter which decides per player whether the item may be streamed in.
    /// </summary>
    public virtual Func<Player, bool>? Filter
    {
        get => _filter;
        set
        {
            _filter = value;
            MarkUrgent();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="Filter" /> is asked again on every update of a player, which is
    /// the default. Set it to <see langword="false" /> and call <see cref="RefreshFilter" /> when the outcome changes, so
    /// players which stand still near the item can be skipped.
    /// </summary>
    public virtual bool IsFilterPolled
    {
        get => _isFilterPolled;
        set
        {
            if (_isFilterPolled != value)
            {
                _isFilterPolled = value;
                MarkUrgent();
            }
        }
    }

    /// <summary>
    /// Has <see cref="Filter" /> asked again on the next server tick.
    /// </summary>
    public virtual void RefreshFilter()
    {
        MarkUrgent();
    }

    // Whether the outcome of the filter can change without the layers being told.
    internal bool HasPolledFilter => _filter is not null && _isFilterPolled;

    /// <summary>
    /// Gets or sets the area outside which players don't get the item, or <see langword="null" />. Only the shape of the
    /// area counts, at the position of the player; its virtual world, interior and visibility do not. Nobody gets the item
    /// once a <see cref="Component" /> which is its area is destroyed.
    /// </summary>
    public virtual IStreamArea? Area
    {
        get => _area;
        set
        {
            if (ReferenceEquals(_area, value))
            {
                return;
            }

            (_area as StreamedComponent)?._limited?.Remove(this);
            _area = value;

            if (value is StreamedComponent area)
            {
                (area._limited ??= []).Add(this);
            }

            MarkUrgent();
        }
    }

    /// <summary>
    /// Gets a value indicating whether some players in range may be left out, because of the visibility, interiors,
    /// more than one virtual world, <see cref="Filter" /> or <see cref="Area" />.
    /// </summary>
    public virtual bool IsRestricted => !IsVisibleToEveryone || _interior != -1 || _interiors is not null ||
                                _virtualWorlds is not null || _filter is not null || _area is not null;

    /// <summary>
    /// Gets a value indicating whether every player, also one which connects later, may see the item.
    /// </summary>
    public virtual bool IsVisibleToEveryone => _visibleByDefault && _exceptions is not { Count: > 0 };

    /// <summary>
    /// Determines whether a player may see the item. Distance, virtual world and interior are not considered.
    /// </summary>
    public virtual bool IsVisibleTo(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return _visibleByDefault != (_exceptions?.Contains(player) ?? false);
    }

    /// <summary>
    /// Makes the item visible to a player. Like the other changes of visibility, this applies on the next server tick.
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
        if (!IsVisibleToEveryone)
        {
            _visibleByDefault = true;
            _exceptions = null;
            MarkUrgent();
        }
    }

    /// <summary>
    /// Hides the item from every player, also from players which connect later. Use <see cref="ShowFor" /> to choose
    /// who sees it.
    /// </summary>
    public virtual void HideForAll()
    {
        if (_visibleByDefault || _exceptions is { Count: > 0 })
        {
            _visibleByDefault = false;
            _exceptions = null;
            MarkUrgent();
        }
    }

    /// <summary>
    /// Gets what the item is attached to, or <see langword="null" />.
    /// </summary>
    public virtual Component? AttachedTo => _attachedTo;

    /// <summary>
    /// Gets the offset from the position of what the item is attached to.
    /// </summary>
    public virtual Vector3 AttachmentOffset => _attachmentOffset;

    /// <summary>
    /// Gets a value indicating whether the client moves the streamed instances along with what the item is attached to.
    /// Otherwise they are moved by the server once per update.
    /// </summary>
    protected virtual bool FollowsNatively => false;

    /// <summary>
    /// Attaches the item to a player, so it follows the player until <see cref="Detach" /> or a change of
    /// <see cref="Position" />. The offset is in world axes, except where the client moves the item itself.
    /// </summary>
    public virtual void AttachTo(Player target, Vector3 offset = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        Attach(target, () => target.Position, offset);
    }

    /// <summary>
    /// Attaches the item to a vehicle.
    /// </summary>
    public virtual void AttachTo(Vehicle target, Vector3 offset = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        Attach(target, () => target.Position, offset);
    }

    /// <summary>
    /// Attaches the item to another streamed item.
    /// </summary>
    public virtual void AttachTo(StreamedComponent target, Vector3 offset = default)
    {
        ArgumentNullException.ThrowIfNull(target);

        for (Component? x = target; x is StreamedComponent streamed; x = streamed.AttachedTo)
        {
            if (ReferenceEquals(streamed, this))
            {
                throw new ArgumentException("An item cannot be attached to itself, also not indirectly.", nameof(target));
            }
        }

        Attach(target, () => target.Position, offset);
    }

    /// <summary>
    /// Detaches the item, which stays where it is.
    /// </summary>
    public virtual void Detach()
    {
        if (AttachedTo is null)
        {
            return;
        }

        _attachedTo = null;
        _follow = null;
        Index?.SetAttached(this, false);
        NotifyChanged(StreamedProperty.Attachment);
    }

    internal void Follow()
    {
        if (AttachedTo is not { IsComponentAlive: true } || _follow is null)
        {
            Detach();
            return;
        }

        var position = _follow() + AttachmentOffset;
        if (position == _position)
        {
            return;
        }

        ValidatePosition(position);
        _position = position;
        InvalidateBounds();

        if (!FollowsNatively)
        {
            NotifyChanged(StreamedProperty.Position);
        }
    }

    private void Attach(Component target, Func<Vector3> position, Vector3 offset)
    {
        ValidatePosition(offset);

        _attachedTo = target;
        _attachmentOffset = offset;
        _follow = position;
        _position = position() + offset;

        Index?.SetAttached(this, true);
        InvalidateBounds();
        NotifyChanged(StreamedProperty.Attachment);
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
               Matches(_virtualWorld, _virtualWorlds, observer.VirtualWorld) &&
               Matches(_interior, _interiors, observer.Interior) &&
               (_area is null || IsInArea(observer.Position)) &&
               (Filter is null || Filter(player));
    }

    private static bool Matches(int single, int[]? several, int value)
    {
        return several is null ? single == -1 || single == value : Array.IndexOf(several, value) >= 0;
    }

    private bool IsInArea(Vector3 position)
    {
        return _area is not Component { IsComponentAlive: false } && _area!.Contains(position);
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

        var changed = visible == _visibleByDefault
            ? _exceptions?.Remove(player) ?? false
            : (_exceptions ??= []).Add(player);

        if (changed)
        {
            MarkUrgent();
        }
    }

    private void MarkUrgent()
    {
        Index?.MarkUrgent(this);
    }

    private void MarkChanged()
    {
        Index?.MarkChanged(this);
    }

    /// <summary>
    /// Updates the spatial index after <see cref="BoundsCenter" /> or <see cref="BoundsRadius" /> changed.
    /// </summary>
    protected void InvalidateBounds()
    {
        Index?.UpdateBounds(this);

        // Who is in the area has changed for the items which are limited to it.
        if (_limited is not null)
        {
            foreach (var item in _limited)
            {
                item.MarkChanged();
            }
        }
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
    /// Gets a value indicating whether the item can be in more than one virtual world.
    /// </summary>
    protected virtual bool SupportsMultipleVirtualWorlds => true;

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
        (_area as StreamedComponent)?._limited?.Remove(this);

        if (_limited is not null)
        {
            foreach (var item in _limited)
            {
                item.MarkUrgent();
            }
        }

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
