using Microsoft.Extensions.Options;

namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicRaceCheckpointStreamer : PlayerStreamLayer<DynamicRaceCheckpoint, DynamicRaceCheckpoint>
{
    public DynamicRaceCheckpointStreamer(IOptions<StreamingOptions> options, IEventDispatcher eventDispatcher)
        : base(options.Value, eventDispatcher)
    {
    }

    protected override int MaxStreamed => 1;

    public void Add(DynamicRaceCheckpoint item)
    {
        Index.Add(item);
    }

    public DynamicRaceCheckpoint? Get(Player player)
    {
        return FindItem(player, static _ => true);
    }

    protected override DynamicRaceCheckpoint StreamIn(Player player, DynamicRaceCheckpoint item)
    {
        player.SetRaceCheckpoint(item.CheckpointType, item.Position, item.NextPosition, item.Size);
        return item;
    }

    protected override void StreamOut(Player player, DynamicRaceCheckpoint item, DynamicRaceCheckpoint handle)
    {
        if (player.IsComponentAlive)
        {
            player.DisableRaceCheckpoint();
        }
    }

    protected override void OnItemChanged(DynamicRaceCheckpoint item, StreamedProperty property)
    {
        foreach (var (player, _) in GetViewers(item).ToArray())
        {
            Recreate(player, item);
        }
    }
}
