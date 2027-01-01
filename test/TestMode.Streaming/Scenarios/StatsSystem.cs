using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.Extensions.Streaming;

namespace TestMode.Streaming.Scenarios;

/// <summary>Marks a player which wants to see the counters.</summary>
public class ShowStats : Component;

public class StatsSystem : ISystem
{
    [PlayerCommand("stats")]
    public void Stats(Player player)
    {
        if (player.GetComponent<ShowStats>() is { } stats)
        {
            stats.Destroy();
        }
        else
        {
            player.AddComponent<ShowStats>();
        }
    }

    [Timer(1000)]
    public void Show(IEntityManager entities, IDynamicObjectService objects, IDynamicActorService actors, IDynamicAreaService areas)
    {
        var existingActors = entities.GetComponents<DynamicActor>().Count(x => actors.GetActor(x) is not null);

        foreach (var stats in entities.GetComponents<ShowStats>())
        {
            var player = stats.GetComponent<Player>()!;
            player.GameText(
                $"objects {objects.GetStreamedObjects(player).Count}~n~actors {existingActors}~n~areas {areas.GetAreas(player).Count}",
                TimeSpan.FromSeconds(2), GameTextStyle.Style3);
        }
    }
}
