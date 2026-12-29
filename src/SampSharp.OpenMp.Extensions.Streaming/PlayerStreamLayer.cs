using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// The base type of layers which stream items to each player separately.
/// </summary>
/// <typeparam name="TItem">The type of the streamed items.</typeparam>
/// <typeparam name="THandle">The type which represents an item which is streamed in for a player.</typeparam>
public abstract class PlayerStreamLayer<TItem, THandle> : IStreamLayer
    where TItem : StreamedComponent
    where THandle : class
{
    private readonly Dictionary<Player, Dictionary<TItem, THandle>> _players = [];
    private readonly HashSet<Player> _updating = [];
    private readonly IEventDispatcher _eventDispatcher;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlayerStreamLayer{TItem,THandle}" /> class.
    /// </summary>
    /// <param name="options">The streaming options.</param>
    /// <param name="eventDispatcher">The dispatcher of the stream events.</param>
    protected PlayerStreamLayer(StreamingOptions options, IEventDispatcher eventDispatcher)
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
    protected virtual float StreamOutMargin { get; }

    /// <summary>
    /// Gets the maximum number of items which are streamed in for a player.
    /// </summary>
    protected virtual int MaxStreamed => int.MaxValue;

    /// <inheritdoc />
    public void UpdatePlayer(Player player, in StreamObserver observer)
    {
        ArgumentNullException.ThrowIfNull(player);

        // An event handler may request an update while this player is being updated.
        if (!_updating.Add(player))
        {
            return;
        }

        try
        {
            if (!_players.TryGetValue(player, out var streamed))
            {
                _players[player] = streamed = [];
            }

            var selected = Select(player, observer, streamed);

            var leaving = streamed.Keys.Where(item => !selected.Contains(item)).ToArray();
            foreach (var item in leaving)
            {
                Remove(player, streamed, item);
            }

            foreach (var item in selected)
            {
                // An earlier event handler may have destroyed the item or removed the player.
                if (streamed.ContainsKey(item) || !Index.Contains(item) || !IsTracked(player, streamed))
                {
                    continue;
                }

                var handle = StreamIn(player, item);
                if (handle is not null)
                {
                    streamed[item] = handle;
                    OnStreamedIn(player, item);
                }
            }
        }
        finally
        {
            _updating.Remove(player);
        }
    }

    /// <inheritdoc />
    public virtual void RemovePlayer(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);

        if (_players.Remove(player, out var streamed))
        {
            foreach (var (item, handle) in streamed)
            {
                StreamOut(player, item, handle);
            }

            // A running update of this player must not stream these out again.
            streamed.Clear();
        }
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
    }

    /// <summary>
    /// Determines whether an item is streamed in for a player.
    /// </summary>
    public bool IsStreamedIn(Player player, TItem item)
    {
        return _players.TryGetValue(player, out var streamed) && streamed.ContainsKey(item);
    }

    /// <summary>
    /// Gets the handle of an item which is streamed in for a player, or <see langword="null" />.
    /// </summary>
    protected THandle? GetHandle(Player player, TItem item)
    {
        return _players.TryGetValue(player, out var streamed) ? streamed.GetValueOrDefault(item) : null;
    }

    /// <summary>
    /// Gets the items which are streamed in for a player.
    /// </summary>
    protected IReadOnlyCollection<TItem> GetStreamed(Player player)
    {
        return _players.TryGetValue(player, out var streamed) ? streamed.Keys.ToArray() : [];
    }

    /// <summary>
    /// Gets the players for which an item is streamed in, with the handle of each.
    /// </summary>
    protected IEnumerable<(Player Player, THandle Handle)> GetViewers(TItem item)
    {
        foreach (var (player, streamed) in _players)
        {
            if (streamed.TryGetValue(item, out var handle))
            {
                yield return (player, handle);
            }
        }
    }

    /// <summary>
    /// Replaces the handle of an item which is streamed in for a player.
    /// </summary>
    protected void Recreate(Player player, TItem item)
    {
        if (!_players.TryGetValue(player, out var streamed) || !streamed.Remove(item, out var old))
        {
            return;
        }

        StreamOut(player, item, old);

        var handle = StreamIn(player, item);
        if (handle is not null)
        {
            streamed[item] = handle;
        }
    }

    /// <summary>
    /// Gets the point around which the index is searched.
    /// </summary>
    protected virtual Vector3 GetQueryPoint(in StreamObserver observer)
    {
        return observer.ViewPosition;
    }

    /// <summary>
    /// Determines whether an item is in range of an observer and how far away it is.
    /// </summary>
    protected virtual bool TryGetDistance(TItem item, in StreamObserver observer, bool isStreamedIn, out float distance)
    {
        distance = Vector3.Distance(observer.ViewPosition, item.Position);
        return distance <= item.StreamDistance + (isStreamedIn ? StreamOutMargin : 0);
    }

    /// <summary>
    /// Creates an item for a player. Returns <see langword="null" /> if it could not be created.
    /// </summary>
    protected abstract THandle? StreamIn(Player player, TItem item);

    /// <summary>
    /// Destroys an item for a player. The item may already be destroyed.
    /// </summary>
    protected abstract void StreamOut(Player player, TItem item, THandle handle);

    /// <summary>
    /// Called after an item was streamed in. Raises <c>OnDynamicStreamIn(StreamedComponent, Player)</c>.
    /// </summary>
    protected virtual void OnStreamedIn(Player player, TItem item)
    {
        StreamEvents.Raise(_eventDispatcher, StreamEvents.StreamIn, item, player);
    }

    /// <summary>
    /// Called after an item was streamed out because it went out of range or became unavailable. Raises
    /// <c>OnDynamicStreamOut(StreamedComponent, Player)</c>.
    /// </summary>
    protected virtual void OnStreamedOut(Player player, TItem item)
    {
        StreamEvents.Raise(_eventDispatcher, StreamEvents.StreamOut, item, player);
    }

    /// <summary>
    /// Called after a property of an item changed.
    /// </summary>
    protected virtual void OnItemChanged(TItem item, StreamedProperty property)
    {
    }

    /// <summary>
    /// Called after an item was destroyed.
    /// </summary>
    protected virtual void OnItemRemoved(TItem item)
    {
        foreach (var (player, streamed) in _players)
        {
            if (streamed.Remove(item, out var handle))
            {
                StreamOut(player, item, handle);
            }
        }
    }

    private HashSet<TItem> Select(Player player, in StreamObserver observer, Dictionary<TItem, THandle> streamed)
    {
        var nearby = new List<TItem>();
        Index.Query(GetQueryPoint(observer), StreamOutMargin, nearby);

        var candidates = new List<StreamCandidate<TItem>>(nearby.Count);
        foreach (var item in nearby)
        {
            var isStreamedIn = streamed.ContainsKey(item);
            if (item.IsAvailableTo(player, observer) && TryGetDistance(item, observer, isStreamedIn, out var distance))
            {
                // Favor what is streamed in, so two items at the limit do not take turns.
                candidates.Add(new StreamCandidate<TItem>(item, isStreamedIn ? Math.Max(0, distance - StreamOutMargin) : distance));
            }
        }

        var max = Math.Max(0, MaxStreamed);
        if (candidates.Count > max)
        {
            candidates.Sort(StreamCandidate<TItem>.Order);
            candidates.RemoveRange(max, candidates.Count - max);
        }

        return candidates.Select(x => x.Item).ToHashSet();
    }

    private bool IsTracked(Player player, Dictionary<TItem, THandle> streamed)
    {
        return _players.TryGetValue(player, out var current) && ReferenceEquals(current, streamed);
    }

    private void Remove(Player player, Dictionary<TItem, THandle> streamed, TItem item)
    {
        if (streamed.Remove(item, out var handle))
        {
            StreamOut(player, item, handle);
            OnStreamedOut(player, item);
        }
    }
}
