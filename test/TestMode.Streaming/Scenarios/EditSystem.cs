using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.Extensions.Streaming;
using SampSharp.OpenMp.Core.Api;

namespace TestMode.Streaming.Scenarios;

public class EditSystem : ISystem
{
    [PlayerCommand("edit")]
    public void Edit(Player player, IDynamicObjectService objects)
    {
        var box = objects.CreateObject(1271, player.Position + new Vector3(0, 3, -0.5f), Vector3.Zero);
        if (!objects.Edit(player, box))
        {
            player.SendClientMessage("The box could not be streamed in.");
        }
    }

    [PlayerCommand("select")]
    public void Select(Player player)
    {
        player.Select();
        player.SendClientMessage("Click an object.");
    }

    [Event]
    public void OnPlayerEditDynamicObject(Player player, DynamicObject dynamicObject, ObjectEditResponse response,
        Vector3 position, Vector3 rotation)
    {
        if (response == ObjectEditResponse.Final)
        {
            dynamicObject.Position = position;
            dynamicObject.Rotation = rotation;
        }

        if (response != ObjectEditResponse.Update)
        {
            player.SendClientMessage($"Editing ended: {response}.");
        }
    }

    [Event]
    public void OnPlayerSelectDynamicObject(Player player, DynamicObject dynamicObject, Vector3 position)
    {
        player.SendClientMessage($"Selected model {dynamicObject.ModelId}.");
    }

    [Event]
    public void OnPlayerShootDynamicObject(Player player, DynamicObject dynamicObject, PlayerBulletData bulletData)
    {
        player.SendClientMessage($"Hit model {dynamicObject.ModelId}.");
    }
}
