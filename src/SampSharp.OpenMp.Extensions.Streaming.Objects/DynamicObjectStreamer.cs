using System.Numerics;
using Microsoft.Extensions.Options;

namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicObjectStreamer : PlayerStreamLayer<DynamicObject, PlayerObject>, IDynamicObjectService
{
    private readonly IEntityManager _entityManager;
    private readonly IEventDispatcher _eventDispatcher;
    private readonly DynamicObjectOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly IWorldService _worldService;
    private readonly HashSet<DynamicObject> _moving = [];

    public DynamicObjectStreamer(IEntityManager entityManager, IWorldService worldService, IEventDispatcher eventDispatcher,
        TimeProvider timeProvider, IOptions<StreamingOptions> streamingOptions, IOptions<DynamicObjectOptions> options)
        : base(streamingOptions.Value)
    {
        _entityManager = entityManager;
        _worldService = worldService;
        _eventDispatcher = eventDispatcher;
        _timeProvider = timeProvider;
        _options = options.Value;
    }

    protected override int MaxStreamed => _options.MaxStreamedPerPlayer;

    public DynamicObject CreateObject(int modelId, Vector3 position, Vector3 rotation, float? streamDistance = null,
        int virtualWorld = -1, int interior = -1, float drawDistance = 0, EntityId parent = default)
    {
        var component = new DynamicObject(_timeProvider, modelId, position, rotation,
            streamDistance ?? _options.DefaultStreamDistance, drawDistance)
        {
            VirtualWorld = virtualWorld,
            Interior = interior
        };

        _entityManager.AddComponent(EntityId.NewEntityId(), parent, component);
        Index.Add(component);
        return component;
    }

    public IReadOnlyCollection<DynamicObject> GetStreamedObjects(Player player)
    {
        return GetStreamed(player);
    }

    public PlayerObject? GetPlayerObject(Player player, DynamicObject dynamicObject)
    {
        return GetHandle(player, dynamicObject);
    }

    public override void Update()
    {
        foreach (var item in _moving.ToArray())
        {
            // An event handler for an earlier object may have destroyed or stopped this one.
            if (!item.IsMoving || !Index.Contains(item))
            {
                _moving.Remove(item);
            }
            else if (item.AdvanceMovement())
            {
                _moving.Remove(item);
                _eventDispatcher.Invoke("OnDynamicObjectMoved", item.Entity);
            }
        }
    }

    protected override PlayerObject StreamIn(Player player, DynamicObject item)
    {
        var target = _worldService.CreatePlayerObject(player, item.ModelId, item.Position, item.Rotation, item.DrawDistance,
            player.Entity);

        Apply(target, item);

        if (item.IsMoving && !item.HasArrived)
        {
            target.Move(item.MoveTarget, item.MoveSpeed, item.MoveTargetRotation);
        }

        return target;
    }

    protected override void StreamOut(Player player, DynamicObject item, PlayerObject handle)
    {
        // The player object may already be destroyed with the entity of the player.
        if (handle.IsComponentAlive)
        {
            handle.Destroy();
        }
    }

    protected override void OnStreamedIn(Player player, DynamicObject item)
    {
        _eventDispatcher.Invoke("OnDynamicObjectStreamIn", item.Entity, player.Entity);
    }

    protected override void OnStreamedOut(Player player, DynamicObject item)
    {
        _eventDispatcher.Invoke("OnDynamicObjectStreamOut", item.Entity, player.Entity);
    }

    protected override void OnItemRemoved(DynamicObject item)
    {
        _moving.Remove(item);
        base.OnItemRemoved(item);
    }

    protected override void OnItemChanged(DynamicObject item, StreamedProperty property)
    {
        if (property == StreamedProperty.Movement)
        {
            _moving.Add(item);
        }

        foreach (var (player, handle) in GetViewers(item).ToArray())
        {
            switch (property)
            {
                case StreamedProperty.Position:
                    handle.Position = item.Position;
                    break;
                case StreamedProperty.Appearance:
                    Apply(handle, item);
                    break;
                case StreamedProperty.Movement:
                    handle.Move(item.MoveTarget, item.MoveSpeed, item.MoveTargetRotation);
                    break;
                case StreamedProperty.Rotation:
                    // Creating the object again is the only way to set a rotation exactly as given.
                    Recreate(player, item);
                    break;
            }
        }
    }

    private static void Apply(PlayerObject target, DynamicObject item)
    {
        if (!item.HasCameraCollision)
        {
            target.DisableCameraCollisions();
        }

        foreach (var (index, material) in item.Materials)
        {
            material.Apply(target, index);
        }
    }
}
