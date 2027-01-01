using Microsoft.Extensions.Options;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

internal sealed class DynamicRaceCheckpointStreamer(IOptions<StreamingOptions> options, IEventDispatcher eventDispatcher)
    : CheckpointStreamer<DynamicRaceCheckpoint>(options, eventDispatcher)
{
    protected override void Show(Player player, DynamicRaceCheckpoint item)
    {
        player.SetRaceCheckpoint(item.CheckpointType, item.Position, item.NextPosition, item.Size);
    }

    protected override void Hide(Player player)
    {
        player.DisableRaceCheckpoint();
    }
}
