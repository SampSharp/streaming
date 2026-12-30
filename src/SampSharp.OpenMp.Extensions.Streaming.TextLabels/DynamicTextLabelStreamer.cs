using System.Numerics;
using Microsoft.Extensions.Options;

namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicTextLabelStreamer : PlayerStreamLayer<DynamicTextLabel, PlayerTextLabel>, IDynamicTextLabelService
{
    private readonly ITextLabelCapacity _capacity;
    private readonly IEntityManager _entityManager;
    private readonly DynamicTextLabelOptions _options;
    private readonly IWorldService _worldService;

    public DynamicTextLabelStreamer(IEntityManager entityManager, IWorldService worldService, IEventDispatcher eventDispatcher,
        IOptions<StreamingOptions> streamingOptions, IOptions<DynamicTextLabelOptions> options, ITextLabelCapacity capacity)
        : base(streamingOptions.Value, eventDispatcher)
    {
        _entityManager = entityManager;
        _worldService = worldService;
        _options = options.Value;
        _capacity = capacity;
    }

    protected override int MaxStreamed => _options.MaxStreamedPerPlayer;

    public DynamicTextLabel CreateTextLabel(string text, Color color, Vector3 position, float drawDistance,
        float? streamDistance = null, bool testLos = true, int virtualWorld = -1, int interior = -1, EntityId parent = default)
    {
        var component = new DynamicTextLabel(text, color, position, drawDistance, streamDistance ?? drawDistance, testLos)
        {
            VirtualWorld = virtualWorld,
            Interior = interior
        };

        _entityManager.AddComponent(EntityId.NewEntityId(), parent, component);
        Index.Add(component);
        return component;
    }

    public PlayerTextLabel? GetPlayerTextLabel(Player player, DynamicTextLabel textLabel)
    {
        return GetHandle(player, textLabel);
    }

    protected override int GetFreeSlots(Player player)
    {
        return _capacity.GetFreeSlots(player);
    }

    protected override PlayerTextLabel StreamIn(Player player, DynamicTextLabel item)
    {
        var label = _worldService.CreatePlayerTextLabel(player, item.Text, item.Color, item.Position, item.DrawDistance,
            item.TestLos, player.Entity);

        switch (item.AttachedTo)
        {
            case Player other:
                label.Attach(other, item.AttachmentOffset);
                break;
            case Vehicle vehicle:
                label.Attach(vehicle, item.AttachmentOffset);
                break;
        }

        return label;
    }

    protected override void StreamOut(Player player, DynamicTextLabel item, PlayerTextLabel handle)
    {
        if (handle.IsComponentAlive)
        {
            handle.Destroy();
        }
    }

    protected override void OnItemChanged(DynamicTextLabel item, StreamedProperty property)
    {
        foreach (var (player, handle) in GetViewers(item).ToArray())
        {
            if (property == StreamedProperty.Appearance)
            {
                handle.SetColorAndText(item.Color, item.Text);
            }
            else if (property != StreamedProperty.VirtualWorld)
            {
                Recreate(player, item);
            }
        }
    }
}
