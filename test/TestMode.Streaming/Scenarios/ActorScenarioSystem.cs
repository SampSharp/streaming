using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.Extensions.Streaming;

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

    [PlayerCommand("hideactor")]
    public void HideActor(Player player, IEntityManager entityManager)
    {
        var actor = entityManager.GetComponents<DynamicActor>()
            .MinBy(x => Vector3.DistanceSquared(x.Position, player.Position));
        if (actor is null)
        {
            player.SendClientMessage("There are no actors left.");
            return;
        }

        if (actor.IsVisibleTo(player))
        {
            actor.HideFor(player);
            player.SendClientMessage($"The actor with skin {actor.Skin} is now hidden for you.");
        }
        else
        {
            actor.ShowFor(player);
            player.SendClientMessage($"The actor with skin {actor.Skin} is now visible for you.");
        }
    }

    [Event]
    public void OnPlayerGiveDamageDynamicActor(Player player, DynamicActor actor, float amount, uint weapon,
        SampSharp.OpenMp.Core.Api.BodyPart part)
    {
        actor.Health = Math.Max(0, actor.Health - amount);
        player.SendClientMessage($"You hit an actor in the {part} with weapon {weapon}: damage {amount:F1}, health {actor.Health:F0}.");

        if (actor.Health <= 0)
        {
            actor.Destroy();
        }
    }
}
