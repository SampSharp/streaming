using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.Extensions.Streaming;

namespace TestMode.Streaming.Scenarios;

// Items limited to an area, items in several virtual worlds and a filter which reports its changes.
public class FeatureSystem : ISystem
{
    private readonly HashSet<Player> _unlocked = [];
    private DynamicObject? _secret;

    [Event]
    public void OnGameModeInit(IDynamicAreaService areas, IDynamicObjectService objects, IDynamicActorService actors,
        IDynamicPickupService pickups, IDynamicTextLabelService labels)
    {
        var house = Locations.House;

        // The cones mark the area; they and the label above the middle are always there.
        foreach (var corner in new Vector3[] { new(-6, -6, 0), new(6, -6, 0), new(-6, 6, 0), new(6, 6, 0) })
        {
            objects.CreateObject(1238, house + corner + new Vector3(0, 0, -0.6f), Vector3.Zero);
        }

        labels.CreateTextLabel("Walk between the cones", Color.Yellow, house + new Vector3(0, 0, 3), 60);

        var inside = areas.CreateCuboid(house - new Vector3(6, 6, 3), house + new Vector3(6, 6, 6));
        objects.CreateObject(1271, house + new Vector3(-3, 3, -0.5f), Vector3.Zero).Area = inside;
        objects.CreateObject(1271, house + new Vector3(3, 3, -0.5f), Vector3.Zero).Area = inside;
        labels.CreateTextLabel("Only visible inside", Color.White, house + new Vector3(0, 3, 0.5f), 60).Area = inside;
        actors.CreateActor(71, house + new Vector3(0, 5, 0), 180).Area = inside;
        pickups.CreatePickup(1240, PickupType.ShowTillPickedUp, house).Area = inside;

        var worlds = Locations.Worlds;
        labels.CreateTextLabel("Box and pickup: worlds 1 and 2", Color.Yellow, worlds + new Vector3(0, 0, 2), 60);
        objects.CreateObject(1271, worlds + new Vector3(-2, 0, -0.5f), Vector3.Zero).SetVirtualWorlds(1, 2);
        pickups.CreatePickup(1274, PickupType.ShowTillPickedUp, worlds + new Vector3(2, 0, 0)).SetVirtualWorlds(1, 2);

        _secret = objects.CreateObject(1271, Locations.Lobby + new Vector3(0, -8, -0.5f), Vector3.Zero);
        _secret.Filter = _unlocked.Contains;
        _secret.IsFilterPolled = false;
    }

    [PlayerCommand("secret")]
    public void Secret(Player player)
    {
        var unlocked = _unlocked.Add(player);
        if (!unlocked)
        {
            _unlocked.Remove(player);
        }

        _secret!.RefreshFilter();
        player.SendClientMessage(unlocked ? "A box south of the lobby appeared." : "The box is gone again.");
    }

    [Event]
    public void OnPlayerDisconnect(Player player, DisconnectReason reason)
    {
        _unlocked.Remove(player);
    }
}
