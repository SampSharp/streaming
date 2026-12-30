using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Streaming;

namespace TestMode.Streaming.Scenarios;

public class ExtrasSystem : ISystem
{
    private static readonly Vector3 Origin = Locations.Lobby + new Vector3(-25, 0, 0);

    [Event]
    public void OnGameModeInit(IDynamicPickupService pickups, IDynamicTextLabelService labels,
        IDynamicCheckpointService checkpoints, IDynamicMapIconService icons)
    {
        pickups.CreatePickup(1274, PickupType.ShowTillPickedUp, Origin);
        labels.CreateTextLabel("Dynamic pickup", Color.White, Origin + new Vector3(0, 0, 1), 30);
        checkpoints.CreateCheckpoint(Origin + new Vector3(0, -15, -1), 3);
        checkpoints.CreateRaceCheckpoint(CheckpointType.Normal, Origin + new Vector3(0, 40, -1),
            Origin + new Vector3(0, 60, -1), 3, streamDistance: 30);
        icons.CreateMapIcon(Origin, default, Color.Red, MapIconType.Global);
    }

    [Event]
    public void OnPlayerPickUpDynamicPickup(Player player, DynamicPickup pickup)
    {
        player.SendClientMessage("You picked up a dynamic pickup.");
    }

    [Event]
    public void OnPlayerEnterDynamicCheckpoint(Player player, DynamicCheckpoint checkpoint)
    {
        player.SendClientMessage("You entered a dynamic checkpoint.");
    }

    [Event]
    public void OnPlayerEnterDynamicRaceCheckpoint(Player player, DynamicRaceCheckpoint checkpoint)
    {
        player.SendClientMessage("You entered a dynamic race checkpoint.");
    }
}
