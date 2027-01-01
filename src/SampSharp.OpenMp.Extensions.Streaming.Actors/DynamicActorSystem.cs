using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;
using BodyPart = SampSharp.Entities.SAMP.BodyPart;

namespace SampSharp.Entities.Extensions.Streaming;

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
