using System.Numerics;
using Microsoft.Extensions.Options;

namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicMapIconStreamer : PlayerStreamLayer<DynamicMapIcon, DynamicMapIconStreamer.Slot>,
    IDynamicMapIconService
{
    private readonly IEntityManager _entityManager;
    private readonly DynamicMapIconOptions _options;
    private readonly Dictionary<Player, HashSet<int>> _used = [];

    public DynamicMapIconStreamer(IEntityManager entityManager, IEventDispatcher eventDispatcher,
        IOptions<StreamingOptions> streamingOptions, IOptions<DynamicMapIconOptions> options)
        : base(streamingOptions.Value, eventDispatcher)
    {
        _entityManager = entityManager;
        _options = options.Value;
    }

    protected override int MaxStreamed => _options.IconCount;

    public DynamicMapIcon CreateMapIcon(Vector3 position, MapIcon icon, Color color = default,
        MapIconType style = MapIconType.Local, float? streamDistance = null, int virtualWorld = -1, int interior = -1,
        EntityId parent = default)
    {
        var component = new DynamicMapIcon(position, icon, color, style, streamDistance ?? _options.DefaultStreamDistance)
        {
            VirtualWorld = virtualWorld,
            Interior = interior
        };

        _entityManager.AddComponent(EntityId.NewEntityId(), parent, component);
        Index.Add(component);
        return component;
    }

    public override void RemovePlayer(Player player)
    {
        base.RemovePlayer(player);
        _used.Remove(player);
    }

    protected override int GetFreeSlots(Player player)
    {
        return _options.IconCount - (_used.TryGetValue(player, out var used) ? used.Count : 0);
    }

    protected override Slot? StreamIn(Player player, DynamicMapIcon item)
    {
        if (!_used.TryGetValue(player, out var used))
        {
            _used[player] = used = [];
        }

        for (var id = _options.FirstIconId; id < _options.FirstIconId + _options.IconCount; id++)
        {
            if (used.Add(id))
            {
                Show(player, item, id);
                return new Slot(id);
            }
        }

        return null;
    }

    protected override void StreamOut(Player player, DynamicMapIcon item, Slot handle)
    {
        if (_used.TryGetValue(player, out var used))
        {
            used.Remove(handle.Id);
        }

        if (player.IsComponentAlive)
        {
            player.RemoveMapIcon(handle.Id);
        }
    }

    protected override void OnItemChanged(DynamicMapIcon item, StreamedProperty property)
    {
        foreach (var (player, slot) in GetViewers(item).ToArray())
        {
            Show(player, item, slot.Id);
        }
    }

    private static void Show(Player player, DynamicMapIcon item, int id)
    {
        player.SetMapIcon(id, item.Position, item.Icon, item.Color, item.Style);
    }

    internal sealed record Slot(int Id);
}
