using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.Extensions.Streaming;

internal interface IActorNetwork
{
    // Destroys the actor at the player. open.mp streams it in again on a following update of the player if it is near.
    void StreamOutFor(Actor actor, Player player);
}

internal sealed class ActorNetwork : IActorNetwork
{
    public void StreamOutFor(Actor actor, Player player)
    {
        unsafe
        {
            ((IActor)actor).StreamOutForPlayer(player);
        }
    }
}
