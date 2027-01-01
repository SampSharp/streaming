using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

internal sealed class DynamicCheckpointSystem(IDynamicCheckpointService service, IEventDispatcher eventDispatcher) : ISystem
{
    [Event]
    public void OnPlayerEnterCheckpoint(Player player)
    {
        Raise("OnPlayerEnterDynamicCheckpoint", player, service.GetCheckpoint(player));
    }

    [Event]
    public void OnPlayerLeaveCheckpoint(Player player)
    {
        Raise("OnPlayerLeaveDynamicCheckpoint", player, service.GetCheckpoint(player));
    }

    [Event]
    public void OnPlayerEnterRaceCheckpoint(Player player)
    {
        Raise("OnPlayerEnterDynamicRaceCheckpoint", player, service.GetRaceCheckpoint(player));
    }

    [Event]
    public void OnPlayerLeaveRaceCheckpoint(Player player)
    {
        Raise("OnPlayerLeaveDynamicRaceCheckpoint", player, service.GetRaceCheckpoint(player));
    }

    private void Raise(string name, Player player, StreamedComponent? item)
    {
        if (item is not null)
        {
            eventDispatcher.Invoke(name, player.Entity, item.Entity);
        }
    }
}
