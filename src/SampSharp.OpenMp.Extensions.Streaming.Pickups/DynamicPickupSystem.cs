namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicPickupSystem(DynamicPickupStreamer streamer) : ISystem
{
    [Event]
    public void OnPlayerPickUpPickup(Player player, Pickup pickup)
    {
        streamer.OnPickUp(player, pickup);
    }
}
