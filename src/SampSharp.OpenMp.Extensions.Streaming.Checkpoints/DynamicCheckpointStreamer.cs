using Microsoft.Extensions.Options;

namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicCheckpointStreamer : PlayerStreamLayer<DynamicCheckpoint, DynamicCheckpoint>
{
    public DynamicCheckpointStreamer(IOptions<StreamingOptions> options, IEventDispatcher eventDispatcher)
        : base(options.Value, eventDispatcher)
    {
    }

    protected override int MaxStreamed => 1;

    public void Add(DynamicCheckpoint item)
    {
        Index.Add(item);
    }

    public DynamicCheckpoint? Get(Player player)
    {
        return FindItem(player, static _ => true);
    }

    protected override DynamicCheckpoint StreamIn(Player player, DynamicCheckpoint item)
    {
        player.SetCheckpoint(item.Position, item.Size);
        return item;
    }

    protected override void StreamOut(Player player, DynamicCheckpoint item, DynamicCheckpoint handle)
    {
        if (player.IsComponentAlive)
        {
            player.DisableCheckpoint();
        }
    }

    protected override void OnItemChanged(DynamicCheckpoint item, StreamedProperty property)
    {
        foreach (var (player, _) in GetViewers(item).ToArray())
        {
            Recreate(player, item);
        }
    }
}
