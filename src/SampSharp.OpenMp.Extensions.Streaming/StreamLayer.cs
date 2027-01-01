using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// The part which <see cref="PlayerStreamLayer{TItem,THandle}" /> and <see cref="GlobalStreamLayer{TItem,THandle}" />
/// share. Derive from one of those.
/// </summary>
/// <typeparam name="TItem">The type of the streamed items.</typeparam>
public abstract class StreamLayer<TItem> where TItem : StreamedComponent
{
    private readonly int _maxStreamInsPerUpdate;

    private protected StreamLayer(StreamingOptions options, IEventDispatcher eventDispatcher)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(eventDispatcher);

        EventDispatcher = eventDispatcher;

        StreamOutMargin = options.StreamOutMargin;
        _maxStreamInsPerUpdate = Math.Max(1, options.MaxStreamInsPerUpdate);
        MaxSkippedUpdates = options.MaxSkippedUpdates;
        Index = new StreamIndex<TItem>(options);
        Index.Changed += OnItemChanged;
    }

    /// <summary>
    /// Gets the items of this layer.
    /// </summary>
    protected StreamIndex<TItem> Index { get; }

    /// <summary>
    /// Gets the distance by which the range of an item which is streamed in is extended.
    /// </summary>
    protected virtual float StreamOutMargin { get; }

    /// <summary>
    /// Gets the maximum number of items which are streamed in.
    /// </summary>
    protected virtual int MaxStreamed => int.MaxValue;

    /// <summary>
    /// Gets the maximum number of items which are created in one update.
    /// </summary>
    protected virtual int MaxStreamInsPerUpdate => _maxStreamInsPerUpdate;

    private protected IEventDispatcher EventDispatcher { get; }

    private protected int MaxSkippedUpdates { get; }

    /// <summary>
    /// Drops what the items keep about a player which left the server, such as whether it may see them.
    /// </summary>
    /// <param name="player">The player.</param>
    public virtual void ForgetPlayer(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);

        foreach (var item in Index.Items)
        {
            item.Forget(player);
        }
    }

    /// <summary>
    /// Adds a new item as a component of a new entity, and adds it to this layer.
    /// </summary>
    /// <typeparam name="T">The type of the item.</typeparam>
    /// <param name="entityManager">The entity manager.</param>
    /// <param name="item">The item, which is not yet a component of an entity.</param>
    /// <param name="virtualWorld">The virtual world of the item.</param>
    /// <param name="interior">The interior of the item.</param>
    /// <param name="parent">The parent of the new entity.</param>
    protected T AddItem<T>(IEntityManager entityManager, T item, int virtualWorld, int interior, EntityId parent)
        where T : TItem
    {
        ArgumentNullException.ThrowIfNull(entityManager);
        ArgumentNullException.ThrowIfNull(item);

        item.VirtualWorld = virtualWorld;
        item.Interior = interior;

        entityManager.AddComponent(EntityId.NewEntityId(), parent, item);
        Index.Add(item);
        return item;
    }

    /// <summary>
    /// Called after a property of an item changed.
    /// </summary>
    protected virtual void OnItemChanged(TItem item, StreamedProperty property)
    {
    }

    // The line from a point to where the observer is heading.
    private protected static (Vector2 First, Vector2 Second) GetSegment(Vector3 point, in StreamObserver observer)
    {
        var first = new Vector2(point.X, point.Y);
        return (first, first + new Vector2(observer.LookAhead.X, observer.LookAhead.Y));
    }
}
