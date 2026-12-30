using System.Numerics;
using Microsoft.Extensions.Options;
using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicActorStreamer : GlobalStreamLayer<DynamicActor, Actor>, IDynamicActorService
{
    private readonly IActorCapacity _capacity;
    private readonly IEntityManager _entityManager;
    private readonly IEventDispatcher _eventDispatcher;
    private readonly DynamicActorOptions _options;
    private readonly IWorldService _worldService;

    // The players which each actor is streamed in for. open.mp reports nothing when an actor is destroyed.
    private readonly Dictionary<DynamicActor, HashSet<Player>> _viewers = [];

    public DynamicActorStreamer(IEntityManager entityManager, IWorldService worldService, IEventDispatcher eventDispatcher,
        IOptions<StreamingOptions> streamingOptions, IOptions<DynamicActorOptions> options, IActorCapacity capacity) : base(streamingOptions.Value, eventDispatcher)
    {
        _entityManager = entityManager;
        _worldService = worldService;
        _eventDispatcher = eventDispatcher;
        _options = options.Value;
        _capacity = capacity;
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

    public void OnNativeStreamIn(Actor actor, Player player)
    {
        if (FindItem(x => ReferenceEquals(x, actor)) is { } item)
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
        if (FindItem(x => ReferenceEquals(x, actor)) is { } item && _viewers.TryGetValue(item, out var viewers) &&
            viewers.Remove(player))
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
        if (FindItem(x => ReferenceEquals(x, actor)) is { } item)
        {
            _eventDispatcher.Invoke("OnPlayerGiveDamageDynamicActor", player.Entity, item.Entity, amount, weapon, part);
        }
    }

    protected override Actor StreamIn(DynamicActor item)
    {
        var actor = _worldService.CreateActor(item.Skin, item.Position, item.Angle);
        actor.VirtualWorld = item.VirtualWorld;
        Apply(actor, item);
        ApplyAnimation(actor, item);
        return actor;
    }

    protected override void StreamOut(DynamicActor item, Actor handle)
    {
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
