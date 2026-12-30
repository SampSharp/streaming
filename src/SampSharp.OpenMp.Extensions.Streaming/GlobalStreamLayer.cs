using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// The base type of layers which stream items which exist once for all players. An item is streamed in while it is in
/// range of at least one player. What is in range of each player is collected in the turn of that player, so the work
/// is spread like that of the other layers. When more items are in range than the limit allows, the ones with the highest priority
/// which are nearest to any player are chosen.
/// </summary>
/// <typeparam name="TItem">The type of the streamed items.</typeparam>
/// <typeparam name="THandle">The type which represents an item which is streamed in.</typeparam>
public abstract class GlobalStreamLayer<TItem, THandle> : IStreamLayer
    where TItem : StreamedComponent
    where THandle : class
{
    // How far a player may move without being looked at again while nothing else changes.
    private const float IdleTolerance = 0.5f;

    private readonly Dictionary<Player, StreamObserver> _observers = [];
    private readonly Dictionary<Player, Nearby> _nearby = [];
    private readonly int _maxSkippedUpdates;
    private readonly Dictionary<TItem, THandle> _streamed = [];
    private readonly IEventDispatcher _eventDispatcher;
    private readonly int _maxStreamInsPerUpdate;
    private bool _isNearUrgent;

    // Reused between updates.
    private readonly Dictionary<TItem, float> _best = [];
    private readonly List<TItem> _query = [];
    private readonly List<StreamCandidate<TItem>> _candidates = [];
    private readonly HashSet<TItem> _selected = [];
    private readonly List<TItem> _leaving = [];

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
        _maxStreamInsPerUpdate = Math.Max(1, options.MaxStreamInsPerUpdate);
        _maxSkippedUpdates = options.MaxSkippedUpdates;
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

    /// <summary>
    /// Gets the maximum number of items which are created in one update.
    /// </summary>
    protected virtual int MaxStreamInsPerUpdate => _maxStreamInsPerUpdate;

    /// <summary>
    /// Gets the number of items which can still be created, such as the free room in a pool of the server. Nothing is
    /// streamed in while it is zero.
    /// </summary>
    protected virtual int FreeSlots => int.MaxValue;

    /// <summary>
    /// Gets the players which are being streamed to, with their last snapshot.
    /// </summary>
    protected DictionaryView<Player, StreamObserver> Observers => new(_observers);

    /// <summary>
    /// Gets the items which are streamed in.
    /// </summary>
    protected DictionaryView<TItem, THandle> StreamedItems => new(_streamed);

    /// <inheritdoc />
    public void UpdatePlayer(Player player, in StreamObserver observer)
    {
        ArgumentNullException.ThrowIfNull(player);
        _observers[player] = observer;

        if (!_nearby.TryGetValue(player, out var nearby))
        {
            _nearby[player] = nearby = new Nearby();
        }

        Collect(player, observer, nearby);
    }

    /// <inheritdoc />
    public void RefreshPlayer(Player player, in StreamObserver observer)
    {
        ArgumentNullException.ThrowIfNull(player);

        if (_nearby.TryGetValue(player, out var nearby) && nearby.Skipped < _maxSkippedUpdates && !nearby.HasFilter &&
            observer.IsCloseTo(nearby.Observer, IdleTolerance) && !HasChanged(nearby))
        {
            nearby.Skipped++;
            return;
        }

        UpdatePlayer(player, observer);
    }

    /// <inheritdoc />
    public bool StartImmediateUpdates()
    {
        _isNearUrgent = false;
        return Index.TakeUrgent();
    }

    /// <inheritdoc />
    public void UpdateImmediately(Player player, in StreamObserver observer)
    {
        ArgumentNullException.ThrowIfNull(player);

        var first = new Vector2(observer.ViewPosition.X, observer.ViewPosition.Y);
        var second = first + new Vector2(observer.LookAhead.X, observer.LookAhead.Y);

        if (Index.IsNearUrgent(first) || Index.IsNearUrgent(second))
        {
            UpdatePlayer(player, observer);
            _isNearUrgent = true;
        }
    }

    /// <inheritdoc />
    public void FinishImmediateUpdates()
    {
        if (_isNearUrgent)
        {
            Update();
        }
    }

    /// <inheritdoc />
    public virtual void RemovePlayer(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        _observers.Remove(player);
        _nearby.Remove(player);
    }

    /// <inheritdoc />
    public virtual void ForgetPlayer(Player player)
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
        Index.FollowAttachments();
        _best.Clear();

        foreach (var (player, nearby) in _nearby)
        {
            // Something changed here since the turn of this player.
            if (HasChanged(nearby))
            {
                Collect(player, nearby.Observer, nearby);
            }

            foreach (var (item, itemDistance) in nearby.Items)
            {
                var distance = itemDistance;
                var isStreamedIn = _streamed.ContainsKey(item);
                if (item.Index is null || distance > item.StreamDistance + (isStreamedIn ? StreamOutMargin : 0))
                {
                    continue;
                }

                if (isStreamedIn)
                {
                    distance = Math.Max(0, distance - StreamOutMargin);
                }

                if (!_best.TryGetValue(item, out var current) || distance < current)
                {
                    _best[item] = distance;
                }
            }
        }

        _candidates.Clear();
        foreach (var (item, distance) in _best)
        {
            _candidates.Add(new StreamCandidate<TItem>(item, distance));
        }

        var max = Math.Max(0, MaxStreamed);
        StreamCandidate<TItem>.KeepBest(_candidates, max);

        _selected.Clear();
        foreach (var candidate in _candidates)
        {
            _selected.Add(candidate.Item);
        }

        _leaving.Clear();
        foreach (var item in _streamed.Keys)
        {
            if (!_selected.Contains(item))
            {
                _leaving.Add(item);
            }
        }

        foreach (var item in _leaving)
        {
            if (_streamed.Remove(item, out var handle))
            {
                StreamOut(item, handle);
            }
        }

        StreamCandidate<TItem>.RemoveStreamed(_candidates, _streamed);
        _candidates.Sort(StreamCandidate<TItem>.Order);

        var created = 0;
        foreach (var (item, _) in _candidates)
        {
            if (created >= MaxStreamInsPerUpdate || FreeSlots <= 0)
            {
                break;
            }

            if (_streamed.ContainsKey(item) || !Index.Contains(item))
            {
                continue;
            }

            var handle = StreamIn(item);
            if (handle is not null)
            {
                created++;
                _streamed[item] = handle;
                OnStreamedIn(item);
            }
        }
    }

    /// <summary>
    /// Gets the items which were in range of a player, or within the stream out margin of it, when the player was last
    /// looked at, each with its distance. Destroyed items may still be in it.
    /// </summary>
    protected IReadOnlyList<(TItem Item, float Distance)> GetNearby(Player player)
    {
        return _nearby.TryGetValue(player, out var nearby) ? nearby.Items : [];
    }

    /// <summary>
    /// Determines whether a player may see an item, apart from the distance.
    /// </summary>
    protected bool IsAvailable(TItem item, Player player, in StreamObserver observer)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.IsAvailableTo(player, observer);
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

    private void Collect(Player player, in StreamObserver observer, Nearby nearby)
    {
        nearby.Observer = observer;
        nearby.Version = Index.Version;
        nearby.Skipped = 0;
        nearby.HasFilter = false;
        nearby.Items.Clear();

        _query.Clear();
        Index.Query(observer.ViewPosition, StreamOutMargin + observer.LookAhead.Length(), _query);

        foreach (var item in _query)
        {
            nearby.HasFilter |= item.HasPolledFilter;

            var distance = observer.DistanceTo(item.Position);
            if (distance <= item.StreamDistance + StreamOutMargin && item.IsAvailableTo(player, observer))
            {
                nearby.Items.Add((item, distance));
            }
        }
    }

    private bool HasChanged(Nearby nearby)
    {
        var view = nearby.Observer.ViewPosition;
        var first = new Vector2(view.X, view.Y);
        var second = first + new Vector2(nearby.Observer.LookAhead.X, nearby.Observer.LookAhead.Y);
        return Index.HasChangedSince(nearby.Version, first) || Index.HasChangedSince(nearby.Version, second);
    }

    private void OnItemRemoved(TItem item)
    {
        if (_streamed.Remove(item, out var handle))
        {
            StreamOut(item, handle);
        }
    }

    private sealed class Nearby
    {
        public StreamObserver Observer { get; set; }
        public long Version { get; set; }
        public int Skipped { get; set; }
        public bool HasFilter { get; set; }
        public List<(TItem Item, float Distance)> Items { get; } = [];
    }
}
