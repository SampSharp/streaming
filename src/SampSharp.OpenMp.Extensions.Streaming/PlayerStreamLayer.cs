using System.Numerics;
using SampSharp.Entities.SAMP.Streaming.Spatial;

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
    private readonly Dictionary<Player, int> _maxStreamed = [];
    private readonly Dictionary<Player, TItem> _pinned = [];
    private readonly int _maxStreamInsPerUpdate;
    private readonly Dictionary<Player, Settled> _settled = [];
    private readonly int _maxSkippedUpdates;

    // Reused between updates. An event handler can update another player, so there may be more than one.
    private readonly Stack<Buffers> _buffers = [];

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
        _maxStreamInsPerUpdate = Math.Max(1, options.MaxStreamInsPerUpdate);
        _maxSkippedUpdates = options.UpdateInterval > TimeSpan.Zero
            ? Math.Max(0, (int)Math.Ceiling(options.IdleUpdateInterval / options.UpdateInterval) - 1)
            : 0;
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
    /// Gets or sets how far beyond its bounds a change of an item causes a player to be updated. Set this before adding
    /// items.
    /// </summary>
    protected float ChangeMargin
    {
        get => Index.ChangeMargin;
        set => Index.ChangeMargin = value;
    }

    /// <summary>
    /// Gets how far a player may move without being updated while nothing else changes.
    /// </summary>
    protected virtual float IdleTolerance => 0.5f;

    /// <summary>
    /// Gets the maximum number of items which are streamed in for a player.
    /// </summary>
    protected virtual int MaxStreamed => int.MaxValue;

    /// <summary>
    /// Gets the maximum number of items which are created in one update of a player.
    /// </summary>
    protected virtual int MaxStreamInsPerUpdate => _maxStreamInsPerUpdate;

    /// <summary>
    /// Gets the maximum number of items which are streamed in for a player.
    /// </summary>
    /// <param name="player">The player.</param>
    public int GetMaxStreamed(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return _maxStreamed.TryGetValue(player, out var max) ? max : MaxStreamed;
    }

    /// <summary>
    /// Overrides the maximum number of items which are streamed in for a player, until the player disconnects.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="max">The maximum, or <see langword="null" /> for the default.</param>
    public void SetMaxStreamed(Player player, int? max)
    {
        ArgumentNullException.ThrowIfNull(player);

        if (max is { } value)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value, nameof(max));
            _maxStreamed[player] = value;
        }
        else
        {
            _maxStreamed.Remove(player);
        }
    }

    /// <inheritdoc />
    public virtual void UpdatePlayer(Player player, in StreamObserver observer)
    {
        ArgumentNullException.ThrowIfNull(player);

        // An event handler may request an update while this player is being updated.
        if (!_updating.Add(player))
        {
            return;
        }

        var buffers = _buffers.Count > 0 ? _buffers.Pop() : new Buffers();

        try
        {
            if (!_players.TryGetValue(player, out var streamed))
            {
                _players[player] = streamed = [];
            }

            _settled.Remove(player);

            // Read before the update, so changes which event handlers make are seen next time.
            var version = Index.Version;
            var limit = GetMaxStreamed(player);

            Select(player, observer, streamed, buffers);
            StreamOutLeaving(player, streamed, buffers);
            StreamInPending(player, streamed, buffers);

            // The next updates have nothing to do if everything selected is there, and no filter can change its mind.
            if (_maxSkippedUpdates > 0 && !buffers.HasFilter && IsTracked(player, streamed) &&
                AllStreamedIn(streamed, buffers.Candidates))
            {
                _settled[player] = new Settled(observer, version, limit, 0);
            }
        }
        finally
        {
            buffers.Clear();
            _buffers.Push(buffers);
            _updating.Remove(player);
        }
    }

    /// <inheritdoc />
    public void RefreshPlayer(Player player, in StreamObserver observer)
    {
        ArgumentNullException.ThrowIfNull(player);

        if (_settled.TryGetValue(player, out var settled) && settled.Skipped < _maxSkippedUpdates &&
            IsUnchanged(player, settled, observer))
        {
            _settled[player] = settled with { Skipped = settled.Skipped + 1 };
            return;
        }

        UpdatePlayer(player, observer);
    }

    /// <inheritdoc />
    public bool StartAddedItems()
    {
        return Index.TakeAdded();
    }

    /// <inheritdoc />
    public void UpdateForAddedItems(Player player, in StreamObserver observer)
    {
        var point = GetQueryPoint(observer);
        var first = new Vector2(point.X, point.Y);
        var second = first + new Vector2(observer.LookAhead.X, observer.LookAhead.Y);

        if (Index.IsNearAdded(first) || Index.IsNearAdded(second))
        {
            UpdatePlayer(player, observer);
        }
    }

    /// <inheritdoc />
    public virtual void RemovePlayer(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);

        _pinned.Remove(player);
        _settled.Remove(player);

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

        _maxStreamed.Remove(player);
        _pinned.Remove(player);

        foreach (var item in Index.Items)
        {
            item.Forget(player);
        }
    }

    /// <inheritdoc />
    public virtual void Update()
    {
        Index.FollowAttachments();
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

        _settled.Remove(player);
        StreamOut(player, item, old);

        var handle = StreamIn(player, item);
        if (handle is not null)
        {
            streamed[item] = handle;
        }
    }

    /// <summary>
    /// Gets the number of items which can still be created for a player, such as the free room in a pool of the server.
    /// Nothing is streamed in while it is zero.
    /// </summary>
    protected virtual int GetFreeSlots(Player player)
    {
        return int.MaxValue;
    }

    /// <summary>
    /// Keeps an item streamed in for a player while it is available to the player, even if it is out of range. A player
    /// has one pinned item at most. The item is streamed in if it is not yet.
    /// </summary>
    /// <returns>The handle of the item, or <see langword="null" /> if it could not be streamed in.</returns>
    protected THandle? Pin(Player player, TItem item)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(item);

        if (!_players.TryGetValue(player, out var streamed) || !Index.Contains(item))
        {
            return null;
        }

        if (!streamed.TryGetValue(item, out var handle))
        {
            if (GetFreeSlots(player) <= 0 || (handle = StreamIn(player, item)) is null)
            {
                return null;
            }

            streamed[item] = handle;
            OnStreamedIn(player, item);
        }

        _pinned[player] = item;
        _settled.Remove(player);
        return handle;
    }

    /// <summary>
    /// Releases the pinned item of a player.
    /// </summary>
    protected void Unpin(Player player)
    {
        _pinned.Remove(player);
        _settled.Remove(player);
    }

    /// <summary>
    /// Gets the pinned item of a player, or <see langword="null" />.
    /// </summary>
    protected TItem? GetPinned(Player player)
    {
        return _pinned.GetValueOrDefault(player);
    }

    /// <summary>
    /// Finds the item of a handle which is streamed in for a player.
    /// </summary>
    protected TItem? FindItem(Player player, Func<THandle, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        if (_players.TryGetValue(player, out var streamed))
        {
            foreach (var (item, handle) in streamed)
            {
                if (predicate(handle))
                {
                    return item;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Determines whether an item may be streamed in for a player, apart from distance and limits.
    /// </summary>
    protected bool IsAvailable(Player player, TItem item, in StreamObserver observer)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.IsAvailableTo(player, observer);
    }

    /// <summary>
    /// Gets the point around which the index is searched.
    /// </summary>
    protected virtual Vector3 GetQueryPoint(in StreamObserver observer)
    {
        return observer.ViewPosition;
    }

    /// <summary>
    /// Determines whether an item is in range of an observer and how far away it is. With a limit, the search stops
    /// based on the horizontal distance to the query point, so the distance must not be smaller than that.
    /// </summary>
    protected virtual bool TryGetDistance(TItem item, in StreamObserver observer, bool isStreamedIn, out float distance)
    {
        distance = observer.DistanceTo(item.Position);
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
        foreach (var player in _pinned.Where(x => x.Value == item).Select(x => x.Key).ToArray())
        {
            _pinned.Remove(player);
        }

        foreach (var (player, streamed) in _players)
        {
            if (streamed.Remove(item, out var handle))
            {
                StreamOut(player, item, handle);
            }
        }
    }

    private bool IsUnchanged(Player player, in Settled settled, in StreamObserver observer)
    {
        var last = settled.Observer;
        var tolerance = IdleTolerance * IdleTolerance;
        if (observer.VirtualWorld != last.VirtualWorld || observer.Interior != last.Interior ||
            Vector3.DistanceSquared(observer.Position, last.Position) > tolerance ||
            Vector3.DistanceSquared(observer.ViewPosition, last.ViewPosition) > tolerance ||
            Vector3.DistanceSquared(observer.LookAhead, last.LookAhead) > tolerance ||
            GetMaxStreamed(player) != settled.Limit)
        {
            return false;
        }

        var point = GetQueryPoint(last);
        var first = new Vector2(point.X, point.Y);
        var second = first + new Vector2(last.LookAhead.X, last.LookAhead.Y);
        return !Index.HasChangedSince(settled.Version, first) && !Index.HasChangedSince(settled.Version, second);
    }

    private void Select(Player player, in StreamObserver observer, Dictionary<TItem, THandle> streamed, Buffers buffers)
    {
        var point = GetQueryPoint(observer);
        var first = new Vector2(point.X, point.Y);
        var second = first + new Vector2(observer.LookAhead.X, observer.LookAhead.Y);

        var candidates = buffers.Candidates;
        var remaining = GetMaxStreamed(player);

        // From high to low priority, so lower priorities only get what is left.
        var trees = Index.Trees;
        for (var i = 0; i < trees.Count && remaining > 0; i++)
        {
            var visitor = new Collector(this, player, observer, streamed, buffers, remaining);
            trees[i].VisitNearest(first, second, StreamOutMargin, buffers.Nodes, ref visitor);

            StreamCandidate<TItem>.KeepBest(buffers.Tier, remaining);
            remaining -= buffers.Tier.Count;
            candidates.AddRange(buffers.Tier);

            buffers.Tier.Clear();
            buffers.Farthest.Clear();
        }

        foreach (var candidate in candidates)
        {
            buffers.Selected.Add(candidate.Item);
        }

        if (_pinned.TryGetValue(player, out var pinned) && streamed.ContainsKey(pinned) &&
            pinned.IsAvailableTo(player, observer))
        {
            buffers.Selected.Add(pinned);
            buffers.HasFilter |= pinned.Filter is not null;
        }
    }

    private void StreamOutLeaving(Player player, Dictionary<TItem, THandle> streamed, Buffers buffers)
    {
        foreach (var item in streamed.Keys)
        {
            if (!buffers.Selected.Contains(item))
            {
                buffers.Leaving.Add(item);
            }
        }

        foreach (var item in buffers.Leaving)
        {
            Remove(player, streamed, item);
        }
    }

    private void StreamInPending(Player player, Dictionary<TItem, THandle> streamed, Buffers buffers)
    {
        var pending = buffers.Candidates;
        pending.RemoveAll(x => streamed.ContainsKey(x.Item));
        pending.Sort(StreamCandidate<TItem>.Order);

        var created = 0;
        foreach (var (item, _) in pending)
        {
            if (created >= MaxStreamInsPerUpdate || GetFreeSlots(player) <= 0)
            {
                break;
            }

            // An earlier event handler may have destroyed the item or removed the player.
            if (streamed.ContainsKey(item) || !Index.Contains(item) || !IsTracked(player, streamed))
            {
                continue;
            }

            var handle = StreamIn(player, item);
            if (handle is not null)
            {
                created++;
                streamed[item] = handle;
                OnStreamedIn(player, item);
            }
        }
    }

    private static bool AllStreamedIn(Dictionary<TItem, THandle> streamed, List<StreamCandidate<TItem>> candidates)
    {
        foreach (var candidate in candidates)
        {
            if (!streamed.ContainsKey(candidate.Item))
            {
                return false;
            }
        }

        return true;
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

    private struct Collector(PlayerStreamLayer<TItem, THandle> layer, Player player, StreamObserver observer,
        Dictionary<TItem, THandle> streamed, Buffers buffers, int count) : INearestVisitor<TItem>
    {
        // Nothing beyond this can be better than what has been found. An item which is streamed in counts as closer.
        public readonly float Limit => buffers.Farthest.Count > 0
            ? buffers.Farthest.Peek() + layer.StreamOutMargin
            : float.PositiveInfinity;

        public readonly void Visit(TItem item)
        {
            buffers.HasFilter |= item.Filter is not null;

            var isStreamedIn = streamed.ContainsKey(item);
            if (!item.IsAvailableTo(player, observer) || !layer.TryGetDistance(item, observer, isStreamedIn, out var distance))
            {
                return;
            }

            // Favor what is streamed in, so two items at the limit do not take turns.
            if (isStreamedIn)
            {
                distance = Math.Max(0, distance - layer.StreamOutMargin);
            }

            buffers.Tier.Add(new StreamCandidate<TItem>(item, distance));

            // The distances are only kept from the moment the limit is reached, as most searches stay below it.
            if (buffers.Tier.Count < count)
            {
                return;
            }

            if (buffers.Farthest.Count == 0)
            {
                foreach (var candidate in buffers.Tier)
                {
                    buffers.Farthest.Enqueue(candidate.Distance, -candidate.Distance);
                }
            }
            else
            {
                buffers.Farthest.EnqueueDequeue(distance, -distance);
            }
        }
    }

    private readonly record struct Settled(StreamObserver Observer, long Version, int Limit, int Skipped);

    private sealed class Buffers
    {
        public PriorityQueue<object, float> Nodes { get; } = new();

        // The candidates of one priority, and the distances of the best of them, farthest first.
        public List<StreamCandidate<TItem>> Tier { get; } = [];
        public PriorityQueue<float, float> Farthest { get; } = new();

        public List<StreamCandidate<TItem>> Candidates { get; } = [];
        public HashSet<TItem> Selected { get; } = [];
        public List<TItem> Leaving { get; } = [];
        public bool HasFilter { get; set; }

        public void Clear()
        {
            Nodes.Clear();
            Tier.Clear();
            Farthest.Clear();
            Candidates.Clear();
            Selected.Clear();
            Leaving.Clear();
            HasFilter = false;
        }
    }
}
