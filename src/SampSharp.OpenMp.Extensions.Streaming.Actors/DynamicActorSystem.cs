using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicActorSystem(DynamicActorStreamer streamer) : ISystem
{
    [Event]
    public void OnPlayerGiveDamageActor(Player player, Actor actor, float amount, uint weapon, BodyPart part)
    {
        streamer.OnDamage(player, actor, amount, weapon, part);
    }

    [Event]
    public void OnActorStreamIn(Actor actor, Player player)
    {
        streamer.OnNativeStreamIn(actor, player);
    }

    [Event]
    public void OnActorStreamOut(Actor actor, Player player)
    {
        streamer.OnNativeStreamOut(actor, player);
    }
}
