using Microsoft.Extensions.Options;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

internal sealed class DynamicCheckpointStreamer(IOptions<StreamingOptions> options, IEventDispatcher eventDispatcher)
    : CheckpointStreamer<DynamicCheckpoint>(options, eventDispatcher)
{
    protected override void Show(Player player, DynamicCheckpoint item)
    {
        player.SetCheckpoint(item.Position, item.Size);
    }

    protected override void Hide(Player player)
    {
        player.DisableCheckpoint();
    }
}
