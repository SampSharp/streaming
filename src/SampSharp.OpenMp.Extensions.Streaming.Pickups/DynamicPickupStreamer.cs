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
    private readonly Dictionary<DynamicPickup, Viewers> _viewers = [];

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

        foreach (var (item, pickup) in StreamedItems.ToArray())
        {
            // An event handler for an earlier pickup may have destroyed this one.
            if (_viewers.TryGetValue(item, out var viewers))
            {
                UpdateViewers(item, pickup, viewers);
            }
        }
    }

    public override void RemovePlayer(Player player)
    {
        base.RemovePlayer(player);

        foreach (var viewers in _viewers.Values)
        {
            viewers.Seeing.Remove(player);
        }
    }

    public override void ForgetPlayer(Player player)
    {
        base.ForgetPlayer(player);

        foreach (var viewers in _viewers.Values)
        {
            viewers.Hidden.Remove(player);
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
        var viewers = new Viewers();
        _viewers[item] = viewers;

        // Hide it right away, before open.mp shows it to players which may not see it.
        foreach (var (player, observer) in Observers)
        {
            if (!IsAvailable(item, player, observer))
            {
                pickup.SetHiddenForPlayer(player, true);
                viewers.Hidden.Add(player);
            }
        }

        return pickup;
    }

    protected override void StreamOut(DynamicPickup item, Pickup handle)
    {
        _viewers.Remove(item);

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

    private void UpdateViewers(DynamicPickup item, Pickup pickup, Viewers viewers)
    {
        foreach (var (player, observer) in Observers.ToArray())
        {
            var available = IsAvailable(item, player, observer);
            if (available ? viewers.Hidden.Remove(player) : viewers.Hidden.Add(player))
            {
                pickup.SetHiddenForPlayer(player, !available);
            }

            var wasSeeing = viewers.Seeing.Contains(player);
            var sees = available &&
                       observer.DistanceTo(item.Position) <= item.StreamDistance + (wasSeeing ? StreamOutMargin : 0);

            if (sees == wasSeeing)
            {
                continue;
            }

            if (sees)
            {
                viewers.Seeing.Add(player);
                RaiseStreamIn(item, player);
            }
            else
            {
                viewers.Seeing.Remove(player);
                RaiseStreamOut(item, player);
            }
        }
    }

    private sealed class Viewers
    {
        public HashSet<Player> Hidden { get; } = [];
        public HashSet<Player> Seeing { get; } = [];
    }
}
