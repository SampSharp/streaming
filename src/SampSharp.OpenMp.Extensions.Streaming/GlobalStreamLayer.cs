using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// The base type of layers which stream items which exist once for all players. An item is streamed in while it is in
/// range of at least one player. When more items are in range than the limit allows, the ones with the highest priority
/// which are nearest to any player are chosen.
/// </summary>
/// <typeparam name="TItem">The type of the streamed items.</typeparam>
/// <typeparam name="THandle">The type which represents an item which is streamed in.</typeparam>
public abstract class GlobalStreamLayer<TItem, THandle> : IStreamLayer
    where TItem : StreamedComponent
    where THandle : class
{
    private readonly Dictionary<Player, StreamObserver> _observers = [];
    private readonly Dictionary<TItem, THandle> _streamed = [];
    private readonly IEventDispatcher _eventDispatcher;

    /// <summary>
    /// Initializes a new instance of the <see cref="GlobalStreamLayer{TItem,THandle}" /> class.
    /// </summary>
    /// <param name="options">The streaming options.</param>
    /// <param name="eventDispatcher">The dispatcher of the stream events.</param>
    protected GlobalStreamLayer(StreamingOptions options, IEventDispatcher eventDispatcher)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(eventDispatcher);

        _eventDispatcher = eventDispatcher;

        StreamOutMargin = options.StreamOutMargin;
        Index = new StreamIndex<TItem>(options);
        Index.Removed += OnItemRemoved;
        Index.Changed += OnItemChanged;
    }

    /// <summary>
    /// Gets the items of this layer.
    /// </summary>
    protected StreamIndex<TItem> Index { get; }

    /// <summary>
    /// Gets the distance by which the range of an item which is streamed in is extended.
    /// </summary>
    protected float StreamOutMargin { get; }

    /// <summary>
    /// Gets the maximum number of items which are streamed in.
    /// </summary>
    protected virtual int MaxStreamed => int.MaxValue;

    /// <inheritdoc />
    public void UpdatePlayer(Player player, in StreamObserver observer)
    {
        ArgumentNullException.ThrowIfNull(player);
        _observers[player] = observer;
    }

    /// <inheritdoc />
    public void RemovePlayer(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        _observers.Remove(player);
    }

    /// <inheritdoc />
    public void ForgetPlayer(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);

        foreach (var item in Index.Items)
        {
            item.Forget(player);
        }
    }

    /// <inheritdoc />
    public virtual void Update()
    {
        var best = new Dictionary<TItem, float>();
        var nearby = new List<TItem>();

        foreach (var (player, observer) in _observers)
        {
            nearby.Clear();
            Index.Query(observer.ViewPosition, StreamOutMargin, nearby);

            foreach (var item in nearby)
            {
                if (!item.IsAvailableTo(player, observer))
                {
                    continue;
                }

                var isStreamedIn = _streamed.ContainsKey(item);
                var distance = Vector3.Distance(observer.ViewPosition, item.Position);
                if (distance > item.StreamDistance + (isStreamedIn ? StreamOutMargin : 0))
                {
                    continue;
                }

                if (isStreamedIn)
                {
                    distance = Math.Max(0, distance - StreamOutMargin);
                }

                if (!best.TryGetValue(item, out var current) || distance < current)
                {
                    best[item] = distance;
                }
            }
        }

        var candidates = best.Select(x => new StreamCandidate<TItem>(x.Key, x.Value)).ToList();
        var max = Math.Max(0, MaxStreamed);
        if (candidates.Count > max)
        {
            candidates.Sort(StreamCandidate<TItem>.Order);
            candidates.RemoveRange(max, candidates.Count - max);
        }

        var selected = candidates.Select(x => x.Item).ToHashSet();

        foreach (var item in _streamed.Keys.Where(item => !selected.Contains(item)).ToArray())
        {
            if (_streamed.Remove(item, out var handle))
            {
                StreamOut(item, handle);
            }
        }

        foreach (var item in selected)
        {
            if (_streamed.ContainsKey(item) || !Index.Contains(item))
            {
                continue;
            }

            var handle = StreamIn(item);
            if (handle is not null)
            {
                _streamed[item] = handle;
                OnStreamedIn(item);
            }
        }
    }

    /// <summary>
    /// Gets the handle of an item which is streamed in, or <see langword="null" />.
    /// </summary>
    protected THandle? GetHandle(TItem item)
    {
        return _streamed.GetValueOrDefault(item);
    }

    /// <summary>
    /// Finds the item of which the handle matches.
    /// </summary>
    protected TItem? FindItem(Func<THandle, bool> predicate)
    {
        return _streamed.FirstOrDefault(x => predicate(x.Value)).Key;
    }

    /// <summary>
    /// Creates an item. Returns <see langword="null" /> if it could not be created.
    /// </summary>
    protected abstract THandle? StreamIn(TItem item);

    /// <summary>
    /// Destroys an item. The item may already be destroyed.
    /// </summary>
    protected abstract void StreamOut(TItem item, THandle handle);

    /// <summary>
    /// Called after an item was streamed in.
    /// </summary>
    protected virtual void OnStreamedIn(TItem item)
    {
    }

    /// <summary>
    /// Raises <c>OnDynamicStreamIn(StreamedComponent, Player)</c>. An item of a global layer exists for all players, so
    /// the layer decides when a player starts to see it.
    /// </summary>
    protected void RaiseStreamIn(TItem item, Player player)
    {
        StreamEvents.Raise(_eventDispatcher, StreamEvents.StreamIn, item, player);
    }

    /// <summary>
    /// Raises <c>OnDynamicStreamOut(StreamedComponent, Player)</c>.
    /// </summary>
    protected void RaiseStreamOut(TItem item, Player player)
    {
        StreamEvents.Raise(_eventDispatcher, StreamEvents.StreamOut, item, player);
    }

    /// <summary>
    /// Called after a property of an item changed.
    /// </summary>
    protected virtual void OnItemChanged(TItem item, StreamedProperty property)
    {
    }

    private void OnItemRemoved(TItem item)
    {
        if (_streamed.Remove(item, out var handle))
        {
            StreamOut(item, handle);
        }
    }
}
