using System.Numerics;
using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.Extensions.Streaming;

// Translates the events of player objects to events of the dynamic objects they represent.
internal sealed class DynamicObjectSystem(DynamicObjectStreamer streamer, IEventDispatcher eventDispatcher) : ISystem
{
    [Event]
    public void OnPlayerObjectEdited(Player player, PlayerObject playerObject, ObjectEditResponse response, Vector3 position,
        Vector3 rotation)
    {
        if (streamer.GetDynamicObject(player, playerObject) is not { } item)
        {
            return;
        }

        if (response != ObjectEditResponse.Update)
        {
            streamer.EndEdit(player);
        }

        eventDispatcher.Invoke("OnPlayerEditDynamicObject", player.Entity, item.Entity, response, position, rotation);
    }

    [Event]
    public void OnPlayerObjectSelected(Player player, PlayerObject playerObject, int modelId, Vector3 position)
    {
        if (streamer.GetDynamicObject(player, playerObject) is { } item)
        {
            eventDispatcher.Invoke("OnPlayerSelectDynamicObject", player.Entity, item.Entity, position);
        }
    }

    [Event]
    public bool OnPlayerShotPlayerObject(Player player, PlayerObject playerObject, PlayerBulletData bulletData)
    {
        // The default result does not override the result of another handler.
        return streamer.GetDynamicObject(player, playerObject) is not { } item ||
               eventDispatcher.InvokeAs("OnPlayerShootDynamicObject", true, player.Entity, item.Entity, bulletData);
    }
}
