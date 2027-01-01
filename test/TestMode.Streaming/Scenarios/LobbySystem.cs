using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.Extensions.Streaming;

namespace TestMode.Streaming.Scenarios;

public class LobbySystem : ISystem
{
    private static readonly System.Numerics.Vector3 AboveGround = new(0, 0, 5);

    [Event]
    public void OnGameModeInit(IServerService server)
    {
        server.SetGameModeText("Streaming test");
        server.AddPlayerClass(0, Locations.Lobby + AboveGround, 0, Weapon.Deagle, 500);
    }

    [Event]
    public void OnPlayerSpawn(Player player)
    {
        player.SendClientMessage(Color.Yellow, "Streaming test mode. Type /scenarios for the list.");
    }

    [PlayerCommand("kill")]
    public void Kill(Player player) => player.Health = 0;

    [PlayerCommand("jetpack")]
    public void Jetpack(Player player) => player.SpecialAction = SpecialAction.UseJetpack;

    private static bool _isLineBuilt;

    // A line of 1000 meters, made on first use. It has priority, so only the stream distance of 600 cuts it off.
    [PlayerCommand("line")]
    public void Line(Player player, IStreamingService streaming, IDynamicObjectService objects,
        IDynamicTextLabelService labels)
    {
        var start = Locations.Lobby + new System.Numerics.Vector3(-15, -500, 4);

        if (!_isLineBuilt)
        {
            _isLineBuilt = true;
            for (var meters = 0; meters <= 1000; meters += 5)
            {
                var position = start + new System.Numerics.Vector3(0, meters, 0);
                objects.CreateObject(1271, position, System.Numerics.Vector3.Zero, drawDistance: 600).Priority = 1;

                if (meters % 100 == 0)
                {
                    labels.CreateTextLabel($"{meters} m", Color.Yellow, position + new System.Numerics.Vector3(0, 0, 2), 100);
                }
            }
        }

        Teleport(player, streaming, start);
    }

    [PlayerCommand("max")]
    public void Max(Player player, IStreamingService streaming, IDynamicObjectService objects, int count)
    {
        // The client can hold about 2000 objects of a player.
        count = Math.Clamp(count, 0, 1900);
        objects.SetMaxStreamed(player, count);
        streaming.Update(player);
        player.SendClientMessage($"At most {count} objects are streamed in for you.");
    }

    [PlayerCommand("scenarios")]
    public void Scenarios(Player player)
    {
        player.SendClientMessage(Color.Yellow, "/lobby - back to the start");
        player.SendClientMessage("/forest - 2500 objects, at most 300 at once; the green beacon has priority");
        player.SendClientMessage("/gate - a gate which an area opens; the sign has a material text");
        player.SendClientMessage("/actors - animated actors; shoot them; /hideactor - hide or show the nearest one for yourself");
        player.SendClientMessage("/areas - circle, sphere, rectangle and polygon with enter and leave messages");
        player.SendClientMessage("/mine - a box only you can see; /barrier - hide or show the barrier north of the lobby for yourself; /edit and /select - edit or click a dynamic object");
        player.SendClientMessage("/world <id> - change virtual world; the objects at the gate are in world 0");
        player.SendClientMessage("/house - items which are only there inside the cones; /secret - a box by a filter; /worlds - items of virtual worlds 1 and 2");
        player.SendClientMessage("/stats - toggle a counter of what is streamed in");
    }

    [PlayerCommand("lobby")]
    public void Lobby(Player player, IStreamingService streaming) => Teleport(player, streaming, Locations.Lobby);

    [PlayerCommand("forest")]
    public void Forest(Player player, IStreamingService streaming) => Teleport(player, streaming, Locations.Forest);

    [PlayerCommand("gate")]
    public void Gate(Player player, IStreamingService streaming) => Teleport(player, streaming, Locations.Gate - new System.Numerics.Vector3(0, 20, 0));

    [PlayerCommand("actors")]
    public void Actors(Player player, IStreamingService streaming) => Teleport(player, streaming, Locations.Actors - new System.Numerics.Vector3(0, 8, 0));

    [PlayerCommand("areas")]
    public void Areas(Player player, IStreamingService streaming) => Teleport(player, streaming, Locations.Areas);

    [PlayerCommand("house")]
    public void House(Player player, IStreamingService streaming) => Teleport(player, streaming, Locations.House - new System.Numerics.Vector3(0, 12, 0));

    [PlayerCommand("worlds")]
    public void Worlds(Player player, IStreamingService streaming) => Teleport(player, streaming, Locations.Worlds - new System.Numerics.Vector3(0, 8, 0));

    [PlayerCommand("world")]
    public void World(Player player, IStreamingService streaming, int id)
    {
        player.VirtualWorld = id;
        streaming.Update(player);
        player.SendClientMessage($"You are in virtual world {id}.");
    }

    private static void Teleport(Player player, IStreamingService streaming, System.Numerics.Vector3 position)
    {
        player.Position = position + AboveGround;
        streaming.Update(player);
    }
}
