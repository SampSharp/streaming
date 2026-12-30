using System.Numerics;
using Microsoft.Extensions.Options;

namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicObjectStreamer : PlayerStreamLayer<DynamicObject, PlayerObject>, IDynamicObjectService
{
    private readonly IObjectCapacity _capacity;
    private readonly IEntityManager _entityManager;
    private readonly IEventDispatcher _eventDispatcher;
    private readonly DynamicObjectOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly IWorldService _worldService;
    private readonly HashSet<DynamicObject> _moving = [];

    // Reused between updates; null while it is in use.
    private List<DynamicObject>? _advancing = [];

    // Objects which are attached to other objects, and to which player object each of their instances is attached.
    private readonly HashSet<DynamicObject> _children = [];
    private readonly Dictionary<PlayerObject, PlayerObject> _parents = [];

    public DynamicObjectStreamer(IEntityManager entityManager, IWorldService worldService, IEventDispatcher eventDispatcher,
        TimeProvider timeProvider, IOptions<StreamingOptions> streamingOptions, IOptions<DynamicObjectOptions> options, IObjectCapacity capacity)
        : base(streamingOptions.Value, eventDispatcher)
    {
        _entityManager = entityManager;
        _worldService = worldService;
        _eventDispatcher = eventDispatcher;
        _timeProvider = timeProvider;
        _options = options.Value;
        _capacity = capacity;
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

    public DynamicObject? GetDynamicObject(Player player, PlayerObject playerObject)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(playerObject);
        return FindItem(player, x => ReferenceEquals(x, playerObject));
    }

    public bool Edit(Player player, DynamicObject dynamicObject)
    {
        if (Pin(player, dynamicObject) is not { } playerObject)
        {
            return false;
        }

        player.Edit(playerObject);
        return true;
    }

    public void CancelEdit(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        player.CancelEdit();
        EndEdit(player);
    }

    public bool AttachCamera(Player player, DynamicObject dynamicObject)
    {
        if (Pin(player, dynamicObject) is not { } playerObject)
        {
            return false;
        }

        player.AttachCameraToObject(playerObject);
        return true;
    }

    public void DetachCamera(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        player.PutCameraBehindPlayer();
        Unpin(player);
    }

    internal void EndEdit(Player player)
    {
        Unpin(player);
    }

    protected override int GetFreeSlots(Player player)
    {
        return _capacity.GetFreeSlots(player);
    }

    public override void Update()
    {
        base.Update();
        AttachChildren();

        if (_moving.Count == 0)
        {
            return;
        }

        var advancing = _advancing ?? [];
        _advancing = null;
        advancing.AddRange(_moving);

        foreach (var item in advancing)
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

        advancing.Clear();
        _advancing = advancing;
    }

    protected override PlayerObject StreamIn(Player player, DynamicObject item)
    {
        var target = _worldService.CreatePlayerObject(player, item.ModelId, item.Position, item.Rotation, item.DrawDistance,
            player.Entity);

        Apply(target, item);
        Attach(player, target, item);

        if (item.IsMoving && !item.HasArrived)
        {
            target.Move(item.MoveTarget, item.MoveSpeed, item.MoveTargetRotation);
        }

        return target;
    }

    protected override void StreamOut(Player player, DynamicObject item, PlayerObject handle)
    {
        _parents.Remove(handle);

        // The player object may already be destroyed with the entity of the player.
        if (handle.IsComponentAlive)
        {
            handle.Destroy();
        }
    }

    protected override void OnItemRemoved(DynamicObject item)
    {
        _children.Remove(item);
        _moving.Remove(item);
        base.OnItemRemoved(item);
    }

    protected override void OnItemChanged(DynamicObject item, StreamedProperty property)
    {
        if (property == StreamedProperty.Movement)
        {
            _moving.Add(item);
        }

        if (property == StreamedProperty.Attachment)
        {
            if (item.AttachedTo is DynamicObject)
            {
                _children.Add(item);
            }
            else
            {
                _children.Remove(item);
            }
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
                case StreamedProperty.Attachment:
                case StreamedProperty.Model:
                case StreamedProperty.Rotation:
                    // Creating the object again is the only way to set a rotation exactly as given.
                    Recreate(player, item);
                    break;
            }
        }
    }

    private void Attach(Player player, PlayerObject target, DynamicObject item)
    {
        switch (item.AttachedTo)
        {
            case Player other:
                target.AttachTo(other, item.AttachmentOffset, item.AttachmentRotation);
                break;
            case Vehicle vehicle:
                target.AttachTo(vehicle, item.AttachmentOffset, item.AttachmentRotation);
                break;
            case DynamicObject parent when GetHandle(player, parent) is { } handle:
                target.AttachTo(handle, item.AttachmentOffset, item.AttachmentRotation, item.SyncRotation);
                _parents[target] = handle;
                break;
        }
    }

    // The parent can stream in or out, or be created again, at another moment than the child.
    private void AttachChildren()
    {
        foreach (var child in _children)
        {
            if (child.AttachedTo is not DynamicObject parent)
            {
                continue;
            }

            // Recreating changes what one player has streamed in, not who the players are.
            foreach (var (player, handle) in GetViewers(child))
            {
                if (!ReferenceEquals(_parents.GetValueOrDefault(handle), GetHandle(player, parent)))
                {
                    Recreate(player, child);
                }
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
