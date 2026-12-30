using System.Numerics;
using Microsoft.Extensions.Options;
using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicActorStreamer : GlobalStreamLayer<DynamicActor, Actor>, IDynamicActorService
{
    private readonly IActorCapacity _capacity;
    private readonly IEntityManager _entityManager;
    private readonly IEventDispatcher _eventDispatcher;
    private readonly IActorNetwork _network;
    private readonly DynamicActorOptions _options;
    private readonly IWorldService _worldService;

    // The players which each actor is streamed in for. open.mp reports nothing when an actor is destroyed.
    private readonly Dictionary<DynamicActor, HashSet<Player>> _viewers = [];

    // The players at which each actor was not shown, although open.mp has it streamed in for them.
    private readonly Dictionary<DynamicActor, HashSet<Player>> _hidden = [];

    private readonly Dictionary<int, DynamicActor> _actorIds = [];

    // Reused between updates.
    private readonly List<(DynamicActor Item, Actor Actor, Player Player)> _outdated = [];

    public DynamicActorStreamer(IEntityManager entityManager, IWorldService worldService, IEventDispatcher eventDispatcher,
        IOptions<StreamingOptions> streamingOptions, IOptions<DynamicActorOptions> options, IActorCapacity capacity,
        IActorNetwork network) : base(streamingOptions.Value, eventDispatcher)
    {
        _entityManager = entityManager;
        _worldService = worldService;
        _eventDispatcher = eventDispatcher;
        _options = options.Value;
        _capacity = capacity;
        _network = network;
    }

    protected override int MaxStreamed => _options.MaxStreamed;

    protected override int FreeSlots => _capacity.FreeSlots;

    public DynamicActor CreateActor(int skin, Vector3 position, float angle, float? streamDistance = null, int virtualWorld = 0,
        int interior = -1, EntityId parent = default)
    {
        var component = new DynamicActor(skin, position, angle, streamDistance ?? _options.DefaultStreamDistance)
        {
            VirtualWorld = virtualWorld,
            Interior = interior
        };

        _entityManager.AddComponent(EntityId.NewEntityId(), parent, component);
        Index.Add(component);
        return component;
    }

    public Actor? GetActor(DynamicActor dynamicActor)
    {
        return GetHandle(dynamicActor);
    }

    public DynamicActor? GetDynamicActor(Actor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return FindItem(x => ReferenceEquals(x, actor));
    }

    // Called when open.mp is about to show an actor to a player.
    public bool AllowShow(int actorId, Player player)
    {
        if (!_actorIds.TryGetValue(actorId, out var item))
        {
            return true;
        }

        if (IsAvailable(item, player, StreamObserver.FromPlayer(player)))
        {
            if (_hidden.TryGetValue(item, out var others))
            {
                others.Remove(player);
            }

            return true;
        }

        if (!_hidden.TryGetValue(item, out var hidden))
        {
            _hidden[item] = hidden = [];
        }

        hidden.Add(player);
        return false;
    }

    public override void Update()
    {
        base.Update();
        UpdateVisibility();
    }

    public override void ForgetPlayer(Player player)
    {
        base.ForgetPlayer(player);

        foreach (var hidden in _hidden.Values)
        {
            hidden.Remove(player);
        }
    }

    public void OnNativeStreamIn(Actor actor, Player player)
    {
        if (FindItem(x => ReferenceEquals(x, actor)) is { } item && !IsHidden(item, player))
        {
            if (!_viewers.TryGetValue(item, out var viewers))
            {
                _viewers[item] = viewers = [];
            }

            viewers.Add(player);
            RaiseStreamIn(item, player);
        }
    }

    public void OnNativeStreamOut(Actor actor, Player player)
    {
        if (FindItem(x => ReferenceEquals(x, actor)) is not { } item)
        {
            return;
        }

        if (_hidden.TryGetValue(item, out var hidden))
        {
            hidden.Remove(player);
        }

        if (_viewers.TryGetValue(item, out var viewers) && viewers.Remove(player))
        {
            RaiseStreamOut(item, player);
        }
    }

    public override void RemovePlayer(Player player)
    {
        base.RemovePlayer(player);

        foreach (var viewers in _viewers.Values)
        {
            viewers.Remove(player);
        }
    }

    public void OnDamage(Player player, Actor actor, float amount, uint weapon, BodyPart part)
    {
        // open.mp accepts damage from any player for which it has the actor streamed in.
        if (FindItem(x => ReferenceEquals(x, actor)) is { } item && !IsHidden(item, player))
        {
            _eventDispatcher.Invoke("OnPlayerGiveDamageDynamicActor", player.Entity, item.Entity, amount, weapon, part);
        }
    }

    protected override Actor StreamIn(DynamicActor item)
    {
        var actor = _worldService.CreateActor(item.Skin, item.Position, item.Angle);
        _actorIds[actor.Id] = item;
        actor.VirtualWorld = item.VirtualWorld;
        Apply(actor, item);
        ApplyAnimation(actor, item);
        return actor;
    }

    protected override void StreamOut(DynamicActor item, Actor handle)
    {
        _hidden.Remove(item);
        foreach (var (id, _) in _actorIds.Where(x => ReferenceEquals(x.Value, item)).ToArray())
        {
            _actorIds.Remove(id);
        }

        if (_viewers.Remove(item, out var viewers))
        {
            foreach (var player in viewers)
            {
                RaiseStreamOut(item, player);
            }
        }

        if (handle.IsComponentAlive)
        {
            handle.Destroy();
        }
    }

    private bool IsHidden(DynamicActor item, Player player)
    {
        return _hidden.TryGetValue(item, out var hidden) && hidden.Contains(player);
    }

    // Has open.mp stream in an actor again for the players for which its visibility changed.
    private void UpdateVisibility()
    {
        foreach (var (item, actor) in StreamedItems)
        {
            var restricted = !item.IsVisibleToEveryone || item.Interior != -1 || item.Filter is not null;
            if (!restricted && !(_hidden.TryGetValue(item, out var hidden) && hidden.Count > 0))
            {
                continue;
            }

            foreach (var (player, observer) in Observers)
            {
                if (actor.IsStreamedIn(player) && IsAvailable(item, player, observer) == IsHidden(item, player))
                {
                    _outdated.Add((item, actor, player));
                }
            }
        }

        // Handled afterwards, as event handlers can change or destroy items.
        foreach (var (item, actor, player) in _outdated)
        {
            if (!actor.IsComponentAlive)
            {
                continue;
            }

            _network.StreamOutFor(actor, player);

            if (_hidden.TryGetValue(item, out var hidden))
            {
                hidden.Remove(player);
            }

            if (_viewers.TryGetValue(item, out var viewers) && viewers.Remove(player))
            {
                RaiseStreamOut(item, player);
            }
        }

        _outdated.Clear();
    }

    protected override void OnItemChanged(DynamicActor item, StreamedProperty property)
    {
        if (GetHandle(item) is not { } actor)
        {
            return;
        }

        switch (property)
        {
            case StreamedProperty.Position:
                actor.Position = item.Position;
                break;
            case StreamedProperty.VirtualWorld:
                actor.VirtualWorld = item.VirtualWorld;
                break;
            case StreamedProperty.Rotation:
                actor.Angle = item.Angle;
                break;
            case StreamedProperty.Appearance:
                Apply(actor, item);
                break;
            case StreamedProperty.Movement:
                actor.ClearAnimations();
                ApplyAnimation(actor, item);
                break;
        }
    }

    private static void Apply(Actor actor, DynamicActor item)
    {
        if (actor.Skin != item.Skin)
        {
            actor.Skin = item.Skin;
        }

        actor.Health = item.Health;
        actor.IsInvulnerable = item.IsInvulnerable;
    }

    private static void ApplyAnimation(Actor actor, DynamicActor item)
    {
        if (item.Animation is { } a)
        {
            actor.ApplyAnimation(a.Library, a.Name, a.Delta, a.Loop, a.LockX, a.LockY, a.Freeze, a.Time);
        }
    }
}
