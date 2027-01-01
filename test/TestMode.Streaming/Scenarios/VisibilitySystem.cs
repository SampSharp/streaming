using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.Extensions.Streaming;

namespace TestMode.Streaming.Scenarios;

public class VisibilitySystem : ISystem
{
    private DynamicObject? _barrier;

    [Event]
    public void OnGameModeInit(IDynamicObjectService objects)
    {
        _barrier = objects.CreateObject(981, Locations.Lobby + new Vector3(0, 25, 1), Vector3.Zero);
    }

    [PlayerCommand("mine")]
    public void Mine(Player player, IDynamicObjectService objects)
    {
        var box = objects.CreateObject(1271, player.Position + new Vector3(0, 3, -0.5f), Vector3.Zero);
        box.HideForAll();
        box.ShowFor(player);
        player.SendClientMessage("Only you can see this box, also players which join later cannot.");
    }

    [PlayerCommand("barrier")]
    public void Barrier(Player player, IStreamingService streaming)
    {
        if (_barrier!.IsVisibleTo(player))
        {
            _barrier.HideFor(player);
        }
        else
        {
            _barrier.ShowFor(player);
        }

        streaming.Update(player);
    }

    [Event]
    public void OnDynamicStreamIn(DynamicObject dynamicObject, Player player)
    {
        if (dynamicObject == _barrier)
        {
            player.SendClientMessage(Color.Gray, "The barrier streamed in.");
        }
    }

    [Event]
    public void OnDynamicStreamOut(DynamicObject dynamicObject, Player player)
    {
        if (dynamicObject == _barrier)
        {
            player.SendClientMessage(Color.Gray, "The barrier streamed out.");
        }
    }

    [Event]
    public void OnDynamicStreamIn(DynamicActor actor, Player player)
    {
        player.SendClientMessage(Color.Gray, $"An actor with skin {actor.Skin} streamed in.");
    }

    [Event]
    public void OnDynamicStreamOut(DynamicActor actor, Player player)
    {
        player.SendClientMessage(Color.Gray, $"An actor with skin {actor.Skin} streamed out.");
    }
}
