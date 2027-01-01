using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.Extensions.Streaming;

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
        // A player sees one of each at a time: the nearest one in range.
        Vector3[] stops = [new(0, -15, -1), new(35, -60, -1), new(75, -60, -1), new(115, -60, -1)];
        for (var i = 0; i < stops.Length; i++)
        {
            var position = Origin + stops[i];
            checkpoints.CreateCheckpoint(position, 3, streamDistance: 30);
            labels.CreateTextLabel($"Dynamic checkpoint {i + 1}", Color.White, position + new Vector3(0, 0, 2), 50);
        }

        Vector3[] course = [new(0, 40, -1), new(0, 90, -1), new(55, 90, -1), new(55, 40, -1)];
        for (var i = 0; i < course.Length; i++)
        {
            var position = Origin + course[i];
            var type = i == course.Length - 1 ? CheckpointType.Finish : CheckpointType.Normal;
            checkpoints.CreateRaceCheckpoint(type, position, Origin + course[(i + 1) % course.Length], 3, streamDistance: 30);
            labels.CreateTextLabel($"Dynamic race checkpoint {i + 1}", Color.White, position + new Vector3(0, 0, 2), 50);
        }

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
