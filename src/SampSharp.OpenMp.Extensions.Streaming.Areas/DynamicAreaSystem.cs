using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Std.Chrono;

namespace SampSharp.Entities.Extensions.Streaming;

// Areas are also checked on every update of a player, so events are not late and small areas are not missed.
internal sealed class DynamicAreaSystem(DynamicAreaStreamer streamer) : ISystem
{
    [Event]
    public void OnPlayerUpdate(Player player, TimePoint now)
    {
        streamer.CheckNearby(player);
    }
}
