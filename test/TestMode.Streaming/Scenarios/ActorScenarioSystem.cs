using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Streaming;

namespace TestMode.Streaming.Scenarios;

public class ActorScenarioSystem : ISystem
{
    [Event]
    public void OnGameModeInit(IDynamicActorService actors)
    {
        // Skin 74 does not exist.
        int[] skins = [70, 71, 72, 73, 75, 76, 77, 78];

        for (var i = 0; i < skins.Length; i++)
        {
            var actor = actors.CreateActor(skins[i], Locations.Actors + new Vector3((i - 4) * 3, 0, 0), 180, streamDistance: 60);
            actor.ApplyAnimation("DEALER", "DEALER_IDLE", 4.1f, true, false, false, false, TimeSpan.Zero);
            actor.IsInvulnerable = false;
        }
    }

    [Event]
    public void OnPlayerGiveDamageDynamicActor(Player player, DynamicActor actor, float amount, uint weapon,
        SampSharp.OpenMp.Core.Api.BodyPart part)
    {
        actor.Health = Math.Max(0, actor.Health - amount);
        player.SendClientMessage($"You hit an actor in the {part}; health {actor.Health:F0}.");

        if (actor.Health <= 0)
        {
            actor.Destroy();
        }
    }
}
