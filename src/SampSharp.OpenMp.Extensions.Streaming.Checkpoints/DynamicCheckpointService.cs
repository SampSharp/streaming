using System.Numerics;
using Microsoft.Extensions.Options;

namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicCheckpointService(IEntityManager entityManager, DynamicCheckpointStreamer checkpoints,
    DynamicRaceCheckpointStreamer raceCheckpoints, IOptions<DynamicCheckpointOptions> options) : IDynamicCheckpointService
{
    public DynamicCheckpoint CreateCheckpoint(Vector3 position, float size, float? streamDistance = null, int virtualWorld = -1,
        int interior = -1, EntityId parent = default)
    {
        var component = new DynamicCheckpoint(position, size, streamDistance ?? options.Value.DefaultStreamDistance)
        {
            VirtualWorld = virtualWorld,
            Interior = interior
        };

        entityManager.AddComponent(EntityId.NewEntityId(), parent, component);
        checkpoints.Add(component);
        return component;
    }

    public DynamicRaceCheckpoint CreateRaceCheckpoint(CheckpointType type, Vector3 position, Vector3 nextPosition, float size,
        float? streamDistance = null, int virtualWorld = -1, int interior = -1, EntityId parent = default)
    {
        var component = new DynamicRaceCheckpoint(type, position, nextPosition, size,
            streamDistance ?? options.Value.DefaultStreamDistance)
        {
            VirtualWorld = virtualWorld,
            Interior = interior
        };

        entityManager.AddComponent(EntityId.NewEntityId(), parent, component);
        raceCheckpoints.Add(component);
        return component;
    }

    public DynamicCheckpoint? GetCheckpoint(Player player)
    {
        return checkpoints.Get(player);
    }

    public DynamicRaceCheckpoint? GetRaceCheckpoint(Player player)
    {
        return raceCheckpoints.Get(player);
    }
}
