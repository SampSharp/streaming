using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

internal static class StreamEvents
{
    public const string StreamIn = "OnDynamicStreamIn";
    public const string StreamOut = "OnDynamicStreamOut";

    public static void Raise(IEventDispatcher dispatcher, string name, StreamedComponent item, Player player)
    {
        // An earlier event handler may have destroyed one of the two.
        if (item.IsComponentAlive && player.IsComponentAlive)
        {
            dispatcher.Invoke(name, item.Entity, player.Entity);
        }
    }
}
