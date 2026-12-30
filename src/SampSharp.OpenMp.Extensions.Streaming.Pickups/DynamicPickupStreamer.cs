using System.Numerics;
using Microsoft.Extensions.Options;

namespace SampSharp.Entities.SAMP.Streaming;

// A pickup exists once for all players; players which may not see it have it hidden.
internal sealed class DynamicPickupStreamer : GlobalStreamLayer<DynamicPickup, Pickup>, IDynamicPickupService
{
    private readonly IPickupCapacity _capacity;
    private readonly IEntityManager _entityManager;
    private readonly IEventDispatcher _eventDispatcher;
    private readonly DynamicPickupOptions _options;
    private readonly IWorldService _worldService;
    // The players from which each pickup is hidden.
    private readonly Dictionary<DynamicPickup, HashSet<Player>> _hidden = [];

    // The pickups which each player is near, as reported by the stream events.
    private readonly Dictionary<Player, HashSet<DynamicPickup>> _seeing = [];

    // Reused between updates.
    private readonly List<(Player Player, StreamObserver Observer)> _players = [];
    private readonly List<DynamicPickup> _nearby = [];
    private readonly HashSet<DynamicPickup> _current = [];
    private readonly List<(Player Player, DynamicPickup Item, bool In)> _events = [];

    public DynamicPickupStreamer(IEntityManager entityManager, IWorldService worldService, IEventDispatcher eventDispatcher,
        IOptions<StreamingOptions> streamingOptions, IOptions<DynamicPickupOptions> options, IPickupCapacity capacity)
        : base(streamingOptions.Value, eventDispatcher)
    {
        _entityManager = entityManager;
        _worldService = worldService;
        _eventDispatcher = eventDispatcher;
        _options = options.Value;
        _capacity = capacity;
    }

    protected override int MaxStreamed => _options.MaxStreamed;

    protected override int FreeSlots => _capacity.FreeSlots;

    public DynamicPickup CreatePickup(int model, PickupType type, Vector3 position, float? streamDistance = null,
        int virtualWorld = -1, int interior = -1, EntityId parent = default)
    {
        var component = new DynamicPickup(model, type, position, streamDistance ?? _options.DefaultStreamDistance)
        {
            VirtualWorld = virtualWorld,
            Interior = interior
        };

        _entityManager.AddComponent(EntityId.NewEntityId(), parent, component);
        Index.Add(component);
        return component;
    }

    public Pickup? GetPickup(DynamicPickup dynamicPickup)
    {
        return GetHandle(dynamicPickup);
    }

    public override void Update()
    {
        base.Update();

        // Event handlers can change the observers, so work with a copy.
        _players.Clear();
        foreach (var (player, observer) in Observers)
        {
            _players.Add((player, observer));
        }

        UpdateHidden();
        UpdateSeeing();

        // Raised afterwards, as handlers can change or destroy items.
        foreach (var (player, item, streamIn) in _events)
        {
            if (streamIn)
            {
                RaiseStreamIn(item, player);
            }
            else
            {
                RaiseStreamOut(item, player);
            }
        }

        _events.Clear();
    }

    public override void RemovePlayer(Player player)
    {
        base.RemovePlayer(player);
        _seeing.Remove(player);
    }

    public override void ForgetPlayer(Player player)
    {
        base.ForgetPlayer(player);

        foreach (var hidden in _hidden.Values)
        {
            hidden.Remove(player);
        }
    }

    public void OnPickUp(Player player, Pickup pickup)
    {
        if (FindItem(x => ReferenceEquals(x, pickup)) is { } item)
        {
            _eventDispatcher.Invoke("OnPlayerPickUpDynamicPickup", player.Entity, item.Entity);
        }
    }

    protected override Pickup StreamIn(DynamicPickup item)
    {
        var pickup = _worldService.CreatePickup(item.Model, item.SpawnType, item.Position, item.VirtualWorld);
        var hidden = new HashSet<Player>();
        _hidden[item] = hidden;

        // Hide it right away, before open.mp shows it to players which may not see it.
        foreach (var (player, observer) in Observers)
        {
            if (!IsAvailable(item, player, observer))
            {
                pickup.SetHiddenForPlayer(player, true);
                hidden.Add(player);
            }
        }

        return pickup;
    }

    protected override void StreamOut(DynamicPickup item, Pickup handle)
    {
        _hidden.Remove(item);

        if (handle.IsComponentAlive)
        {
            handle.Destroy();
        }
    }

    protected override void OnItemChanged(DynamicPickup item, StreamedProperty property)
    {
        if (GetHandle(item) is not { } pickup)
        {
            return;
        }

        switch (property)
        {
            case StreamedProperty.Position:
                pickup.Position = item.Position;
                break;
            case StreamedProperty.VirtualWorld:
                pickup.VirtualWorld = item.VirtualWorld;
                break;
            case StreamedProperty.Model:
                pickup.SetModel(item.Model);
                break;
            case StreamedProperty.Appearance:
                pickup.SetType(item.SpawnType);
                break;
        }
    }

    // Only a pickup which is restricted can be hidden from a player; the server handles the virtual world.
    private void UpdateHidden()
    {
        foreach (var (item, pickup) in StreamedItems)
        {
            var hidden = _hidden[item];
            var restricted = !item.IsVisibleToEveryone || item.Interior != -1 || item.Filter is not null;

            if (!restricted)
            {
                if (hidden.Count > 0)
                {
                    foreach (var player in hidden)
                    {
                        pickup.SetHiddenForPlayer(player, false);
                    }

                    hidden.Clear();
                }

                continue;
            }

            foreach (var (player, observer) in _players)
            {
                var available = IsAvailable(item, player, observer);
                if (available ? hidden.Remove(player) : hidden.Add(player))
                {
                    pickup.SetHiddenForPlayer(player, !available);
                }
            }
        }
    }

    // Only the pickups near each player are looked at.
    private void UpdateSeeing()
    {
        foreach (var (player, observer) in _players)
        {
            if (!_seeing.TryGetValue(player, out var seeing))
            {
                _seeing[player] = seeing = [];
            }

            _nearby.Clear();
            Index.Query(observer.ViewPosition, StreamOutMargin + observer.LookAhead.Length(), _nearby);

            _current.Clear();
            foreach (var item in _nearby)
            {
                var margin = seeing.Contains(item) ? StreamOutMargin : 0;
                if (GetHandle(item) is not null && observer.DistanceTo(item.Position) <= item.StreamDistance + margin &&
                    IsAvailable(item, player, observer))
                {
                    _current.Add(item);

                    if (!seeing.Contains(item))
                    {
                        _events.Add((player, item, true));
                    }
                }
            }

            foreach (var item in seeing)
            {
                if (!_current.Contains(item))
                {
                    _events.Add((player, item, false));
                }
            }

            seeing.Clear();
            seeing.UnionWith(_current);
        }
    }
}
