using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.Extensions.Streaming;

// open.mp only has actors for all players at once, so the message which shows an actor to a player is stopped for those
// who may not see it.
internal sealed class ActorShowFilter(DynamicActorStreamer streamer, SampSharpEnvironment environment,
    IOmpEntityProvider entityProvider) : ISystem, ISingleNetworkOutEventHandler
{
    private const int ShowActorForPlayerRpc = 171;

    [Event]
    public void OnGameModeInit()
    {
        foreach (var network in environment.Core.GetNetworks())
        {
            network.GetPerRPCOutEventDispatcher().AddEventHandler(this, ShowActorForPlayerRpc);
        }
    }

    [Event]
    public void OnGameModeExit()
    {
        foreach (var network in environment.Core.GetNetworks())
        {
            network.GetPerRPCOutEventDispatcher().RemoveEventHandler(this, ShowActorForPlayerRpc);
        }
    }

    public bool OnSend(IPlayer peer, NetworkBitStream bs)
    {
        // Other handlers read the same stream.
        var offset = bs.GetReadOffset();
        bs.ResetReadPointer();
        var read = bs.Read(out ushort actorId);
        bs.SetReadOffset(offset);

        return !read || entityProvider.GetComponent(peer) is not { } player || streamer.AllowShow(actorId, player);
    }
}
